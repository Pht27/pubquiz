namespace Pubquiz.Api;

public record MatchPair(Item Prompt, Item[] Answers);

/// <summary>Match options to prompts. <paramref name="Points"/> count per correct option.</summary>
public record Matching(MatchPair[] Pairs, Item[]? Distractors = null, double Points = 1);

/// <summary>A matching question as played: options are shuffled, solutions are indexes into them.</summary>
public record MatchBoard(Item[] Prompts, Item[] Options, int[][] Solutions)
{
    public static MatchBoard From(Matching matching)
    {
        // The same answer may belong to several prompts but is offered only once.
        var options = Shuffling.Shuffle(matching.Pairs.SelectMany(p => p.Answers).Concat(matching.Distractors ?? [])
            .DistinctBy(Shuffling.Key).ToArray());
        var keys = options.Select(Shuffling.Key).ToList();
        return new MatchBoard(
            matching.Pairs.Select(p => p.Prompt).ToArray(),
            options,
            matching.Pairs.Select(p => p.Answers.Select(a => keys.IndexOf(Shuffling.Key(a))).Order().ToArray()).ToArray());
    }
}

/// <summary>Options that belong to prompts. Every prompt is a slot with the chosen options, like "2,5".</summary>
public class MatchingKind(Matching matching) : QuestionKind
{
    private readonly MatchBoard board = MatchBoard.From(matching);

    public override double[] MaxPoints { get; } = matching.Pairs.Select(p => p.Answers.Length * matching.Points).ToArray();

    public override double[] Suggest(string[] values, int hintsUsed) =>
        board.Solutions.Select((solution, i) =>
            // Ignore surplus choices, so that ticking everything does not pay off.
            ParseIndexes(values[i]).Take(solution.Length).Intersect(solution).Count() * matching.Points).ToArray();

    public override string Summary =>
        string.Join(", ", matching.Pairs.Select(p => p.Prompt.Name ?? p.Answers[0].Text ?? p.Answers[0].Alt ?? p.Prompt.Text ?? "?"));

    public override bool SummaryAddsToText => false;

    public override Item[] Items => [.. matching.Pairs.SelectMany(p => p.Answers.Prepend(p.Prompt)), .. matching.Distractors ?? []];

    public override string? FindProblem(string folder) =>
        matching.Pairs.Length == 0 || matching.Pairs.Any(p => p.Answers.Length == 0) ? "matching needs pairs with answers" : null;

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with
    {
        Fields = MaxPoints.Select((points, i) => new FieldView((i + 1).ToString(), points, null)).ToArray(),
        Matching = new MatchingView(
            context.ToViews(board.Prompts), context.ToViews(board.Options, letters: true),
            board.Solutions.Select(s => s.Length).ToArray(), context.ShowSolution ? board.Solutions : null),
    };
}
