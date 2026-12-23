namespace Pubquiz.Api;

public enum Role { Screen, Team, Master }

public record CategoryView(string Id, string Title, string? Subtitle, string[] Rules, int QuestionCount);
/// <summary><paramref name="Solution"/> is only set for the quizmaster and during the reveal.</summary>
public record FieldView(string Label, double Points, string? Solution);
public record MediaView(MediaType Type, string Url);
public record QuestionView(string? Text, string? Cloze, MediaView[] Media, MediaView[] SolutionMedia, FieldView[] Fields, string? Note);
public record TimerView(double RemainingMs, double TotalMs);
public record AnswerView(string TeamId, string[] Values, double[] Points, bool[] Graded);
public record TeamView(string Id, string Name, bool Connected, bool HasAnswered, double Total, double CategoryPoints);
public record GradingView(int QuestionIndex, QuestionView Question, AnswerView[] Answers);
public record MasterView(CategoryView[] Catalog, GradingView[] Grading);

public record QuizView(
    string QuizId,
    long Version,
    string Step,
    Phase Phase,
    int CategoryIndex,
    int QuestionIndex,
    CategoryView[] Categories,
    CategoryView? Category,
    QuestionView? Question,
    bool InputOpen,
    TimerView? Timer,
    MediaCommand? MediaCommand,
    TeamView[] Teams,
    AnswerView[] Answers,
    MasterView? Master);

public static class ViewBuilder
{
    public static QuizView Build(
        Quiz quiz, IReadOnlyDictionary<string, Category> catalog, IReadOnlySet<string> connectedTeams,
        DateTimeOffset now, Role role, string? teamId = null)
    {
        var state = quiz.State;
        var category = quiz.Category;
        var isMaster = role == Role.Master;
        var showSolution = isMaster || state.Phase == Phase.Reveal;

        AnswerView BuildAnswer(string categoryId, int questionIndex, Team team, bool withPoints)
        {
            var answer = quiz.FindAnswer(categoryId, questionIndex, team.Id);
            var points = quiz.PointsFor(categoryId, questionIndex, team.Id);
            return new AnswerView(
                team.Id,
                answer?.Values ?? points.Select(_ => "").ToArray(),
                withPoints ? points : [],
                withPoints ? answer?.Points.Select(p => p is not null).ToArray() ?? points.Select(_ => false).ToArray() : []);
        }

        // Teams see their own answer while a question runs; everybody sees all answers during the reveal.
        AnswerView[] answers = quiz.Question is null ? [] : state.Teams
            .Where(t => showSolution || (role == Role.Team && t.Id == teamId))
            .Select(t => BuildAnswer(category!.Id, state.QuestionIndex, t, showSolution))
            .ToArray();

        return new QuizView(
            state.Id, state.Version, quiz.Step, state.Phase, state.CategoryIndex, state.QuestionIndex,
            state.CategoryIds.Select(id => ToView(catalog[id])).ToArray(),
            category is null ? null : ToView(category),
            quiz.Question is null ? null : ToView(category!, quiz.Question, showSolution, isMaster),
            quiz.InputOpen,
            state.TimerEndsAt is { } end ? new TimerView(Math.Max(0, (end - now).TotalMilliseconds), state.TimerTotalSeconds * 1000) : null,
            state.MediaCommand,
            state.Teams.Select(t => new TeamView(
                t.Id, t.Name, connectedTeams.Contains(t.Id),
                quiz.Question is not null && quiz.FindAnswer(category!.Id, state.QuestionIndex, t.Id)?.Values.Any(v => v.Trim() != "") == true,
                quiz.Total(t),
                category is null ? 0 : quiz.CategoryPoints(category.Id, t.Id))).ToArray(),
            answers,
            !isMaster ? null : new MasterView(
                catalog.Values.Select(ToView).ToArray(),
                category is null ? [] : category.Questions
                    .Select((q, i) => new GradingView(i, ToView(category, q, true, true),
                        state.Teams.Select(t => BuildAnswer(category.Id, i, t, true)).ToArray()))
                    .ToArray()));
    }

    private static CategoryView ToView(Category c) => new(c.Id, c.Title, c.Subtitle, c.Rules ?? [], c.Questions.Length);

    private static QuestionView ToView(Category category, Question q, bool showSolution, bool isMaster)
    {
        MediaView[] ToMedia(Media[]? media) =>
            (media ?? []).Select(m => new MediaView(m.Type, $"/media/{category.Id}/{Uri.EscapeDataString(m.File)}")).ToArray();

        return new QuestionView(
            q.Text, q.Cloze, ToMedia(q.Media), showSolution ? ToMedia(q.SolutionMedia) : [],
            q.Fields.Select(f => new FieldView(f.Label, f.Points, showSolution ? f.Solution : null)).ToArray(),
            isMaster ? q.Note : null);
    }
}
