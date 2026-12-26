using Pubquiz.Api;

namespace Pubquiz.Tests;

public class FlowTests : GameTests
{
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
    public void Standings_can_be_shown_at_any_time_until_the_next_step()
    {
        StartAtFirstQuestion();
        Assert.False(View(Role.Screen).StandingsShown);
        quiz.ShowStandings(true);
        quiz.LockInput();
        Assert.True(View(Role.Screen).StandingsShown);
        quiz.Next(quiz.Step);
        Assert.False(View(Role.Screen).StandingsShown);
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
}
