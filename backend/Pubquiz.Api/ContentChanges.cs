namespace Pubquiz.Api;

/// <summary>Fits saved quizzes to the content, which may have changed with a deployment.</summary>
public static class ContentChanges
{
    /// <summary>Updates the state where necessary. Returns false if it no longer goes together with the content.</summary>
    public static bool Adopt(QuizState state, IReadOnlyDictionary<string, Category> catalog)
    {
        var answered = state.Answers.Keys.Select(a => a.Question.CategoryId);
        if (!state.CategoryIds.Concat(answered).All(catalog.ContainsKey)) return false;

        foreach (var id in state.QuestionKeys.Keys.Where(catalog.ContainsKey))
            FollowEdits(state, catalog[id]);

        return state.Answers.All(a => HasSlotsFor(a.Value, state.Played(catalog[a.Key.Question.CategoryId]).Find(a.Key.Question.Key)))
            && (state.CategoryIndex >= state.CategoryIds.Count
                || state.QuestionIndex < state.Played(catalog[state.CategoryIds[state.CategoryIndex]]).Questions.Length);
    }

    private static bool HasSlotsFor(Answer answer, Question? question) =>
        question is not null && Scoring.MaxPoints(question).Length == answer.Values.Length;

    /// <summary>
    /// A question that is gone, with a new one in its place, has only been reworded. Not if there are items to choose,
    /// because answers refer to their positions, and those depend on all of them.
    /// </summary>
    private static void FollowEdits(QuizState state, Category category)
    {
        var known = state.QuestionKeys[category.Id];
        for (var i = 0; i < Math.Min(known.Length, category.Questions.Length); i++)
        {
            var question = category.Questions[i];
            if (category.Find(known[i]) is null && !known.Contains(question.Key) && question.Fields is not null)
                state.RenameQuestion(category.Id, known[i], question.Key);
        }
    }
}
