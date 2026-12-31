using Pubquiz.Api;

namespace Pubquiz.Tests;

public class PickingTests : GameTests
{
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
    public void Quizmaster_may_choose_the_first_category()
    {
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        quiz.SetCategories(["b", "c", "d", "e"]);
        Assert.Throws<QuizException>(() => quiz.SetFirstCategory("c")); // fixed order
        quiz.SetTeamsPick(true);
        Assert.Throws<QuizException>(() => quiz.SetFirstCategory("a")); // not in the pool
        quiz.SetFirstCategory("d");
        for (var i = 0; i < 20; i++)
        {
            quiz.Next(quiz.Step);
            Assert.Equal("d", quiz.Category!.Id);
            Assert.Throws<QuizException>(() => quiz.SetFirstCategory("b")); // already running
            quiz.Previous(quiz.Step);
        }

        // Teams and screen must not know it in advance.
        QuizView View(Role role) => new ViewBuilder(quiz, new HashSet<string>(), time.GetUtcNow()).Build(role);
        Assert.Equal("d", View(Role.Master).FirstCategoryId);
        Assert.Null(View(Role.Screen).FirstCategoryId);

        var template = quiz.ToTemplate("x");
        quiz.SetCategories(["b", "c", "e"]);
        Assert.Null(quiz.State.FirstCategoryId);
        quiz.Apply(template);
        Assert.Equal("d", quiz.State.FirstCategoryId);
        quiz.Apply(template with { CategoryIds = ["b", "c"] });
        Assert.Null(quiz.State.FirstCategoryId);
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
    public void Three_random_unplayed_categories_are_offered()
    {
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        quiz.SetCategories(["a", "b", "c", "d", "e"]);
        quiz.SetTeamsPick(true);
        while (quiz.State.Phase != Phase.Picking) quiz.Next(quiz.Step);
        var first = quiz.State.CategoryIds[0];
        var options = quiz.State.PickOptions;
        Assert.Equal(3, options.Distinct().Count());

        // Taking back a choice does not draw again.
        quiz.PickCategory(quiz.Step, options[0]);
        quiz.Previous(quiz.Step);
        Assert.Equal(options, quiz.State.PickOptions);

        // A removed option is replaced, the others stay.
        quiz.SetCategories(quiz.State.CategoryIds.Where(id => id != options[0]).ToArray());
        Assert.Equal(3, quiz.State.PickOptions.Count);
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
    public void Quizmaster_may_choose_the_next_category_without_a_draw()
    {
        void ToStandings() { while (quiz.State.Phase != Phase.Standings) quiz.Next(quiz.Step); }
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        quiz.Join("Team");
        quiz.SetCategories(["b", "c", "d", "e"]);
        quiz.SetTeamsPick(true);
        quiz.SetFirstCategory("b");
        quiz.SetRounds(2);
        ToStandings();
        quiz.Next(quiz.Step);
        quiz.PickCategory(quiz.Step, "c");
        ToStandings();
        Assert.Throws<QuizException>(() => quiz.PickCategory(quiz.Step, "b"));

        // One more than planned
        quiz.PickCategory(quiz.Step, "e");
        Assert.Equal(("Rules:2:0", "e", 3), (quiz.Step, quiz.Category!.Id, quiz.RoundCount));

        // Taking it back does not lead to an empty choice.
        quiz.Previous(quiz.Step);
        Assert.Equal(("Standings:1:0", 2), (quiz.Step, quiz.RoundCount));

        // Drawing is still possible.
        quiz.SetRounds(4);
        quiz.Next(quiz.Step);
        Assert.Equal(["d", "e"], quiz.State.PickOptions.Order());
        Assert.NotNull(quiz.State.PickerId);
    }

    [Fact]
    public void Fixed_order_can_be_changed_during_the_standings()
    {
        void ToStandings() { while (quiz.State.Phase != Phase.Standings) quiz.Next(quiz.Step); }
        foreach (var id in new[] { "c", "d", "e" }) catalog[id] = catalog["b"] with { Id = id };
        var team = quiz.Join("Team");
        quiz.SetCategories(["b", "c", "d"]);
        quiz.Next(quiz.Step);
        Assert.Throws<QuizException>(() => quiz.SetCategories(["b"])); // running
        ToStandings();
        Assert.Throws<QuizException>(() => quiz.SetCategories(["c", "b", "d"]));
        quiz.SetCategories(["b", "d", "c", "e"]);
        quiz.PickCategory(quiz.Step, "c");
        Assert.Equal(["b", "c", "d", "e"], quiz.State.CategoryIds);
        Assert.Equal("Rules:1:0", quiz.Step);
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "c", 0, ["1983"]);

        // Jumping back does not put played categories up for choice again.
        quiz.JumpToCategory(0);
        ToStandings();
        Assert.Equal(2, quiz.SettledCount);
        Assert.Throws<QuizException>(() => quiz.SetCategories(["b", "d"]));
        quiz.PickCategory(quiz.Step, "e");
        Assert.Equal("Rules:2:0", quiz.Step);

        // Shorter than planned
        ToStandings();
        quiz.Finish();
        Assert.Equal("Final:2:0", quiz.Step);
        quiz.Previous(quiz.Step);
        quiz.SetCategories(["b", "c", "e"]);
        quiz.Next(quiz.Step);
        Assert.Equal(Phase.Final, quiz.State.Phase);
    }
}
