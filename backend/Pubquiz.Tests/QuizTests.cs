using Pubquiz.Api;

namespace Pubquiz.Tests;

public class FakeTime : TimeProvider
{
    public DateTimeOffset Now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

public class QuizTests
{
    private readonly FakeTime time = new();
    private readonly Dictionary<string, Category> catalog = new()
    {
        ["a"] = new Category("A", [new Question([new Field("Stadt", "Madrid")]), new Question([new Field("Film", "Frozen"), new Field("Sprache", "Tschechisch")])]) { Id = "a" },
        ["b"] = new Category("B", [new Question([new Field("Jahr", "1983")])]) { Id = "b" },
    };
    private readonly Quiz quiz;

    public QuizTests() => quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, time);

    private Team StartAtFirstQuestion()
    {
        var team = quiz.Join("Team");
        quiz.SetCategories(["a", "b"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        return team;
    }

    [Fact]
    public void Runs_through_all_steps_and_back()
    {
        quiz.SetCategories(["a", "b"]);
        var steps = new List<string> { quiz.Step };
        for (string before; (before = quiz.Step) == steps[^1];)
        {
            quiz.Next(before);
            if (quiz.Step == before) break;
            steps.Add(quiz.Step);
        }
        Assert.Equal(
            ["Lobby:0:0", "Rules:0:0", "Question:0:0", "Question:0:1", "Grading:0:0", "Reveal:0:0", "Reveal:0:1", "Standings:0:0",
             "Rules:1:0", "Question:1:0", "Grading:1:0", "Reveal:1:0", "Standings:1:0", "Final:1:0"], steps);

        foreach (var expected in steps.AsEnumerable().Reverse().Skip(1))
        {
            quiz.Previous(quiz.Step);
            Assert.Equal(expected, quiz.Step);
        }
    }

    [Fact]
    public void Only_selected_questions_are_played()
    {
        var (city, film) = (catalog["a"].Questions[0].Key, catalog["a"].Questions[1].Key);
        quiz.ToggleQuestion("a", city, false);
        Assert.Throws<QuizException>(() => quiz.ToggleQuestion("a", film, false));
        Assert.Throws<QuizException>(() => quiz.SelectQuestions("a", ["unknown"]));

        var team = StartAtFirstQuestion();
        Assert.Equal("Film", quiz.Question!.Fields![0].Label);
        quiz.Submit(team.Id, "a", 0, ["Frozen", "Tschechisch"]);
        Assert.Equal(10, quiz.Scores.Total(team));
        Assert.Throws<QuizException>(() => quiz.SelectQuestions("a", null)); // already running
        quiz.Next(quiz.Step);
        Assert.Equal(Phase.Grading, quiz.State.Phase);

        while (quiz.State.Phase != Phase.Lobby) quiz.Previous(quiz.Step);
        Assert.Throws<QuizException>(() => quiz.SelectQuestions("a", null)); // has answers
    }

    [Fact]
    public void Teams_review_their_own_answers_at_the_end()
    {
        var team = StartAtFirstQuestion();
        var other = quiz.Join("Andere");
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        quiz.Submit(other.Id, "a", 0, ["Rom"]);
        quiz.Grade(team.Id, "a", 1, 0, 0.5);
        quiz.Adjust(team.Id, 2);
        QuizView View(Role role, string? id = null) => new ViewBuilder(quiz, new HashSet<string>(), time.Now).Build(role, id);

        while (quiz.State.Phase != Phase.Final)
        {
            Assert.Null(View(Role.Team, team.Id).Review);
            quiz.Next(quiz.Step);
        }
        Assert.Null(View(Role.Screen).Review);

        var review = View(Role.Team, team.Id).Review!;
        var category = Assert.Single(review.Categories); // nobody answered anything in b
        Assert.Equal(("a", 1.5, 3, 5), (category.Category.Id, category.RawPoints, category.MaxRawPoints, category.Points));
        Assert.Equal(["Madrid"], category.Questions[0].Answer.Values);
        Assert.Equal("Madrid", category.Questions[0].Question.Fields[0].Solution);
        Assert.Equal([0.5, 0], category.Questions[1].Answer.Points);
        Assert.Equal(quiz.Scores.Total(team), review.Categories.Sum(c => c.Points) + review.Adjustment);

        Assert.Equal(["Rom"], View(Role.Team, other.Id).Review!.Categories[0].Questions[0].Answer.Values);
    }

    [Fact]
    public void Every_category_is_worth_the_same()
    {
        var team = StartAtFirstQuestion();
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        Assert.Equal(3.5, quiz.Scores.CategoryPoints("a", team)); // 1 of 3
        quiz.Grade(team.Id, "a", 1, 0, 1);
        Assert.Equal(6.5, quiz.Scores.CategoryPoints("a", team));
        quiz.Grade(team.Id, "a", 1, 1, 1);
        Assert.Equal(10, quiz.Scores.CategoryPoints("a", team));
        quiz.Grade(team.Id, "b", 0, 0, 1);
        Assert.Equal(10, quiz.Scores.CategoryPoints("b", team));
        Assert.Equal(20, quiz.Scores.Total(team));
    }

    [Fact]
    public void Joker_doubles_one_category()
    {
        var team = quiz.Join("Team");
        var other = quiz.Join("Andere");
        quiz.SetCategories(["a", "b"]);
        Assert.Throws<QuizException>(() => quiz.SetJoker(team.Id, "a", true)); // not announced yet
        quiz.Next(quiz.Step);
        Assert.Throws<QuizException>(() => quiz.SetJoker(team.Id, "b", true));
        quiz.SetJoker(team.Id, "a", true);
        quiz.SetJoker(team.Id, "a", false);
        Assert.Null(team.JokerCategoryId);
        quiz.SetJoker(team.Id, "a", true);

        // Nobody has played the category, so the joker can still move.
        quiz.JumpToCategory(1);
        quiz.SetJoker(team.Id, "b", true);
        quiz.JumpToCategory(0);
        quiz.SetJoker(team.Id, "a", true);

        quiz.Next(quiz.Step);
        Assert.Throws<QuizException>(() => quiz.SetJoker(other.Id, "a", true));
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        quiz.Submit(other.Id, "a", 0, ["Madrid"]);
        Assert.Equal((7, 3.5), (quiz.Scores.Total(team), quiz.Scores.Total(other)));

        // Going back does not help once the questions are known.
        quiz.Previous(quiz.Step);
        Assert.Throws<QuizException>(() => quiz.SetJoker(other.Id, "a", true));
        Assert.Throws<QuizException>(() => quiz.SetJoker(team.Id, "a", false));

        quiz.JumpToCategory(1);
        Assert.Throws<QuizException>(() => quiz.SetJoker(team.Id, "b", true));
        quiz.SetJoker(other.Id, "b", true);
        Assert.Equal("b", other.JokerCategoryId);
    }

    [Fact]
    public void Templates_restore_the_setup_and_skip_missing_content()
    {
        quiz.SetCategories(["b", "a"]);
        quiz.SetTeamsPick(true);
        quiz.ToggleQuestion("a", catalog["a"].Questions[0].Key, false);
        var template = quiz.ToTemplate("Weihnachten");

        var other = new Quiz(new QuizState { Code = "ELSE" }, catalog, time);
        other.Apply(template with { CategoryIds = ["gone", .. template.CategoryIds] });
        Assert.Equal(["b", "a"], other.State.CategoryIds);
        Assert.True(other.State.TeamsPick);
        Assert.Single(other.Played("a").Questions);

        // The template stays as it was saved.
        other.SelectQuestions("a", null);
        Assert.Single(template.Selections);

        // If none of the selected questions exists anymore, all are played.
        other.Apply(template with { Selections = new() { ["a"] = ["gone"] } });
        Assert.Equal(2, other.Played("a").Questions.Length);
        Assert.Empty(other.State.Selections);
    }

    [Fact]
    public void Unfinished_categories_cannot_be_added()
    {
        string[] Offered() => new ViewBuilder(quiz, new HashSet<string>(), time.Now).Build(Role.Master).Master!.Catalog.Select(c => c.Id).ToArray();
        quiz.SetCategories(["a", "b"]);
        var template = quiz.ToTemplate("Alt");
        catalog["b"] = catalog["b"] with { Unfinished = true };

        // A quiz that already has it can still move and remove it.
        Assert.Equal(["a", "b"], Offered());
        quiz.SetCategories(["b", "a"]);
        quiz.SetCategories(["a"]);
        Assert.Equal(["a"], Offered());
        Assert.Throws<QuizException>(() => quiz.SetCategories(["a", "b"]));
        quiz.Apply(template);
        Assert.Equal(["a"], quiz.State.CategoryIds);
    }

    [Fact]
    public void Question_keys_ignore_solutions()
    {
        var question = new Question([new Field("Stadt", "TODO")], Text: "Wo?");
        Assert.Equal(question.Key, new Question([new Field("Stadt", "Kairo", ["Cairo"])], Text: "Wo?").Key);
        Assert.NotEqual(question.Key, new Question([new Field("Stadt", "TODO")], Text: "Wer?").Key);
    }

    [Fact]
    public void Last_team_picks_the_next_category()
    {
        void Next() => quiz.Next(quiz.Step);
        foreach (var id in new[] { "c", "d" }) catalog[id] = catalog["b"] with { Id = id };
        var first = quiz.Join("Eins");
        var second = quiz.Join("Zwei");
        quiz.SetCategories(["b", "c", "d"]);
        quiz.SetTeamsPick(true);

        // Nobody picks the first one.
        Next();
        Assert.Equal("Rules:0:0", quiz.Step);
        var drawn = quiz.Category!.Id;
        Next();
        quiz.Submit(first.Id, drawn, 0, ["1983"]);
        Next(); Next(); Next();
        Assert.Equal(Phase.Standings, quiz.State.Phase);
        Next();
        Assert.Equal("Picking:1:0", quiz.Step);
        Assert.Equal(second.Id, quiz.State.PickerId);
        Next(); // nothing happens without a choice

        var others = new[] { "b", "c", "d" }.Where(id => id != drawn).ToArray();
        var step = quiz.Step;
        quiz.PickCategory(step, others[0]);
        quiz.PickCategory(step, others[1]); // too late
        Assert.Equal(others[0], quiz.Category!.Id);

        // A choice can be taken back.
        quiz.Previous(quiz.Step);
        Assert.Equal("Picking:1:0", quiz.Step);

        Assert.Throws<QuizException>(() => quiz.PickCategory(quiz.Step, drawn));
        Assert.Throws<QuizException>(() => quiz.SetCategories(others));
        quiz.SetCategories([drawn, others[1]]);
        Assert.Throws<QuizException>(() => quiz.PickCategory(quiz.Step, others[0]));

        quiz.RemoveTeam(second.Id);
        Assert.Equal(first.Id, quiz.State.PickerId);

        quiz.Finish();
        Assert.Equal(Phase.Final, quiz.State.Phase);
        Assert.Equal(10, quiz.Scores.Total(first));
        quiz.Previous(quiz.Step);
        Assert.Equal("Standings:0:0", quiz.Step);
    }

    [Fact]
    public void First_category_is_drawn_by_lot()
    {
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        var team = quiz.Join("Team");
        quiz.SetCategories(["b", "c", "d", "e"]);
        quiz.SetTeamsPick(true);

        // Going back to the start and on again draws anew.
        var drawn = new HashSet<string>();
        for (var i = 0; i < 200; i++)
        {
            quiz.Next(quiz.Step);
            Assert.Equal(("Rules:0:0", 1), (quiz.Step, quiz.PlannedCount));
            drawn.Add(quiz.Category!.Id);
            quiz.Previous(quiz.Step);
            Assert.Equal(("Lobby:0:0", 0), (quiz.Step, quiz.PlannedCount));
        }
        Assert.Equal(4, drawn.Count);

        // Unless somebody has already played it.
        quiz.Next(quiz.Step);
        var played = quiz.Category!.Id;
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, played, 0, ["1983"]);
        while (quiz.State.Phase != Phase.Lobby) quiz.Previous(quiz.Step);
        quiz.Next(quiz.Step);
        Assert.Equal(played, quiz.Category!.Id);
        Assert.Equal(["b", "c", "d", "e"], quiz.State.CategoryIds.Order());
    }

    [Fact]
    public void Plays_only_some_of_the_pool()
    {
        void ToStandings() { while (quiz.State.Phase != Phase.Standings) quiz.Next(quiz.Step); }
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        quiz.SetCategories(["b", "c", "d", "e"]);
        Assert.Throws<QuizException>(() => quiz.SetRounds(2)); // fixed order
        quiz.SetTeamsPick(true);
        Assert.Equal(4, quiz.RoundCount);
        Assert.Throws<QuizException>(() => quiz.SetRounds(0));
        quiz.SetRounds(2);
        Assert.Equal(2, quiz.ToTemplate("x").Rounds);

        ToStandings();
        quiz.Next(quiz.Step);
        Assert.Equal(Phase.Picking, quiz.State.Phase);
        Assert.Throws<QuizException>(() => quiz.SetRounds(1));
        quiz.PickCategory(quiz.Step, quiz.State.PickOptions[0]);
        ToStandings();
        quiz.Next(quiz.Step);
        Assert.Equal(Phase.Final, quiz.State.Phase);

        // One more after all
        quiz.Previous(quiz.Step);
        quiz.SetRounds(3);
        quiz.Next(quiz.Step);
        Assert.Equal("Picking:2:0", quiz.Step);

        // The pool limits the rounds.
        quiz.SetCategories(quiz.State.CategoryIds.Take(2).ToArray());
        Assert.Equal(2, quiz.RoundCount);
        quiz.Finish();
        Assert.Equal(Phase.Final, quiz.State.Phase);
    }

    [Fact]
    public void Two_random_unplayed_categories_are_offered()
    {
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        quiz.SetCategories(["a", "b", "c", "d", "e"]);
        quiz.SetTeamsPick(true);
        while (quiz.State.Phase != Phase.Picking) quiz.Next(quiz.Step);
        var first = quiz.State.CategoryIds[0];
        var options = quiz.State.PickOptions;
        Assert.Equal(2, options.Distinct().Count());

        // Taking back a choice does not draw again.
        quiz.PickCategory(quiz.Step, options[0]);
        quiz.Previous(quiz.Step);
        Assert.Equal(options, quiz.State.PickOptions);

        // A removed option is replaced, the other one stays.
        quiz.SetCategories(quiz.State.CategoryIds.Where(id => id != options[0]).ToArray());
        Assert.Equal(2, quiz.State.PickOptions.Count);
        Assert.Contains(options[1], quiz.State.PickOptions);
        Assert.DoesNotContain(options[0], quiz.State.PickOptions);

        var played = quiz.State.PickOptions[0];
        quiz.PickCategory(quiz.Step, played);
        while (quiz.State.Phase != Phase.Picking) quiz.Next(quiz.Step);
        Assert.Equal(2, quiz.State.PickOptions.Count);
        Assert.DoesNotContain(played, quiz.State.PickOptions);

        // With only one category left, that one is offered.
        var last = quiz.State.PickOptions[1];
        quiz.SetCategories([first, played, last]);
        Assert.Equal([last], quiz.State.PickOptions);
    }

    [Fact]
    public void Replaying_an_earlier_category_does_not_offer_played_ones_again()
    {
        void Next() => quiz.Next(quiz.Step);
        catalog["c"] = catalog["b"] with { Id = "c" };
        quiz.SetCategories(["b", "c"]);
        quiz.SetTeamsPick(true);
        Next();
        var second = quiz.State.CategoryIds[1];
        Next(); Next(); Next(); Next(); Next();
        quiz.PickCategory(quiz.Step, second);
        quiz.JumpToCategory(0);
        Next(); Next(); Next(); Next(); Next();
        Assert.Equal("Rules:1:0", quiz.Step);
        Assert.Equal(second, quiz.Category!.Id);
        Next(); Next(); Next(); Next();
        Assert.Equal("Standings:1:0", quiz.Step);
        Next();
        Assert.Equal(Phase.Final, quiz.State.Phase);
    }

    [Fact]
    public void Gaps_may_repeat_and_fields_may_have_no_gap()
    {
        Assert.Equal([0, 1], new Question([], Cloze: "___ und ___").Gaps);
        Assert.Equal([0, 0], new Question([], Cloze: "___1 war stark. ___1 lachte.").Gaps);
    }

    [Fact]
    public void Double_click_advances_only_once()
    {
        quiz.SetCategories(["a"]);
        var step = quiz.Step;
        quiz.Next(step);
        quiz.Next(step);
        Assert.Equal(Phase.Rules, quiz.State.Phase);
    }

    [Fact]
    public void Cannot_start_without_categories() => Assert.Throws<QuizException>(() => quiz.Next(quiz.Step));

    [Fact]
    public void Timer_locks_input_after_a_short_grace_period()
    {
        var team = StartAtFirstQuestion();
        quiz.StartTimer();
        Assert.False(quiz.ExpireTimer());

        time.Now += TimeSpan.FromSeconds(60);
        Assert.True(quiz.ExpireTimer());
        Assert.False(quiz.InputOpen);
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);

        time.Now += TimeSpan.FromSeconds(3);
        Assert.Throws<QuizException>(() => quiz.Submit(team.Id, "a", 0, ["Rom"]));

        quiz.ExtendTimer(30);
        quiz.Submit(team.Id, "a", 0, ["Rom"]);
    }

