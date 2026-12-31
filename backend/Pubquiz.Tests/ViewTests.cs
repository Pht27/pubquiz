using Pubquiz.Api;

namespace Pubquiz.Tests;

public class ViewTests : GameTests
{
    [Fact]
    public void Solutions_and_other_answers_stay_hidden_until_the_reveal()
    {
        var team = StartAtFirstQuestion();
        var other = quiz.Join("Andere");
        quiz.Submit(other.Id, "a", 0, ["Madrid"]);

        var view = View(Role.Team, team.Id);
        Assert.Null(view.Question!.Fields[0].Solution);
        Assert.Equal(team.Id, Assert.Single(view.Answers).TeamId);
        Assert.Null(view.Master);

        while (quiz.State.Phase != Phase.Reveal) quiz.Next(quiz.Step);
        view = View(Role.Screen);
        Assert.Equal("Madrid", view.Question!.Fields[0].Solution);
        Assert.Equal(2, view.Answers.Length);
    }

    [Fact]
    public void Item_names_and_solutions_stay_hidden()
    {
        catalog["a"] = new("A", [new Question(Matching: new Matching([new(new("?", Name: "geheim"), [new("X")])]))]) { Id = "a" };
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        var matching = View(Role.Screen).Question!.Matching!;
        Assert.Null(matching.Prompts[0].Name);
        Assert.Null(matching.Solutions);
    }

    [Fact]
    public void Teams_see_which_items_were_in_order_only_with_the_points()
    {
        var question = new Question(Ordering: [new Item("Eins"), new Item("Zwei"), new Item("Drei")]);
        catalog["a"] = new("A", [question]) { Id = "a" };
        var team = quiz.Join("Team");
        quiz.SetCategories(["a"]);
        while (quiz.State.Phase != Phase.Question) quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, [string.Join(',', OrderBoard.From(question.Ordering!).Solution)]);
        int[]? InOrder() => View(Role.Team, team.Id).Answers[0].InOrder;

        Assert.Null(InOrder());
        while (quiz.State.Phase != Phase.Reveal) quiz.Next(quiz.Step);
        Assert.Equal(OrderBoard.From(question.Ordering!).Solution, InOrder());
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
    public void Results_of_all_teams_are_shown_at_the_end()
    {
        var started = time.Now;
        var team = StartAtFirstQuestion();
        var other = quiz.Join("Andere");
        quiz.Submit(team.Id, "a", 0, ["Madrid"]);
        quiz.Adjust(other.Id, 2);
        time.Now += TimeSpan.FromDays(1);
        while (quiz.State.Phase != Phase.Final)
        {
            Assert.Null(View(Role.Screen).Results);
            quiz.Next(quiz.Step);
        }

        var results = View(Role.Screen).Results!;
        Assert.Equal(started, results.PlayedAt);
        var category = Assert.Single(results.Categories); // nobody answered anything in b
        foreach (var t in new[] { team, other })
            Assert.Equal(quiz.Scores.Total(t), category.Points[t.Id] + results.Adjustments[t.Id]);
    }

    [Fact]
    public void A_try_without_answers_does_not_set_the_date()
    {
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Previous(quiz.Step);
        time.Now += TimeSpan.FromDays(1);
        quiz.Next(quiz.Step);
        Assert.Equal(time.Now, quiz.State.StartedAt);
    }
}
