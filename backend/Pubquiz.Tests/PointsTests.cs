using Pubquiz.Api;

namespace Pubquiz.Tests;

public class PointsTests : GameTests
{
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
}