    [Fact]
    public void Last_keystrokes_still_count_when_the_quizmaster_moves_on()
    {
        var team = StartAtFirstQuestion();
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        Assert.Equal(1, quiz.Scores.RawPoints("a", team.Id));
    }

    [Fact]
    public void Manual_grade_beats_suggestion_until_the_answer_changes()
    {
        var team = StartAtFirstQuestion();
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        quiz.Grade(team.Id, "a", 0, 0, 0.5);
        quiz.Adjust(team.Id, 2);
        Assert.Equal(0.5, quiz.Scores.RawPoints("a", team.Id));
        Assert.Equal(3.5, quiz.Scores.Total(team)); // 0.5 of 3 is 1.67 of 10

        quiz.Submit(team.Id, "a", 0, ["madrid"]);
        Assert.Equal(1, quiz.Scores.RawPoints("a", team.Id));
    }

    [Fact]
    public void Sounds_follow_the_flow()
    {
        Sound? Playing() => quiz.State.SoundCommand?.Sound;
        void Next() => quiz.Next(quiz.Step);

        quiz.SetCategories(["a"]);
        Next();
        Assert.Equal(Sound.Intro, Playing());
        Next();
        Assert.Null(Playing());
        quiz.StartTimer();
        Assert.Equal(Sound.Think1, Playing());
        quiz.LockInput();
        Assert.Equal(Sound.InputClosed, Playing());

        var nonce = quiz.State.SoundCommand!.Nonce;
        Next(); // already closed, so no second effect
        Assert.Equal(nonce, quiz.State.SoundCommand!.Nonce);
        quiz.StartTimer();
        Assert.Equal(Sound.Think2, Playing());
        Next();
        Assert.Equal(Sound.Grading, Playing());
        Next(); Next(); Next(); Next();
        Assert.Equal(Phase.Final, quiz.State.Phase);
        Assert.Equal(Sound.Winner, Playing());
        quiz.Previous(quiz.Step);
        Assert.Null(Playing());
    }

