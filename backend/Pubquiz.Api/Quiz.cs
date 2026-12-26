namespace Pubquiz.Api;

/// <summary>Saved as numbers, so new phases go to the end.</summary>
public enum Phase { Lobby, Rules, Question, Grading, Reveal, Standings, Final, Picking }

public class Team
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    /// <summary>Manual correction by the quizmaster, on top of the graded answers.</summary>
    public double Adjustment { get; set; }
    /// <summary>The category that counts twice for this team.</summary>
    public string? JokerCategoryId { get; set; }
}

/// <summary>One team's answer to one question; one entry per slot, see <see cref="Scoring"/>.</summary>
public class Answer
{
    public required string[] Values { get; set; }
    /// <summary>Points set by the quizmaster; null means the automatic suggestion counts.</summary>
    public required double?[] Points { get; init; }
    /// <summary>How many hints were visible when the answer was last changed.</summary>
    public int HintsUsed { get; set; } = 1;
}

/// <summary>The persisted state of the running quiz.</summary>
public class QuizState
{
    public required string Code { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    /// <summary>Increases with every change, so clients can drop outdated views.</summary>
    public long Version { get; set; }
    public Phase Phase { get; set; }
    /// <summary>In playing order. If teams pick, those after <see cref="PickedCount"/> are still up for choice.</summary>
    public List<string> CategoryIds { get; set; } = [];
    /// <summary>The last team picks the next category, instead of a fixed order. The first one is drawn by lot.</summary>
    public bool TeamsPick { get; set; }
    public int PickedCount { get; set; }
    /// <summary>If teams pick: how many categories to play from the pool; null means all.</summary>
    public int? Rounds { get; set; }
    /// <summary>The team that picks now or picked last; null if there are no teams.</summary>
    public string? PickerId { get; set; }
    /// <summary>The categories drawn for the team to pick from.</summary>
    public List<string> PickOptions { get; set; } = [];
    /// <summary>Keys of the questions to play per category. Categories without an entry use all questions.</summary>
    public Dictionary<string, string[]> Selections { get; set; } = [];
    public int CategoryIndex { get; set; }
    public int QuestionIndex { get; set; }
    public bool Locked { get; set; }
    public DateTimeOffset? TimerEndsAt { get; set; }
    public double TimerTotalSeconds { get; set; }
    public List<Team> Teams { get; init; } = [];
    public Dictionary<AnswerId, Answer> Answers { get; init; } = [];
    /// <summary>Number of visible hints per question; the first is always visible.</summary>
    public Dictionary<QuestionId, int> HintsShown { get; init; } = [];
    /// <summary>
    /// Keys of all questions, selected or not, that a category had when the first answer came in.
    /// So points and order stay the same if the content changes.
    /// </summary>
    public Dictionary<string, string[]> QuestionKeys { get; init; } = [];
    /// <summary>Last play/pause command for the screen.</summary>
    public MediaCommand? MediaCommand { get; set; }
    /// <summary>Last sound effect for the screen.</summary>
    public SoundCommand? SoundCommand { get; set; }

    /// <summary>The category with only the questions of this quiz.</summary>
    public Category Played(Category category) =>
        category.With(Selections.GetValueOrDefault(category.Id), QuestionKeys.GetValueOrDefault(category.Id));

    public void RememberQuestions(Category category) => QuestionKeys.TryAdd(category.Id, category.Questions.Select(q => q.Key).ToArray());

    /// <summary>Moves everything that is stored for a question to another key.</summary>
    public void RenameQuestion(string categoryId, string from, string to)
    {
        var (source, target) = (new QuestionId(categoryId, from), new QuestionId(categoryId, to));
        foreach (var id in Answers.Keys.Where(a => a.Question == source).ToList())
            if (Answers.Remove(id, out var answer)) Answers[id with { Question = target }] = answer;
        if (HintsShown.Remove(source, out var shown)) HintsShown[target] = shown;
        foreach (var keys in new[] { Selections, QuestionKeys }.Select(d => d.GetValueOrDefault(categoryId)).OfType<string[]>())
            keys.AsSpan().Replace(from, to);
    }
}

public enum MediaAction { Play, Pause, Restart }

public record MediaCommand(MediaAction Action, long Nonce);

/// <summary>Files in frontend/public/sounds.</summary>
public enum Sound { Intro, Think1, Think2, InputClosed, Grading, Winner }

/// <summary>Replaces whatever sound is playing; null means silence.</summary>
public record SoundCommand(Sound? Sound, long Nonce);

/// <summary>A rule violation whose message is shown to the user.</summary>
public class QuizException(string message) : Exception(message);

/// <summary>All rules of the game. Not thread-safe; <see cref="QuizSession"/> serializes access.</summary>
public class Quiz(QuizState state, IReadOnlyDictionary<string, Category> catalog, TimeProvider time)
{
    /// <summary>Accepts answers that were typed in time but arrive just after closing.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(2);
    /// <summary>Nobody reacts to a new hint faster than this, so such answers were typed before it.</summary>
    private static readonly TimeSpan HintGrace = TimeSpan.FromSeconds(1);
    private const int PickOptionCount = 2;
    /// <summary>What a perfect category is worth, however many questions it has.</summary>
    public const int CategoryWorth = 10;

