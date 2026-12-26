namespace Pubquiz.Api;

// The time to answer, and the hints that depend on it.
public partial class Quiz
{
    /// <summary>Accepts answers that were typed in time but arrive just after closing.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(2);
    /// <summary>Nobody reacts to a new hint faster than this, so such answers were typed before it.</summary>
    private static readonly TimeSpan HintGrace = TimeSpan.FromSeconds(1);

    private (string CategoryId, int QuestionIndex, DateTimeOffset Until)? recentlyClosed;
    private DateTimeOffset lastHintAt;

    public void StartTimer()
    {
        RequireQuestion();
        SetTimer(TimeSpan.FromSeconds(Question!.Seconds ?? Category!.Seconds));
        PlayThinkingMusic();
    }

    public void ExtendTimer(int seconds)
    {
        RequireQuestion();
        if (seconds is < 1 or > 600) throw new QuizException("Ungültige Zeit.");
        var remaining = state.TimerEndsAt - time.GetUtcNow() ?? TimeSpan.Zero;
        var wasLocked = state.Locked;
        SetTimer((remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero) + TimeSpan.FromSeconds(seconds));
        if (wasLocked) PlayThinkingMusic();
    }

    public void LockInput()
    {
        RequireQuestion();
        if (state.Locked) return;
        CloseInput();
        state.Locked = true;
        PlaySound(Sound.InputClosed);
    }

    /// <summary>Shows the next automatic hint or locks the input if the timer has run out. Returns whether anything changed.</summary>
    public bool ExpireTimer()
    {
        if (!InputOpen || state.TimerEndsAt is null || state.TimerEndsAt > time.GetUtcNow()) return false;
        if (Question!.AutoHints && HasMoreHints) ShowNextHint();
        else LockInput();
        return true;
    }

    private void SetTimer(TimeSpan duration)
    {
        state.TimerEndsAt = time.GetUtcNow() + duration;
        state.TimerTotalSeconds = duration.TotalSeconds;
        state.Locked = false;
    }

    private void CloseInput()
    {
        if (InputOpen) recentlyClosed = (Category!.Id, state.QuestionIndex, time.GetUtcNow() + Grace);
        state.TimerEndsAt = null;
    }

    private void RequireQuestion()
    {
        if (state.Phase != Phase.Question) throw new QuizException("Gerade läuft keine Frage.");
    }

    public int HintsShown(string categoryId, int questionIndex) => state.HintsShown.GetValueOrDefault(IdOf(categoryId, questionIndex), 1);

    public void ShowNextHint()
    {
        RequireQuestion();
        if (!HasMoreHints) throw new QuizException("Es gibt keinen weiteren Hinweis.");
        state.HintsShown[IdOf(Category!.Id, state.QuestionIndex)] = HintsShown(Category.Id, state.QuestionIndex) + 1;
        lastHintAt = time.GetUtcNow();
        // The next hint gets its full time, also if the quizmaster shows this one early.
        if (Question!.AutoHints && state.TimerEndsAt is not null) SetTimer(TimeSpan.FromSeconds(Question.Seconds ?? Category.Seconds));
    }

    private bool HasMoreHints => HintsShown(Category!.Id, state.QuestionIndex) < (Question!.Hints?.Length ?? 0);

    private int HintsUsedNow(string categoryId, int questionIndex)
    {
        var shown = HintsShown(categoryId, questionIndex);
        return shown > 1 && time.GetUtcNow() - lastHintAt < HintGrace ? shown - 1 : shown;
    }
}
