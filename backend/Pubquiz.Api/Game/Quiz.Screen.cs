namespace Pubquiz.Api;

// What the quizmaster controls on the screen: media, sounds and the standings.
public partial class Quiz
{
    /// <summary>Shows the standings on top of the current step, until the next one.</summary>
    public void ShowStandings(bool shown) => state.StandingsShown = shown;

    public void ControlMedia(MediaAction action, MediaTarget target)
    {
        state.MediaCommand = new MediaCommand(action, state.Version + 1, target);
        if (action != MediaAction.Pause) StopSound();
    }

    public void PlaySound(Sound sound) => state.SoundCommand = new SoundCommand(sound, state.Version + 1);

    public void StopSound()
    {
        if (state.SoundCommand?.Sound is not null) state.SoundCommand = new SoundCommand(null, state.Version + 1);
    }

    /// <summary>Alternates between two tracks. Stays silent if the question itself has sound.</summary>
    private void PlayThinkingMusic()
    {
        if (Question!.Media?.Any(m => m.Type != MediaType.Image) == true) return;
        PlaySound(state.QuestionIndex % 2 == 0 ? Sound.Think1 : Sound.Think2);
    }
}
