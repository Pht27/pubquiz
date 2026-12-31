namespace Pubquiz.Api;

// What is going to be played, chosen before a category begins.
public partial class Quiz
{
    /// <summary>Whether no category is running, so that the upcoming ones may be changed.</summary>
    public bool CanChoose => state.Phase is Phase.Lobby or Phase.Picking or Phase.Standings;

    public void SetCategories(string[] ids)
    {
        if (!CanChoose) throw new QuizException("Das geht nur, bevor eine Kategorie beginnt.");
        if (!ids.Take(SettledCount).SequenceEqual(state.CategoryIds.Take(SettledCount)))
            throw new QuizException("Gespielte Kategorien lassen sich nicht mehr ändern.");
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !catalog.ContainsKey(id)))
            throw new QuizException("Ungültige Auswahl an Kategorien.");
        if (ids.FirstOrDefault(id => !IsSelectable(id)) is { } unfinished)
            throw new QuizException($"„{catalog[unfinished].Title}“ ist noch nicht fertig.");
        state.CategoryIds = [.. ids];
        if (state.FirstCategoryId is { } first && !ids.Contains(first)) state.FirstCategoryId = null;
        if (state.Phase == Phase.Lobby) state.PickedCount = 0;
        else if (state.Phase == Phase.Picking) DrawPickOptions();
    }

    public bool IsSelectable(string categoryId) => !catalog[categoryId].Unfinished || state.CategoryIds.Contains(categoryId);

    public void SetTeamsPick(bool enabled)
    {
        if (state.Phase != Phase.Lobby) throw new QuizException("Das Quiz läuft schon.");
        (state.TeamsPick, state.PickedCount) = (enabled, 0);
    }

    /// <summary>Null draws the first category by lot.</summary>
    public void SetFirstCategory(string? categoryId)
    {
        if (state.Phase != Phase.Lobby) throw new QuizException("Das Quiz läuft schon.");
        if (!state.TeamsPick) throw new QuizException("Bei fester Reihenfolge beginnt die oberste Kategorie.");
        if (categoryId is not null && !state.CategoryIds.Contains(categoryId)) throw new QuizException("Diese Kategorie steht nicht zur Wahl.");
        state.FirstCategoryId = categoryId;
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
        if (!CanChoose) throw new QuizException("Das geht nur, bevor eine Kategorie beginnt.");
        if (!catalog.TryGetValue(categoryId, out var category)) throw new QuizException("Diese Kategorie gibt es nicht.");
        if (state.CategoryIds.Take(SettledCount).Contains(categoryId))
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

    public Template ToTemplate(string name) => new(name, [.. state.CategoryIds], state.TeamsPick, new(state.Selections), state.Rounds, state.FirstCategoryId);

    /// <summary>Skips whatever no longer exists in the content or is unfinished.</summary>
    public void Apply(Template template)
    {
        if (state.Phase != Phase.Lobby) throw new QuizException("Das Quiz läuft schon.");
        if (state.Answers.Count > 0) throw new QuizException("In diesem Quiz gibt es schon Antworten. Lege für die Vorlage ein neues an.");
        SetTeamsPick(template.TeamsPick);
        state.Rounds = template.Rounds;
        SetCategories(template.CategoryIds.Where(id => catalog.ContainsKey(id) && IsSelectable(id)).ToArray());
        state.FirstCategoryId = state.CategoryIds.Find(id => id == template.FirstCategoryId);
        state.Selections = template.Selections
            .Where(s => catalog.ContainsKey(s.Key))
            .Select(s => (s.Key, Existing: s.Value.Intersect(catalog[s.Key].Questions.Select(q => q.Key)).ToArray()))
            .Where(s => s.Existing.Length > 0)
            .ToDictionary(s => s.Key, s => s.Existing);
        state.HintsShown.Clear();
        state.QuestionKeys.Clear();
        played.Clear();
    }
}