    private (string CategoryId, int QuestionIndex, DateTimeOffset Until)? recentlyClosed;
    private DateTimeOffset lastHintAt;
    /// <summary>Remembers <see cref="Played"/>, which is needed all the time.</summary>
    private readonly Dictionary<string, Category> played = [];

    public QuizState State => state;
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

    // ---- Teams ----

    public Team Join(string name)
    {
        var team = new Team { Id = Guid.NewGuid().ToString("N"), Name = CheckName(name, null) };
        state.Teams.Add(team);
        return team;
    }

    public void Rename(string teamId, string name) => FindTeam(teamId).Name = CheckName(name, teamId);

    public void RemoveTeam(string teamId)
    {
        state.Teams.Remove(FindTeam(teamId));
        foreach (var key in state.Answers.Keys.Where(a => a.TeamId == teamId).ToList()) state.Answers.Remove(key);
        if (state.PickerId == teamId) DrawPicker();
    }

    public void Adjust(string teamId, double delta)
    {
        if (!double.IsFinite(delta)) throw new QuizException("Ungültige Punktzahl.");
        FindTeam(teamId).Adjustment += delta;
    }

    /// <summary>
    /// Once per quiz, a team may let a category count twice, before it sees the questions.
    /// The joker is only used up once somebody has answered, so it is not lost if the category is skipped after all.
    /// </summary>
    public void SetJoker(string teamId, string categoryId, bool enabled)
    {
        var team = FindTeam(teamId);
        if (state.Phase != Phase.Rules || Category!.Id != categoryId || HasAnswers(categoryId))
            throw new QuizException("Der Joker geht nur vor der ersten Frage.");
        if (!JokerAvailable(team)) throw new QuizException("Euer Joker ist schon eingesetzt.");
        if (enabled) team.JokerCategoryId = categoryId;
        else if (team.JokerCategoryId == categoryId) team.JokerCategoryId = null;
    }

    public bool JokerAvailable(Team team) => team.JokerCategoryId is not { } id || !HasAnswers(id);

    private string CheckName(string name, string? ownId)
    {
        name = name.Trim();
        if (name.Length is 0 or > 30) throw new QuizException("Der Teamname muss 1 bis 30 Zeichen haben.");
        if (state.Teams.Any(t => t.Id != ownId && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new QuizException("Diesen Teamnamen gibt es schon.");
        return name;
    }

    public Team FindTeam(string teamId) =>
        state.Teams.Find(t => t.Id == teamId) ?? throw new QuizException("Dieses Team gibt es nicht mehr.");

    // ---- Flow ----

    public void SetCategories(string[] ids)
    {
        if (state.Phase is not (Phase.Lobby or Phase.Picking)) throw new QuizException("Das geht nur, bevor eine Kategorie beginnt.");
        if (state.Phase == Phase.Picking && !ids.Take(state.PickedCount).SequenceEqual(state.CategoryIds.Take(state.PickedCount)))
            throw new QuizException("Gespielte Kategorien lassen sich nicht mehr ändern.");
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !catalog.ContainsKey(id)))
            throw new QuizException("Ungültige Auswahl an Kategorien.");
        if (ids.FirstOrDefault(id => !IsSelectable(id)) is { } unfinished)
            throw new QuizException($"„{catalog[unfinished].Title}“ ist noch nicht fertig.");
        state.CategoryIds = [.. ids];
        if (state.Phase == Phase.Lobby) state.PickedCount = 0;
        else DrawPickOptions();
    }

