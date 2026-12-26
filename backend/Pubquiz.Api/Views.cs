namespace Pubquiz.Api;

public enum Role { Screen, Team, Master }

public record CategoryView(string Id, string Title, string? Subtitle, string[] Rules, int QuestionCount);
// Solutions and item names are only set for the quizmaster and during the reveal.
public record FieldView(string Label, double Points, string? Solution, bool IsNumber = false);
public record ItemView(string Label, string? Text, string[] Images, string? Name);
/// <summary><paramref name="Counts"/>: how many options belong to each prompt.</summary>
public record MatchingView(ItemView[] Prompts, ItemView[] Options, int[] Counts, int[][]? Solutions);
public record GroupSolutionView(string Title, int[] Items, string? Image);
public record GroupingView(ItemView[] Items, int GroupCount, int GroupSize, string? TitleLabel, GroupSolutionView[]? Solutions);
/// <summary><paramref name="Solution"/> lists the indexes of the items in the right order.</summary>
public record OrderingView(ItemView[] Items, int[]? Solution);
/// <summary>
/// <paramref name="Items"/> has only the visible hints unless solutions may be seen;
/// <paramref name="Worth"/> is what an answer given now is worth.
/// </summary>
public record HintsView(ItemView[] Items, int Shown, int Total, double Worth, bool Auto);
public record MediaView(MediaType Type, string Url);
public record QuestionView(string? Text, string? Cloze, MediaView[] Media, MediaView[] SolutionMedia, YouTubeVideo? SolutionVideo,
    FieldView[] Fields, bool AnyOrder, MatchingView? Matching, GroupingView? Grouping, OrderingView? Ordering, HintsView? Hints, string? Coloring, string? SolutionText, string? Note);
public record TimerView(double RemainingMs, double TotalMs);
public record AnswerView(string TeamId, string[] Values, double[] Points, bool[] Graded);
/// <summary><paramref name="CategoryPoints"/> are converted and doubled by the joker, unlike the points of single answers.</summary>
public record TeamView(string Id, string Name, bool Connected, bool HasAnswered, double Total, double CategoryPoints,
    string? JokerCategoryId, bool JokerAvailable);
public record GradingView(int QuestionIndex, QuestionView Question, AnswerView[] Answers);
public record QuestionReviewView(QuestionView Question, AnswerView Answer);
public record CategoryReviewView(CategoryView Category, double RawPoints, double MaxRawPoints, double Points, QuestionReviewView[] Questions);
/// <summary>A team's own answers to everything that was played. <paramref name="Adjustment"/> is the quizmaster's manual correction.</summary>
public record ReviewView(CategoryReviewView[] Categories, double Adjustment);
/// <summary><paramref name="Selected"/>: whether the question is played in this quiz.</summary>
public record QuestionOptionView(string Key, string Title, string? Detail, string? Image, bool Selected);
public record QuestionOptionsView(string CategoryId, QuestionOptionView[] Questions);
/// <summary><paramref name="Options"/> is only filled while categories can be chosen.</summary>
public record MasterView(CategoryView[] Catalog, QuestionOptionsView[] Options, GradingView[] Grading);

public record QuizView(
    string Code,
    long Version,
    string Step,
    Phase Phase,
    int CategoryIndex,
    int QuestionIndex,
    CategoryView[] Categories,
    bool TeamsPick,
    int PlannedCount,
    int RoundCount,
    string? PickerId,
    string[] PickOptions,
    CategoryView? Category,
    QuestionView? Question,
    bool InputOpen,
    TimerView? Timer,
    MediaCommand? MediaCommand,
    SoundCommand? SoundCommand,
    TeamView[] Teams,
    AnswerView[] Answers,
    ReviewView? Review,
    MasterView? Master);

