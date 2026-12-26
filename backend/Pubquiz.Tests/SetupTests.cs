using Pubquiz.Api;

namespace Pubquiz.Tests;

public class SetupTests : GameTests
{
    [Fact]
    public void Team_names_are_unique()
    {
        quiz.Join("Die Schlauen");
        Assert.Throws<QuizException>(() => quiz.Join(" die schlauen "));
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
    public void Unfinished_categories_cannot_be_added()
    {
        string[] Offered() => View(Role.Master).Master!.Catalog.Select(c => c.Id).ToArray();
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
}