    [Fact]
    public void Questions_with_sound_get_no_thinking_music()
    {
        catalog["b"] = new Category("B", [new Question([new Field("Film", "X")], Media: [new Media(MediaType.Audio, "1.mp3")])]) { Id = "b" };
        quiz.SetCategories(["b"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        quiz.StartTimer();
        Assert.Null(quiz.State.SoundCommand?.Sound);
    }

    [Fact]
    public void Team_names_are_unique()
    {
        quiz.Join("Die Schlauen");
        Assert.Throws<QuizException>(() => quiz.Join(" die schlauen "));
    }

    [Fact]
    public void Solutions_and_other_answers_stay_hidden_until_the_reveal()
    {
        var team = StartAtFirstQuestion();
        var other = quiz.Join("Andere");
        quiz.Submit(other.Id, "a", 0, ["Madrid"]);

        var view = new ViewBuilder(quiz, new HashSet<string>(), time.Now).Build(Role.Team, team.Id);
        Assert.Null(view.Question!.Fields[0].Solution);
        Assert.Equal(team.Id, Assert.Single(view.Answers).TeamId);
        Assert.Null(view.Master);

        while (quiz.State.Phase != Phase.Reveal) quiz.Next(quiz.Step);
        view = new ViewBuilder(quiz, new HashSet<string>(), time.Now).Build(Role.Screen);
        Assert.Equal("Madrid", view.Question!.Fields[0].Solution);
        Assert.Equal(2, view.Answers.Length);
    }
}

public class ScoringTests
{
    private static string Indexes(int[] indexes) => string.Join(',', indexes);

    [Fact]
    public void Matching_counts_correct_options_and_ignores_surplus_ones()
    {
        var question = new Question(Matching: new Matching(
            [new(new("Kind 1"), [new("Mama"), new("Papa")]), new(new("Kind 2"), [new("Oma")])], [new("Fremder")]));
        var board = MatchBoard.From(question.Matching!);
        Assert.Equal(4, board.Options.Length);

        var wrong = board.Options.ToList().FindIndex(o => o.Text == "Fremder");
        Assert.Equal([2, 0], question.Kind.Suggest([Indexes(board.Solutions[0]), $"{wrong},{board.Solutions[1][0]}"], 1));
        Assert.Equal([1, 1], question.Kind.Suggest([$"{board.Solutions[0][1]}", Indexes(board.Solutions[1])], 1));
        Assert.Equal([0, 0], question.Kind.Suggest(["", "x"], 1));
    }

    [Fact]
    public void Any_order_accepts_swapped_answers_but_each_only_once()
    {
        var question = new Question([new("1", "Markus Söder", ["Söder"]), new("2", "Robert Habeck")], AnyOrder: true);
        Assert.Equal([1, 1], question.Kind.Suggest(["Robert Habeck", "Söder"], 1));
        Assert.Equal([1, 0], question.Kind.Suggest(["Söder", "Markus Söder"], 1));
        Assert.Equal([0, 1], question.Kind.Suggest(["", "Söder"], 1));
    }

    [Fact]
    public void Groups_count_in_any_order_and_only_once()
    {
        var question = new Question(Grouping: new Grouping(
            [new("Farben", [new("rot"), new("blau"), new("gelb")]), new("Tiere", [new("Hund"), new("Katze"), new("Maus")])]));
        var colors = GroupBoard.From(question.Grouping!).Solutions[0];
        var animals = GroupBoard.From(question.Grouping!).Solutions[1];

        Assert.Equal([1, 1, 1, 0], question.Kind.Suggest([Indexes(animals), "Tier", Indexes(colors), "Autos"], 1));
        Assert.Equal([1, 1, 0, 0], question.Kind.Suggest([Indexes(colors), "Farben", Indexes(colors), "Farben"], 1));
        // Two of three are enough to recognize what the title refers to.
        Assert.Equal([0, 1, 0, 0], question.Kind.Suggest([$"{colors[0]},{colors[1]},{animals[0]}", "Farben", "", ""], 1));
    }

    [Theory]
    [InlineData("ABCDE", 4)]
    [InlineData("BCDEA", 3)] // only A is out of place
    [InlineData("BADCE", 2)]
    [InlineData("EDCBA", 0)]
    [InlineData("ACE", 2)] // not placed counts like taken out
    [InlineData("AAB", 1)]
    [InlineData("C", 0)]
    [InlineData("", 0)]
    public void Order_loses_a_point_for_each_item_in_the_way(string answer, double expected)
    {
        var question = new Question(Ordering: "ABCDE".Select(c => new Item(c.ToString())).ToArray());
        var items = OrderBoard.From(question.Ordering!).Items.Select(i => i.Text![0]).ToList();
        Assert.Equal([4], question.Kind.MaxPoints);
        Assert.Equal([expected], question.Kind.Suggest([string.Join(',', answer.Select(c => items.IndexOf(c)))], 1));
    }

    [Theory]
    [InlineData("ABCD", "ABCD")]
    [InlineData("DABC", "ABC")] // only D is out of place
    [InlineData("DCBA", "D")]
    [InlineData("AD", "AD")]
    [InlineData("?A?D", "AD")] // does not exist
    [InlineData("", "")]
    public void Finds_the_items_in_order(string answer, string expected)
    {
        var question = new Question(Ordering: "ABCD".Select(c => new Item(c.ToString())).ToArray());
        var items = string.Concat(OrderBoard.From(question.Ordering!).Items.Select(i => i.Text));
        var value = string.Join(',', answer.Select(c => c == '?' ? 9 : items.IndexOf(c)));
        Assert.Equal(expected, string.Concat(question.Kind.ItemsInOrder([value])!.Select(i => items[i])));
    }

    [Fact]
    public void Teams_see_which_items_were_in_order_only_with_the_points()
    {
        var question = new Question(Ordering: [new Item("Eins"), new Item("Zwei"), new Item("Drei")]);
        var catalog = new Dictionary<string, Category> { ["a"] = new("A", [question]) { Id = "a" } };
        var quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, TimeProvider.System);
        var team = quiz.Join("Team");
        quiz.SetCategories(["a"]);
        while (quiz.State.Phase != Phase.Question) quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, [Indexes(OrderBoard.From(question.Ordering!).Solution)]);
        int[]? InOrder() => new ViewBuilder(quiz, new HashSet<string>(), DateTimeOffset.UtcNow).Build(Role.Team, team.Id).Answers[0].InOrder;

        Assert.Null(InOrder());
        while (quiz.State.Phase != Phase.Reveal) quiz.Next(quiz.Step);
        Assert.Equal(OrderBoard.From(question.Ordering!).Solution, InOrder());
    }