    public bool IsSelectable(string categoryId) => !catalog[categoryId].Unfinished || state.CategoryIds.Contains(categoryId);

    public void SetTeamsPick(bool enabled)
    {
        if (state.Phase != Phase.Lobby) throw new QuizException("Das Quiz läuft schon.");
        (state.TeamsPick, state.PickedCount) = (enabled, 0);
    }

    /// <summary>Null plays the whole pool. May change during the quiz, for example to add another round.</summary>
    public void SetRounds(int? rounds)
    {
        if (!state.TeamsPick) throw new QuizException("Bei fester Reihenfolge werden alle Kategorien gespielt.");
        // While a team is picking, that round is going to be played.
        if (rounds < Math.Max(1, state.PickedCount + (state.Phase == Phase.Picking ? 1 : 0)))
            throw new QuizException("So viele Runden sind schon gespielt.");
        state.Rounds = rounds;
    }

    /// <summary>Null selects all questions.</summary>
    public void SelectQuestions(string categoryId, string[]? keys)
    {
        if (state.Phase is not (Phase.Lobby or Phase.Picking)) throw new QuizException("Das geht nur, bevor eine Kategorie beginnt.");
        if (!catalog.TryGetValue(categoryId, out var category)) throw new QuizException("Diese Kategorie gibt es nicht.");
        if (state.Phase == Phase.Picking && state.CategoryIds.Take(state.PickedCount).Contains(categoryId))
            throw new QuizException("Gespielte Kategorien lassen sich nicht mehr ändern.");
        if (keys?.Length == 0) throw new QuizException("Mindestens eine Frage muss dabei sein.");
        if (keys?.All(key => category.Questions.Any(q => q.Key == key)) == false) throw new QuizException("Diese Frage gibt es nicht.");
        // The answers would belong to questions that are no longer played.
        if (HasAnswers(categoryId))
            throw new QuizException($"Zu „{category.Title}“ gibt es schon Antworten. Lege für andere Fragen ein neues Quiz an.");

        if (keys is null) state.Selections.Remove(categoryId);
        else state.Selections[categoryId] = keys;
        // Remembered by answers that are gone by now.
        state.QuestionKeys.Remove(categoryId);
        played.Remove(categoryId);
        foreach (var id in state.HintsShown.Keys.Where(q => q.CategoryId == categoryId).ToList()) state.HintsShown.Remove(id);
    }

    /// <summary>Adds or removes a single question, so that quick clicks do not overwrite each other.</summary>
    public void ToggleQuestion(string categoryId, string key, bool selected)
    {
        if (!catalog.ContainsKey(categoryId)) throw new QuizException("Diese Kategorie gibt es nicht.");
        var others = Played(categoryId).Questions.Select(q => q.Key).Where(k => k != key);
        SelectQuestions(categoryId, [.. others, .. selected ? new[] { key } : []]);
    }

    public bool HasAnswers(string categoryId) => state.Answers.Keys.Any(a => a.Question.CategoryId == categoryId);

    // ---- Templates ----

    public Template ToTemplate(string name) => new(name, [.. state.CategoryIds], state.TeamsPick, new(state.Selections), state.Rounds);

