namespace Pubquiz.Api;

/// <summary>A rule violation whose message is shown to the user.</summary>
public class QuizException(string message) : Exception(message);

/// <summary>
/// All rules of the game. Not thread-safe; <see cref="QuizSession"/> serializes access.
/// This file has the flow, the others Quiz.*.cs one topic each.
/// </summary>
public partial class Quiz(QuizState state, IReadOnlyDictionary<string, Category> catalog, TimeProvider time)
{
    /// <summary>Remembers <see cref="Played"/>, which is needed all the time.</summary>
    private readonly Dictionary<string, Category> played = [];

    public QuizState State => state;
    public Scoreboard Scores => field ??= new Scoreboard(state, Played);
    /// <summary>All categories with all their questions.</summary>
    public IReadOnlyDictionary<string, Category> Catalog => catalog;
    /// <summary>The category with only the questions of this quiz. Question indexes refer to these.</summary>
    public Category Played(string categoryId) =>
        played.TryGetValue(categoryId, out var category) ? category : played[categoryId] = state.Played(catalog[categoryId]);
    public Category? Category => state.Phase is Phase.Lobby or Phase.Final or Phase.Picking ? null : Played(state.CategoryIds[state.CategoryIndex]);
    public Question? Question => state.Phase is Phase.Question or Phase.Reveal ? Category!.Questions[state.QuestionIndex] : null;
    public bool InputOpen => state.Phase == Phase.Question && !state.Locked;
    /// <summary>Identifies the current position, so that a double click does not skip a step.</summary>
    public string Step => $"{state.Phase}:{state.CategoryIndex}:{state.QuestionIndex}";

    public void Next(string expectedStep)
    {
        if (expectedStep != Step) return;
        var lastQuestion = Category?.Questions.Length - 1;
        var closesInput = InputOpen;
        var before = state.Phase;
        switch (state.Phase)
        {
            case Phase.Lobby:
                if (state.CategoryIds.Count == 0) throw new QuizException("Wähle zuerst mindestens eine Kategorie.");
                if (state.TeamsPick && state.PickedCount == 0) StartFirstCategory();
                // Until somebody answers, it was only a try.
                if (state.StartedAt is null || state.Answers.Count == 0) state.StartedAt = time.GetUtcNow();
                Go(Phase.Rules, 0);
                break;
            case Phase.Rules: Go(Phase.Question, state.CategoryIndex); break;
            case Phase.Question when state.QuestionIndex < lastQuestion: Go(Phase.Question, state.CategoryIndex, state.QuestionIndex + 1); break;
            case Phase.Question: Go(Phase.Grading, state.CategoryIndex); break;
            case Phase.Grading: Go(Phase.Reveal, state.CategoryIndex); break;
            case Phase.Reveal when state.QuestionIndex < lastQuestion: Go(Phase.Reveal, state.CategoryIndex, state.QuestionIndex + 1); break;
            case Phase.Reveal: Go(Phase.Standings, state.CategoryIndex); break;
            case Phase.Standings when state.TeamsPick && state.CategoryIndex == state.PickedCount - 1 && state.PickedCount < RoundCount:
                StartPicking();
                break;
            case Phase.Standings when state.CategoryIndex < PlannedCount - 1: Go(Phase.Rules, state.CategoryIndex + 1); break;
            case Phase.Standings: Go(Phase.Final, state.CategoryIndex); break;
        }

        if (before == Phase.Final) return;
        if (state.Phase == Phase.Final) PlaySound(Sound.Winner);
        else if (state.Phase == Phase.Grading) PlaySound(Sound.Grading);
        else if (before == Phase.Lobby) PlaySound(Sound.Intro);
        else if (closesInput) PlaySound(Sound.InputClosed);
    }

    public void Previous(string expectedStep)
    {
        if (expectedStep != Step) return;
        var lastQuestion = Category?.Questions.Length - 1 ?? 0;
        switch (state.Phase)
        {
            // Nobody picked the first category, so starting again determines it anew.
            case Phase.Rules when state.TeamsPick && state.PickedCount == 1 && state.CategoryIndex == 0:
                state.PickedCount = 0;
                Go(Phase.Lobby, 0);
                break;
            // The quizmaster chose without drawing, so there is nothing to pick from.
            case Phase.Rules when state.TeamsPick && state.CategoryIndex == state.PickedCount - 1 && state.PickOptions.Count == 0:
                Go(Phase.Standings, --state.PickedCount - 1);
                break;
            // Take back the choice; the same team picks again.
            case Phase.Rules when state.TeamsPick && state.CategoryIndex == state.PickedCount - 1: Go(Phase.Picking, --state.PickedCount); break;
            case Phase.Picking when state.PickedCount > 0: Go(Phase.Standings, state.PickedCount - 1); break;
            case Phase.Picking: Go(Phase.Lobby, 0); break;
            case Phase.Rules when state.CategoryIndex == 0: Go(Phase.Lobby, 0); break;
            case Phase.Rules: Go(Phase.Standings, state.CategoryIndex - 1); break;
            case Phase.Question when state.QuestionIndex > 0: Go(Phase.Question, state.CategoryIndex, state.QuestionIndex - 1); break;
            case Phase.Question: Go(Phase.Rules, state.CategoryIndex); break;
            case Phase.Grading: Go(Phase.Question, state.CategoryIndex, lastQuestion); break;
            case Phase.Reveal when state.QuestionIndex > 0: Go(Phase.Reveal, state.CategoryIndex, state.QuestionIndex - 1); break;
            case Phase.Reveal: Go(Phase.Grading, state.CategoryIndex); break;
            case Phase.Standings: Go(Phase.Reveal, state.CategoryIndex, lastQuestion); break;
            case Phase.Final: Go(Phase.Standings, state.CategoryIndex); break;
        }
    }

    public void JumpToCategory(int index)
    {
        if (index < 0 || index >= PlannedCount) throw new QuizException("Diese Kategorie gibt es nicht.");
        Go(Phase.Rules, index);
    }

    /// <summary>Number of categories whose position is settled.</summary>
    public int PlannedCount => state.TeamsPick ? state.PickedCount : state.CategoryIds.Count;

    /// <summary>Number of categories that are played or running, so they can no longer be changed.</summary>
    public int SettledCount => state.Phase == Phase.Lobby ? 0
        : state.TeamsPick ? state.PickedCount
        // After jumping back, the later ones with answers are settled as well.
        : Math.Max(state.CategoryIndex, state.CategoryIds.FindLastIndex(HasAnswers)) + 1;

    /// <summary>Number of categories to be played in total. The pool may be larger, or have become smaller than planned.</summary>
    public int RoundCount => state.TeamsPick
        ? Math.Max(state.PickedCount, Math.Min(state.Rounds ?? int.MaxValue, state.CategoryIds.Count))
        : state.CategoryIds.Count;

    private void Go(Phase phase, int categoryIndex, int questionIndex = 0)
    {
        CloseInput();
        (state.Phase, state.CategoryIndex, state.QuestionIndex) = (phase, categoryIndex, questionIndex);
        state.Locked = false;
        state.MediaCommand = null;
        state.StandingsShown = false;
        // Long music belongs to one step, short effects may ring out.
        if (state.SoundCommand?.Sound is not (Sound.InputClosed or Sound.Grading)) StopSound();
    }
}