    [Fact]
    public void Each_further_hint_costs_a_point_once_the_answer_changes()
    {
        var time = new FakeTime();
        var catalog = new Dictionary<string, Category>
        {
            ["a"] = new("A", [new Question([new Field("Gericht", "Pho", Points: 3)], Hints: [new("Wasser"), new("Nudeln"), new("Rind")])]) { Id = "a" },
        };
        var quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, time);
        var team = quiz.Join("Team");
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        quiz.ShowNextHint();
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        Assert.Equal(3, quiz.Scores.RawPoints("a", team.Id));

        var view = new ViewBuilder(quiz, new HashSet<string>(), DateTimeOffset.UtcNow).Build(Role.Screen);
        Assert.Equal(["Wasser", "Nudeln"], view.Question!.Hints!.Items.Select(i => i.Text));

        // Typed before the hint but arrived just after it
        quiz.Submit(team.Id, "a", 0, ["pho"]);
        Assert.Equal(3, quiz.Scores.RawPoints("a", team.Id));

        time.Now += TimeSpan.FromSeconds(2);
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        Assert.Equal(2, quiz.Scores.RawPoints("a", team.Id));
        quiz.ShowNextHint();
        Assert.Throws<QuizException>(quiz.ShowNextHint);
    }

    [Fact]
    public void Automatic_hints_appear_when_the_time_is_up_or_on_request()
    {
        var time = new FakeTime();
        var catalog = new Dictionary<string, Category>
        {
            ["a"] = new("A", [new Question([new Field("Jahr", "1996", Points: 3, Tolerance: 2)], Hints: [new("1"), new("2"), new("3")], AutoHints: true)]) { Id = "a" },
        };
        var quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, time);
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        quiz.StartTimer();

        time.Now += TimeSpan.FromSeconds(60);
        Assert.True(quiz.ExpireTimer());
        Assert.Equal(2, quiz.HintsShown("a", 0));
        Assert.True(quiz.InputOpen);

        time.Now += TimeSpan.FromSeconds(10);
        quiz.ShowNextHint();
        Assert.Equal(3, quiz.HintsShown("a", 0));
        Assert.Equal(time.Now + TimeSpan.FromSeconds(60), quiz.State.TimerEndsAt);

        time.Now += TimeSpan.FromSeconds(60);
        Assert.True(quiz.ExpireTimer());
        Assert.False(quiz.InputOpen);
    }

    [Theory]
    [InlineData("1996", 1, 3)]
    [InlineData("1996", 3, 1)]
    [InlineData("1994", 1, 2.5)]
    [InlineData("1998", 2, 1.5)]
    [InlineData(" 1997 ", 3, 0.5)]
    [InlineData("1993", 1, 0)]
    [InlineData("", 1, 0)]
    public void Years_may_be_slightly_off(string answer, int hints, double expected) =>
        Assert.Equal([expected], new Question([new Field("Jahr", "1996", Points: 3, Tolerance: 2)]).Kind.Suggest([answer], hints));

    [Fact]
    public void Item_names_and_solutions_stay_hidden()
    {
        var catalog = new Dictionary<string, Category>
        {
            ["a"] = new("A", [new Question(Matching: new Matching([new(new("?", Name: "geheim"), [new("X")])]))]) { Id = "a" },
        };
        var quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, TimeProvider.System);
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        var matching = new ViewBuilder(quiz, new HashSet<string>(), DateTimeOffset.UtcNow).Build(Role.Screen).Question!.Matching!;
        Assert.Null(matching.Prompts[0].Name);
        Assert.Null(matching.Solutions);
    }
}