    /// <summary>Skips whatever no longer exists in the content or is unfinished.</summary>
    public void Apply(Template template)
    {
        if (state.Phase != Phase.Lobby) throw new QuizException("Das Quiz läuft schon.");
        if (state.Answers.Count > 0) throw new QuizException("In diesem Quiz gibt es schon Antworten. Lege für die Vorlage ein neues an.");
        SetTeamsPick(template.TeamsPick);
        state.Rounds = template.Rounds;
        SetCategories(template.CategoryIds.Where(id => catalog.ContainsKey(id) && IsSelectable(id)).ToArray());
        state.Selections = template.Selections
            .Where(s => catalog.ContainsKey(s.Key))
            .Select(s => (s.Key, Existing: s.Value.Intersect(catalog[s.Key].Questions.Select(q => q.Key)).ToArray()))
            .Where(s => s.Existing.Length > 0)
            .ToDictionary(s => s.Key, s => s.Existing);
        state.HintsShown.Clear();
        state.QuestionKeys.Clear();
        played.Clear();
    }

    /// <summary>The quizmaster may also choose a category that was not drawn.</summary>
    public void PickCategory(string expectedStep, string categoryId)
    {
        if (expectedStep != Step || state.Phase != Phase.Picking) return;
        if (state.CategoryIds.IndexOf(categoryId) < state.PickedCount) throw new QuizException("Diese Kategorie steht nicht zur Wahl.");
        state.CategoryIds.Remove(categoryId);
        state.CategoryIds.Insert(state.PickedCount, categoryId);
        Go(Phase.Rules, state.PickedCount++);
    }

    /// <summary>Ends the quiz although there are categories left to pick.</summary>
    public void Finish()
    {
        if (state.Phase != Phase.Picking || state.PickedCount == 0) throw new QuizException("Das Quiz kann gerade nicht beendet werden.");
        Go(Phase.Final, state.PickedCount - 1);
        PlaySound(Sound.Winner);
    }

    /// <summary>There is no last team yet, so nobody picks. A category that already has answers is kept.</summary>
    private void DrawFirstCategory()
    {
        var index = state.CategoryIds.FindIndex(HasAnswers);
        if (index < 0) index = Random.Shared.Next(state.CategoryIds.Count);
        var id = state.CategoryIds[index];
        state.CategoryIds.RemoveAt(index);
        state.CategoryIds.Insert(0, id);
        state.PickedCount = 1;
    }

    private void StartPicking()
    {
        Go(Phase.Picking, state.PickedCount);
        DrawPicker();
        state.PickOptions = [];
        DrawPickOptions();
    }

    /// <summary>Fills up the options with random unplayed categories; options that are still available stay.</summary>
    private void DrawPickOptions()
    {
        var unplayed = state.CategoryIds.Skip(state.PickedCount).ToArray();
        Random.Shared.Shuffle(unplayed);
        state.PickOptions = state.PickOptions.Intersect(unplayed).Union(unplayed).Take(PickOptionCount).ToList();
    }

    /// <summary>The team with the fewest points picks; ties are decided by lot.</summary>
    private void DrawPicker()
    {
        var last = state.Teams.GroupBy(Total).MinBy(g => g.Key)?.ToArray() ?? [];
        state.PickerId = last.Length == 0 ? null : last[Random.Shared.Next(last.Length)].Id;
    }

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
                if (state.TeamsPick && state.PickedCount == 0) DrawFirstCategory();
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
            // The first category was drawn, so starting again draws anew.
            case Phase.Rules when state.TeamsPick && state.PickedCount == 1 && state.CategoryIndex == 0:
                state.PickedCount = 0;
                Go(Phase.Lobby, 0);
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
        // Long music belongs to one step, short effects may ring out.
        if (state.SoundCommand?.Sound is not (Sound.InputClosed or Sound.Grading)) StopSound();
    }

    // ---- Timer ----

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

    // ---- Hints ----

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

    // ---- Media and sounds on the screen ----