public static class ViewBuilder
{
    public static QuizView Build(
        Quiz quiz, IReadOnlySet<string> connectedTeams,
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

        // Skips categories without any answer: they were jumped over, or left when the quizmaster ended the quiz early.
        ReviewView BuildReview(Team team) => new(
            state.CategoryIds.Where(quiz.HasAnswers).Select(quiz.Played).Select(c => new CategoryReviewView(
                ToView(c), quiz.RawPoints(c.Id, team.Id), quiz.MaxRawPoints(c.Id), quiz.CategoryPoints(c.Id, team),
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
            state.CategoryIds.Select(id => ToView(quiz.Played(id))).ToArray(),
            state.TeamsPick, quiz.PlannedCount, quiz.RoundCount, state.PickerId, [.. state.PickOptions],
            category is null ? null : ToView(category),
            quiz.Question is null ? null : ToView(category!, quiz.Question, quiz.HintsShown(category!.Id, state.QuestionIndex), showSolution, isMaster),
            quiz.InputOpen,
            state.TimerEndsAt is { } end ? new TimerView(Math.Max(0, (end - now).TotalMilliseconds), state.TimerTotalSeconds * 1000) : null,
            state.MediaCommand,
            state.SoundCommand,
            state.Teams.Select(t => new TeamView(
                t.Id, t.Name, connectedTeams.Contains(t.Id),
                quiz.Question is not null && quiz.FindAnswer(category!.Id, state.QuestionIndex, t.Id)?.Values.Any(v => v.Trim() != "") == true,
                quiz.Total(t),
                category is null ? 0 : quiz.CategoryPoints(category.Id, t),
                t.JokerCategoryId, quiz.JokerAvailable(t))).ToArray(),
            answers,
            role == Role.Team && state.Phase == Phase.Final && state.Teams.Find(t => t.Id == teamId) is { } own ? BuildReview(own) : null,
            !isMaster ? null : new MasterView(
                quiz.Catalog.Keys.Where(quiz.IsSelectable).Select(id => ToView(quiz.Played(id))).ToArray(),
                state.Phase is Phase.Lobby or Phase.Picking ? quiz.Catalog.Keys.Where(quiz.IsSelectable).Select(id => ToOptions(quiz, id)).ToArray() : [],
                category is null ? [] : category.Questions
                    .Select((q, i) => new GradingView(i, ToView(category, q, quiz.HintsShown(category.Id, i), true, true),
                        state.Teams.Select(t => BuildAnswer(category.Id, i, t, true)).ToArray()))
                    .ToArray()));
    }

    private static QuestionOptionsView ToOptions(Quiz quiz, string categoryId)
    {
        var category = quiz.Catalog[categoryId];
        var played = quiz.Played(categoryId).Questions.Select(q => q.Key).ToHashSet();
        return new QuestionOptionsView(categoryId,
            category.Questions.Select(q => new QuestionOptionView(q.Key, Title(q), Detail(q), Image(q), played.Contains(q.Key))).ToArray());

        static string Title(Question q) => q.Text ?? (
            q.Matching is { } matching ? string.Join(", ", matching.Pairs.Select(p => p.Prompt.Name ?? p.Answers[0].Text ?? p.Prompt.Text ?? "?"))
            : q.Grouping is { } grouping ? string.Join(", ", grouping.Groups.Select(g => g.Title))
            : q.Ordering is { } ordering ? string.Join(", ", ordering.Select(i => i.Text ?? i.Name))
            : Solutions(q));

        static string? Detail(Question q) =>
            q.Text is null ? q.SolutionText
            : q.Grouping is { } grouping ? string.Join(", ", grouping.Groups.Select(g => g.Title))
            : q.Coloring is not null ? string.Join(" · ", q.Fields!.Select(f => f.Label))
            : q.Fields is null ? null : Solutions(q);

        static string Solutions(Question q) => string.Join(" · ", q.Fields!.Select(f => f.Solution));

        string? Image(Question q) =>
            ((q.Media ?? []).Concat(q.SolutionMedia ?? []).FirstOrDefault(m => m.Type == MediaType.Image)?.File
                ?? q.Coloring ?? q.Hints?.SelectMany(h => h.Images ?? []).FirstOrDefault()) is { } file ? Url(categoryId, file) : null;
    }

    private static string Url(string categoryId, string file) => $"/media/{categoryId}/{Uri.EscapeDataString(file)}";

    private static CategoryView ToView(Category c) => new(c.Id, c.Title, c.Subtitle, [.. c.Rules ?? [], $"Am Ende wird umgerechnet: Alles richtig ergibt {Quiz.CategoryWorth} Punkte."], c.Questions.Length);

    private static QuestionView ToView(Category category, Question q, int hintsShown, bool showSolution, bool isMaster)
    {
        string Url(string file) => ViewBuilder.Url(category.Id, file);
        MediaView[] ToMedia(Media[]? media) => (media ?? []).Select(m => new MediaView(m.Type, Url(m.File))).ToArray();
        ItemView[] ToItems(Item[] items, bool letters = false) => items.Select((item, i) => new ItemView(
            letters ? ((char)('A' + i)).ToString() : (i + 1).ToString(),
            item.Text, (item.Images ?? []).Select(Url).ToArray(), showSolution ? item.Name : null)).ToArray();

        var points = Scoring.MaxPoints(q);
        FieldView[] fields = q.Fields is not null
            ? q.Fields.Select(f => new FieldView(f.Label, f.Points, showSolution ? f.Solution : null, f.Tolerance is not null)).ToArray()
            : q.Matching is not null
                ? points.Select((p, i) => new FieldView((i + 1).ToString(), p, null)).ToArray()
            : q.Ordering is not null
                ? [new FieldView("Reihenfolge", points[0], null)]
                : points.Select((p, i) => new FieldView(i % 2 == 0 ? $"Gruppe {i / 2 + 1}" : $"{q.Grouping!.TitleLabel ?? "Gemeinsamkeit"} {i / 2 + 1}", p, null)).ToArray();

        return new QuestionView(
            q.Text, q.Cloze, ToMedia(q.Media), showSolution ? ToMedia(q.SolutionMedia) : [], showSolution ? q.YouTubeVideo : null,
            fields, q.AnyOrder,
            q.MatchBoard is not { } match ? null : new MatchingView(
                ToItems(match.Prompts), ToItems(match.Options, letters: true),
                match.Solutions.Select(s => s.Length).ToArray(), showSolution ? match.Solutions : null),
            q.GroupBoard is not { } board ? null : new GroupingView(
                ToItems(board.Items), board.Solutions.Length, board.Items.Length / board.Solutions.Length, q.Grouping!.TitleLabel,
                showSolution ? q.Grouping.Groups.Select((g, i) => new GroupSolutionView(g.Title, board.Solutions[i], g.Image is null ? null : Url(g.Image))).ToArray() : null),
            q.OrderBoard is not { } order ? null : new OrderingView(ToItems(order.Items, letters: true), showSolution ? order.Solution : null),
            q.Hints is null ? null : new HintsView(
                ToItems(showSolution ? q.Hints : q.Hints.Take(hintsShown).ToArray()), hintsShown, q.Hints.Length,
                Math.Max(0, points.Max() - (hintsShown - 1)), q.AutoHints),
            q.Coloring is null ? null : Url(q.Coloring),
            showSolution ? q.SolutionText : null,
            isMaster ? q.Note : null);
    }
}
