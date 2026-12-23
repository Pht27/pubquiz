using Pubquiz.Api;

namespace Pubquiz.Tests;

public class QuizTests
{
    private class FakeTime : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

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
        Assert.Equal(1, quiz.Total(team));
    }

    [Fact]
    public void Manual_grade_beats_suggestion_until_the_answer_changes()
    {
        var team = StartAtFirstQuestion();
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        quiz.Grade(team.Id, "a", 0, 0, 0.5);
        quiz.Adjust(team.Id, 2);
        Assert.Equal(2.5, quiz.Total(team));

        quiz.Submit(team.Id, "a", 0, ["madrid"]);
        Assert.Equal(3, quiz.Total(team));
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

        var view = ViewBuilder.Build(quiz, catalog, new HashSet<string>(), time.Now, Role.Team, team.Id);
        Assert.Null(view.Question!.Fields[0].Solution);
        Assert.Equal(team.Id, Assert.Single(view.Answers).TeamId);
        Assert.Null(view.Master);

        while (quiz.State.Phase != Phase.Reveal) quiz.Next(quiz.Step);
        view = ViewBuilder.Build(quiz, catalog, new HashSet<string>(), time.Now, Role.Screen);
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
        var board = question.MatchBoard!;
        Assert.Equal(4, board.Options.Length);

        var wrong = board.Options.ToList().FindIndex(o => o.Text == "Fremder");
        Assert.Equal([2, 0], Scoring.Suggest(question, [Indexes(board.Solutions[0]), $"{wrong},{board.Solutions[1][0]}"], 1));
        Assert.Equal([1, 1], Scoring.Suggest(question, [$"{board.Solutions[0][1]}", Indexes(board.Solutions[1])], 1));
        Assert.Equal([0, 0], Scoring.Suggest(question, ["", "x"], 1));
    }

    [Fact]
    public void Any_order_accepts_swapped_answers_but_each_only_once()
    {
        var question = new Question([new("1", "Markus Söder", ["Söder"]), new("2", "Robert Habeck")], AnyOrder: true);
        Assert.Equal([1, 1], Scoring.Suggest(question, ["Robert Habeck", "Söder"], 1));
        Assert.Equal([1, 0], Scoring.Suggest(question, ["Söder", "Markus Söder"], 1));
        Assert.Equal([0, 1], Scoring.Suggest(question, ["", "Söder"], 1));
    }

    [Fact]
    public void Groups_count_in_any_order_and_only_once()
    {
        var question = new Question(Grouping: new Grouping(
            [new("Farben", [new("rot"), new("blau"), new("gelb")]), new("Tiere", [new("Hund"), new("Katze"), new("Maus")])]));
        var colors = question.GroupBoard!.Solutions[0];
        var animals = question.GroupBoard.Solutions[1];

        Assert.Equal([1, 1, 1, 0], Scoring.Suggest(question, [Indexes(animals), "Tier", Indexes(colors), "Autos"], 1));
        Assert.Equal([1, 1, 0, 0], Scoring.Suggest(question, [Indexes(colors), "Farben", Indexes(colors), "Farben"], 1));
        // Two of three are enough to recognize what the title refers to.
        Assert.Equal([0, 1, 0, 0], Scoring.Suggest(question, [$"{colors[0]},{colors[1]},{animals[0]}", "Farben", "", ""], 1));
    }

    [Fact]
    public void Each_further_hint_costs_a_point_once_the_answer_changes()
    {
        var catalog = new Dictionary<string, Category>
        {
            ["a"] = new("A", [new Question([new Field("Gericht", "Pho", Points: 3)], Hints: ["Wasser", "Nudeln", "Rind"])]) { Id = "a" },
        };
        var quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, TimeProvider.System);
        var team = quiz.Join("Team");
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        quiz.ShowNextHint();
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        Assert.Equal(3, quiz.Total(team));

        var view = ViewBuilder.Build(quiz, catalog, new HashSet<string>(), DateTimeOffset.UtcNow, Role.Screen);
        Assert.Equal(["Wasser", "Nudeln"], view.Question!.Hints!.Texts);

        quiz.Submit(team.Id, "a", 0, ["pho"]);
        Assert.Equal(2, quiz.Total(team));
        quiz.ShowNextHint();
        Assert.Throws<QuizException>(quiz.ShowNextHint);
    }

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
        var matching = ViewBuilder.Build(quiz, catalog, new HashSet<string>(), DateTimeOffset.UtcNow, Role.Screen).Question!.Matching!;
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

    [Fact]
    public void All_categories_are_valid()
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "content"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotEmpty(ContentLoader.Load(Path.Combine(dir, "content")));
    }
}
