using Pubquiz.Api;

namespace Pubquiz.Tests;

public class TimerTests : GameTests
{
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
    public void Each_further_hint_costs_a_point_once_the_answer_changes()
    {
        catalog["a"] = new("A", [new Question([new Field("Gericht", "Pho", Points: 3)], Hints: [new("Wasser"), new("Nudeln"), new("Rind")])]) { Id = "a" };
        var team = quiz.Join("Team");
        quiz.SetCategories(["a"]);
        quiz.Next(quiz.Step);
        quiz.Next(quiz.Step);
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        quiz.ShowNextHint();
        quiz.Submit(team.Id, "a", 0, ["Pho"]);
        Assert.Equal(3, quiz.Scores.RawPoints("a", team.Id));

        var view = View(Role.Screen);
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
        catalog["a"] = new("A", [new Question([new Field("Jahr", "1996", Points: 3, Tolerance: 2)], Hints: [new("1"), new("2"), new("3")], AutoHints: true)]) { Id = "a" };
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
}
