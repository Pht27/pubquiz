using Pubquiz.Api;

namespace Pubquiz.Tests;

public class FakeTime : TimeProvider
{
    public DateTimeOffset Now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>A quiz with two small categories.</summary>
public abstract class GameTests
{
    protected readonly FakeTime time = new();
    protected readonly Dictionary<string, Category> catalog = new()
    {
        ["a"] = new Category("A", [new Question([new Field("Stadt", "Madrid")]), new Question([new Field("Film", "Frozen"), new Field("Sprache", "Tschechisch")])]) { Id = "a" },
        ["b"] = new Category("B", [new Question([new Field("Jahr", "1983")])]) { Id = "b" },
    };
    protected readonly Quiz quiz;

    protected GameTests() => quiz = new Quiz(new QuizState { Code = "TEST" }, catalog, time);

    protected Team StartAtFirstQuestion()
    {
        var team = quiz.Join("Team");
        quiz.SetCategories(["a", "b"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        return team;
    }

    protected QuizView View(Role role, string? teamId = null) =>
        new ViewBuilder(quiz, new HashSet<string>(), time.Now).Build(role, teamId);
}
