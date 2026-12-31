namespace Pubquiz.Api;

/// <summary>
/// Builds the views of all roles at one moment. They share what is the same for everybody, above all the points,
/// so create a new one after each change.
/// </summary>
public class ViewBuilder(Quiz quiz, IReadOnlySet<string> connectedTeams, DateTimeOffset now)
{
    private readonly QuizState state = quiz.State;
    private readonly CategoryView[] categories = quiz.State.CategoryIds.Select(id => ToView(quiz.Played(id))).ToArray();
    private readonly TeamView[] teams = quiz.State.Teams.Select(t => new TeamView(
        t.Id, t.Name, connectedTeams.Contains(t.Id),
        quiz.Question is not null && quiz.FindAnswer(quiz.Category!.Id, quiz.State.QuestionIndex, t.Id)?.Values.Any(v => v.Trim() != "") == true,
        quiz.Scores.Total(t),
        quiz.Category is null ? 0 : quiz.Scores.CategoryPoints(quiz.Category.Id, t),
        t.JokerCategoryId, quiz.JokerAvailable(t))).ToArray();

    public QuizView Build(Role role, string? teamId = null)
    {
        var category = quiz.Category;
        var isMaster = role == Role.Master;
        var showSolution = isMaster || state.Phase == Phase.Reveal;

        AnswerView BuildAnswer(string categoryId, int questionIndex, Team team, bool withPoints)
        {
            var answer = quiz.FindAnswer(categoryId, questionIndex, team.Id);
            var points = quiz.Scores.PointsFor(categoryId, questionIndex, team.Id);
            var values = answer?.Values ?? points.Select(_ => "").ToArray();
            return new AnswerView(
                team.Id,
                values,
                withPoints ? points : [],
                withPoints ? answer?.Points.Select(p => p is not null).ToArray() ?? points.Select(_ => false).ToArray() : [],
                withPoints ? quiz.Played(categoryId).Questions[questionIndex].Kind.ItemsInOrder(values) : null);
        }

        ReviewView BuildReview(Team team) => new(
            PlayedCategories.Select(c => new CategoryReviewView(
                ToView(c), quiz.Scores.RawPoints(c.Id, team.Id), quiz.Scores.MaxRawPoints(c.Id), quiz.Scores.CategoryPoints(c.Id, team),
                c.Questions.Select((q, i) => new QuestionReviewView(
                    ToView(c, q, quiz.HintsShown(c.Id, i), true, false), BuildAnswer(c.Id, i, team, true))).ToArray())).ToArray(),
            team.Adjustment);

        // Teams see their own answer while a question runs; everybody sees all answers during the reveal.
        AnswerView[] answers = quiz.Question is null ? [] : state.Teams
            .Where(t => showSolution || (role == Role.Team && t.Id == teamId))
            .Select(t => BuildAnswer(category!.Id, state.QuestionIndex, t, showSolution))
            .ToArray();

        return new QuizView(
            state.Code, state.Version, quiz.Step, state.Phase, state.CategoryIndex, state.QuestionIndex,
            categories,
            state.TeamsPick, isMaster || state.Phase != Phase.Lobby ? state.FirstCategoryId : null, quiz.PlannedCount, quiz.RoundCount, state.PickerId, [.. state.PickOptions],
            category is null ? null : ToView(category),
            quiz.Question is null ? null : ToView(category!, quiz.Question, quiz.HintsShown(category!.Id, state.QuestionIndex), showSolution, isMaster),
            quiz.InputOpen,
            state.TimerEndsAt is { } end ? new TimerView(Math.Max(0, (end - now).TotalMilliseconds), state.TimerTotalSeconds * 1000) : null,
            state.StandingsShown,
            state.MediaCommand,
            state.SoundCommand,
            teams,
            answers,
            role == Role.Team && state.Phase == Phase.Final && state.Teams.Find(t => t.Id == teamId) is { } own ? BuildReview(own) : null,
            state.Phase == Phase.Final ? BuildResults() : null,
            !isMaster ? null : new MasterView(
                quiz.SettledCount,
                quiz.Catalog.Keys.Where(quiz.IsSelectable).Select(id => ToView(quiz.Played(id))).ToArray(),
                quiz.CanChoose ? quiz.Catalog.Keys.Where(quiz.IsSelectable).Select(id => ToOptions(quiz, id)).ToArray() : [],
                category is null ? [] : category.Questions
                    .Select((q, i) => new GradingView(i, ToView(category, q, quiz.HintsShown(category.Id, i), true, true),
                        state.Teams.Select(t => BuildAnswer(category.Id, i, t, true)).ToArray()))
                    .ToArray()));
    }

    /// <summary>Skips categories without any answer: they were jumped over, or left when the quizmaster ended the quiz early.</summary>
    private IEnumerable<Category> PlayedCategories => state.CategoryIds.Where(quiz.HasAnswers).Select(quiz.Played);

    private ResultsView BuildResults() => new(
        state.StartedAt ?? state.CreatedAt,
        PlayedCategories.Select(c => new CategoryResultView(
            c.Id, c.Title, state.Teams.ToDictionary(t => t.Id, t => quiz.Scores.CategoryPoints(c.Id, t)))).ToArray(),
        state.Teams.ToDictionary(t => t.Id, t => t.Adjustment));

    private static QuestionOptionsView ToOptions(Quiz quiz, string categoryId)
    {
        var context = new ViewContext(categoryId, ShowSolution: true);
        var played = quiz.Played(categoryId).Questions.Select(q => q.Key).ToHashSet();
        return new QuestionOptionsView(categoryId, quiz.Catalog[categoryId].Questions.Select(q => new QuestionOptionView(
            q.Key,
            q.Text ?? q.Kind.Summary,
            q.Text is null ? q.SolutionText : q.Kind.SummaryAddsToText ? q.Kind.Summary : null,
            FindImage(q) is { } file ? context.Url(file) : null,
            played.Contains(q.Key))).ToArray());
    }

    private static string? FindImage(Question q) =>
        (q.Media ?? []).Concat(q.SolutionMedia ?? []).FirstOrDefault(m => m.Type == MediaType.Image)?.File
            ?? q.Coloring ?? q.Hints?.SelectMany(h => h.Images ?? []).FirstOrDefault();

    private static CategoryView ToView(Category c) => new(
        c.Id, c.Title, c.Subtitle,
        [.. c.Rules ?? [], $"Am Ende wird umgerechnet: Alles richtig ergibt {Scoreboard.CategoryWorth} Punkte."], c.Questions.Length);

    private static QuestionView ToView(Category category, Question q, int hintsShown, bool showSolution, bool isMaster)
    {
        var context = new ViewContext(category.Id, showSolution);
        MediaView[] ToMedia(Media[]? media) => (media ?? []).Select(m => new MediaView(m.Type, context.Url(m.File))).ToArray();

        return q.Kind.AddTo(new QuestionView(q.Text, q.Cloze, ToMedia(q.Media), q.AnyOrder)
        {
            SolutionMedia = showSolution ? ToMedia(q.SolutionMedia) : [],
            SolutionVideo = showSolution ? q.YouTubeVideo : null,
            SolutionText = showSolution ? q.SolutionText : null,
            Passage = q.Passage,
            Original = showSolution ? q.OriginalText : null,
            Hints = q.Hints is null ? null : new HintsView(
                context.ToViews(showSolution ? q.Hints : q.Hints.Take(hintsShown).ToArray()), hintsShown, q.Hints.Length,
                Math.Max(0, q.Kind.MaxPoints.Max() - (hintsShown - 1)), q.AutoHints),
            Note = isMaster ? q.Note : null,
        }, context);
    }
}