public class AnswerMatcherTests
{
    [Theory]
    [InlineData("Ägypten", "aegypten", true)]
    [InlineData("Coca-Cola", "coca cola", true)]
    [InlineData("Tschechisch", "Tschechich", true)]
    [InlineData("Madrid", "", false)]
    [InlineData("Madrid", "Mailand", false)]
    [InlineData("Wind", "Kind", false)]
    [InlineData("1983", "1984", false)]
    public void Suggests(string solution, string answer, bool expected) =>
        Assert.Equal(expected, AnswerMatcher.Matches(new Field("x", solution), answer));

    [Fact]
    public void Accepts_alternatives() => Assert.True(AnswerMatcher.Matches(new Field("x", "Kairo", ["Cairo"]), "cairo"));
}

public class ColorMatcherTests
{
    // From the reference data by Sharma, Wu and Dalal.
    [Theory]
    [InlineData(50, 2.6772, -79.7751, 50, 0, -82.7485, 2.0425)]
    [InlineData(50, 2.5, 0, 50, 0, -2.5, 4.3065)]
    [InlineData(50, 2.5, 0, 58, 24, 15, 19.4535)]
    [InlineData(22.7233, 20.0904, -46.6940, 23.0331, 14.9730, -42.5619, 2.0373)]
    [InlineData(90.9257, -0.5406, -0.9208, 88.6381, -0.8985, -0.7239, 1.5381)]
    [InlineData(2.0776, 0.0795, -1.1350, 0.9033, -0.0636, -0.5514, 0.9082)]
    public void Difference_follows_the_standard(double l1, double a1, double b1, double l2, double a2, double b2, double expected)
    {
        Assert.Equal(expected, ColorMatcher.Difference((l1, a1, b1), (l2, a2, b2)), 4);
        Assert.Equal(expected, ColorMatcher.Difference((l2, a2, b2), (l1, a1, b1)), 4);
    }

