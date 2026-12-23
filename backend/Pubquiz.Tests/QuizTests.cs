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

    public QuizTests() => quiz = new Quiz(new QuizState(), catalog, time);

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
    [Fact]
    public void All_categories_are_valid()
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "content"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotEmpty(ContentLoader.Load(Path.Combine(dir, "content")));
    }
}
