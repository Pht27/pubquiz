namespace Pubquiz.Api;

// Answers and their grades.
public partial class Quiz
{
    public bool HasAnswers(string categoryId) => state.Answers.Keys.Any(a => a.Question.CategoryId == categoryId);

    public void Submit(string teamId, string categoryId, int questionIndex, string[] values)
    {
        FindTeam(teamId);
        var isCurrent = InputOpen && Category!.Id == categoryId && state.QuestionIndex == questionIndex;
        var isLate = recentlyClosed is { } closed && closed.CategoryId == categoryId
            && closed.QuestionIndex == questionIndex && time.GetUtcNow() <= closed.Until;
        if (!isCurrent && !isLate) throw new QuizException("Die Eingabe ist geschlossen.");

        var question = Played(categoryId).Questions[questionIndex];
        if (values.Length != question.Kind.MaxPoints.Length || values.Any(v => v is null || v.Length > 300))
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
            || slot < 0 || slot >= category.Questions[questionIndex].Kind.MaxPoints.Length
            || !double.IsFinite(points))
            throw new QuizException("Ungültige Bewertung.");

        var slotCount = category.Questions[questionIndex].Kind.MaxPoints.Length;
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
}