    [Theory]
    [InlineData("#e1020c", "#ff0000", 1)]
    [InlineData("#0066b1", "#0000ff", 0.5)]
    [InlineData("#0066b1", "#00a651", 0)]
    [InlineData("#ffffff", "#eeeeee", 1)]
    [InlineData("#ffffff", "#000000", 0)]
    [InlineData("#ffffff", "", 0)]
    [InlineData("#ffffff", "weiß", 0)]
    public void Similar_colors_get_points(string solution, string answer, double expected) =>
        Assert.Equal([expected * 2], new Question([new Field("x", solution, Points: 2)], Coloring: "x.svg").Kind.Suggest([answer], 1));
}

public class ContentTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=ymtTUPqSFcM&t=4m10s", "ymtTUPqSFcM", 250)]
    [InlineData("https://www.youtube.com/watch?t=250&v=ymtTUPqSFcM", "ymtTUPqSFcM", 250)]
    [InlineData("https://youtu.be/_o6-JyISBcA?si=abc&t=90", "_o6-JyISBcA", 90)]
    [InlineData("https://www.youtube.com/shorts/1WLAn6QohjQ", "1WLAn6QohjQ", 0)]
    public void Understands_youtube_links(string url, string id, int start) =>
        Assert.Equal(new YouTubeVideo(id, start, url), YouTubeVideo.Parse(url));

    [Fact]
    public void Rejects_other_links() => Assert.Null(YouTubeVideo.Parse("https://example.com/watch?v=ymtTUPqSFcM"));

    [Theory]
    [InlineData("[\"A\", \"B\"]", "[\"C\", \"D\"]", true)]
    [InlineData("[\"A\", \"B\"]", "[\"C\"]", false)]
    public void Groups_must_be_equally_large(string first, string second, bool valid)
    {
        var root = Directory.CreateTempSubdirectory("pubquiz-test-");
        try
        {
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("a").FullName, "category.json"),
                $$"""{ "title": "A", "questions": [{ "grouping": { "groups": [{ "title": "X", "items": {{first}} }, { "title": "Y", "items": {{second}} }] } }] }""");
            if (valid) Assert.Single(ContentLoader.Load(root.FullName));
            else Assert.Contains("equally large", Assert.Throws<InvalidDataException>(() => ContentLoader.Load(root.FullName)).Message);
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("""{ "text": "Leer" }""", "exactly one of")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "ordering": ["A", "B"] }""", "exactly one of")]
    [InlineData("""{ "fields": [] }""", "no fields")]
    [InlineData("""{ "fields": [{ "label": "Jahr", "solution": "früher", "tolerance": 2 }] }""", "whole number")]
    [InlineData("""{ "ordering": ["A", "B"], "hints": ["C"] }""", "hints need")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "autoHints": true }""", "autoHints needs hints")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "solutionVideo": "https://example.com" }""", "not a YouTube link")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "cloze": "Ohne" }""", "cloze needs gaps")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "cloze": "___ und ___" }""", "cloze needs gaps")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "B" }], "media": [{ "type": "image", "file": "fehlt.jpg" }] }""", "fehlt.jpg is missing")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "#000000" }], "coloring": "fehlt.svg" }""", "fehlt.svg is missing")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "schwarz" }], "coloring": "bild.svg" }""", "coloring needs fields")]
    [InlineData("""{ "ordering": ["A", "B"], "coloring": "bild.svg" }""", "coloring needs fields")]
    [InlineData("""{ "fields": [{ "label": "A", "solution": "#000000" }, { "label": "B", "solution": "#000000" }], "coloring": "bild.svg" }""", "no area 2")]
    [InlineData("""{ "matching": { "pairs": [] } }""", "matching needs pairs")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": "A", "answers": [] }] } }""", "matching needs pairs")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": { "name": "A" }, "answers": ["B"] }] } }""", "neither text nor images")]
    [InlineData("""{ "matching": { "pairs": [{ "prompt": { "images": ["fehlt.png"] }, "answers": ["B"] }] } }""", "fehlt.png is missing")]
    [InlineData("""{ "grouping": { "groups": [] } }""", "grouping needs groups")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"] }, { "title": "Y", "items": ["A"] }] } }""", "all different")]
    [InlineData("""{ "grouping": { "groups": [{ "title": "X", "items": ["A"], "image": "fehlt.png" }] } }""", "fehlt.png is missing")]
    [InlineData("""{ "ordering": ["A"] }""", "at least two items")]
    [InlineData("""{ "ordering": ["A", "A"] }""", "at least two items")]
    public void Explains_problems_with_the_content(string question, string problem)
    {
        var root = Directory.CreateTempSubdirectory("pubquiz-test-");
        try
        {
            var folder = root.CreateSubdirectory("a").FullName;
            File.WriteAllText(Path.Combine(folder, "bild.svg"), """<svg><path data-area="1" fill="var(--c1, #999)"/></svg>""");
            File.WriteAllText(Path.Combine(folder, "category.json"), $$"""{ "title": "A", "questions": [{{question}}] }""");
            var message = Assert.Throws<InvalidDataException>(() => ContentLoader.Load(root.FullName)).Message;
            Assert.Contains("content/a/category.json: question 1:", message);
            Assert.Contains(problem, message);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void All_categories_are_valid()
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "content"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotEmpty(ContentLoader.Load(Path.Combine(dir, "content")));
    }
}