    public void ControlMedia(MediaAction action)
    {
        state.MediaCommand = new MediaCommand(action, state.Version + 1);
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

    // ---- Answers ----

    public void Submit(string teamId, string categoryId, int questionIndex, string[] values)
    {
        FindTeam(teamId);
        var isCurrent = InputOpen && Category!.Id == categoryId && state.QuestionIndex == questionIndex;
        var isLate = recentlyClosed is { } closed && closed.CategoryId == categoryId
            && closed.QuestionIndex == questionIndex && time.GetUtcNow() <= closed.Until;
        if (!isCurrent && !isLate) throw new QuizException("Die Eingabe ist geschlossen.");

        var question = Played(categoryId).Questions[questionIndex];
        if (values.Length != Scoring.MaxPoints(question).Length || values.Any(v => v is null || v.Length > 300))
            throw new QuizException("Ungültige Antwort.");

        if (FindAnswer(categoryId, questionIndex, teamId) is { } answer)
        {
            // A changed answer invalidates an earlier manual grade.
            if (answer.Values.SequenceEqual(values)) return;
            for (var i = 0; i < values.Length; i++)
                if (answer.Values[i] != values[i]) answer.Points[i] = null;
            answer.Values = values;
            answer.HintsUsed = HintsUsedNow(categoryId, questionIndex);
        }
        else
        {
            AddAnswer(categoryId, questionIndex, teamId, new Answer
            {
                Values = values,
                Points = new double?[values.Length],
                HintsUsed = HintsUsedNow(categoryId, questionIndex),
            });
        }
    }

    public void Grade(string teamId, string categoryId, int questionIndex, int slot, double points)
    {
        FindTeam(teamId);
        if (!catalog.ContainsKey(categoryId) || Played(categoryId) is not { } category
            || questionIndex < 0 || questionIndex >= category.Questions.Length
            || slot < 0 || slot >= Scoring.MaxPoints(category.Questions[questionIndex]).Length
            || !double.IsFinite(points))
            throw new QuizException("Ungültige Bewertung.");

        var slotCount = Scoring.MaxPoints(category.Questions[questionIndex]).Length;
        var answer = FindAnswer(categoryId, questionIndex, teamId) ?? AddAnswer(categoryId, questionIndex, teamId, new Answer
        {
            Values = Enumerable.Repeat("", slotCount).ToArray(),
            Points = new double?[slotCount],
        });
        answer.Points[slot] = points;
    }

    private QuestionId IdOf(string categoryId, int questionIndex) => new(categoryId, Played(categoryId).Questions[questionIndex].Key);

    private Answer AddAnswer(string categoryId, int questionIndex, string teamId, Answer answer)
    {
        state.RememberQuestions(catalog[categoryId]);
        return state.Answers[new(IdOf(categoryId, questionIndex), teamId)] = answer;
    }

    public Answer? FindAnswer(string categoryId, int questionIndex, string teamId) =>
        state.Answers.GetValueOrDefault(new(IdOf(categoryId, questionIndex), teamId));

    /// <summary>Points per slot: the quizmaster's grade, otherwise the automatic suggestion.</summary>
    public double[] PointsFor(string categoryId, int questionIndex, string teamId)
    {
        var question = Played(categoryId).Questions[questionIndex];
        var answer = FindAnswer(categoryId, questionIndex, teamId);
        if (answer is null) return new double[Scoring.MaxPoints(question).Length];
        return Scoring.Suggest(question, answer.Values, answer.HintsUsed).Select((points, i) => answer.Points[i] ?? points).ToArray();
    }

    /// <summary>The points as graded, before they are converted.</summary>
    public double RawPoints(string categoryId, string teamId) =>
        Enumerable.Range(0, Played(categoryId).Questions.Length).Sum(q => PointsFor(categoryId, q, teamId).Sum());

    public double MaxRawPoints(string categoryId) => Played(categoryId).Questions.Sum(q => Scoring.MaxPoints(q).Sum());

    /// <summary>Converted, so that all categories weigh the same, and rounded to half points. The joker doubles the result.</summary>
    public double CategoryPoints(string categoryId, Team team)
    {
        var max = MaxRawPoints(categoryId);
        if (max <= 0) return 0;
        var points = Math.Round(RawPoints(categoryId, team.Id) / max * CategoryWorth * 2, MidpointRounding.AwayFromZero) / 2;
        return team.JokerCategoryId == categoryId ? points * 2 : points;
    }

    public double Total(Team team) => team.Adjustment + state.CategoryIds.Sum(id => CategoryPoints(id, team));
}
