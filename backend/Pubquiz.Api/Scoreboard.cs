namespace Pubquiz.Api;

/// <summary>What the answers are worth. Computes everything anew, so ask only once per change.</summary>
/// <param name="played">The category with the questions of this quiz, see <see cref="Quiz.Played"/>.</param>
public class Scoreboard(QuizState state, Func<string, Category> played)
{
    /// <summary>What a perfect category is worth, however many questions it has.</summary>
    public const int CategoryWorth = 10;

    /// <summary>Points per slot: the quizmaster's grade, otherwise the automatic suggestion.</summary>
    public double[] PointsFor(string categoryId, int questionIndex, string teamId)
    {
        var question = played(categoryId).Questions[questionIndex];
        if (!state.Answers.TryGetValue(new(new(categoryId, question.Key), teamId), out var answer))
            return new double[Scoring.MaxPoints(question).Length];
        return Scoring.Suggest(question, answer.Values, answer.HintsUsed).Select((points, i) => answer.Points[i] ?? points).ToArray();
    }

    /// <summary>The points as graded, before they are converted.</summary>
    public double RawPoints(string categoryId, string teamId) =>
        Enumerable.Range(0, played(categoryId).Questions.Length).Sum(q => PointsFor(categoryId, q, teamId).Sum());

    public double MaxRawPoints(string categoryId) => played(categoryId).Questions.Sum(q => Scoring.MaxPoints(q).Sum());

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
