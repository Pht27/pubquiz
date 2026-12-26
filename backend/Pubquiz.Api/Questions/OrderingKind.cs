namespace Pubquiz.Api;

/// <summary>An ordering question as played: items are shuffled, the solution lists their indexes in the right order.</summary>
public record OrderBoard(Item[] Items, int[] Solution)
{
    public static OrderBoard From(Item[] ordered)
    {
        var items = Shuffling.Shuffle([.. ordered]);
        var keys = items.Select(Shuffling.Key).ToList();
        return new OrderBoard(items, ordered.Select(i => keys.IndexOf(Shuffling.Key(i))).ToArray());
    }
}

/// <summary>Items to put in order. The only slot has all of them in the chosen order, like "3,0,2".</summary>
public class OrderingKind(Item[] ordering) : QuestionKind
{
    private readonly OrderBoard board = OrderBoard.From(ordering);

    public override double[] MaxPoints { get; } = [ordering.Length - 1];

    /// <summary>All but one of the items that are in order. A single item always is, so it is worth nothing.</summary>
    public override double[] Suggest(string[] values, int hintsUsed) => [Math.Max(0, ItemsInOrder(values).Length - 1)];

    /// <summary>
    /// The items that remain if as few as possible are taken out to make the order right.
    /// Those that were not placed count as taken out.
    /// </summary>
    public override int[] ItemsInOrder(string[] values)
    {
        var chosen = ParseIndexes(values[0]).Where(board.Solution.Contains).ToArray();
        // For every chosen item, the most items in order that end with it.
        var best = new int[chosen.Length][];
        for (var i = 0; i < chosen.Length; i++)
        {
            var position = Array.IndexOf(board.Solution, chosen[i]);
            var before = best.Take(i).Where(items => Array.IndexOf(board.Solution, items[^1]) < position);
            best[i] = [.. before.MaxBy(items => items.Length) ?? [], chosen[i]];
        }
        return best.MaxBy(items => items.Length) ?? [];
    }

    public override string Summary => string.Join(", ", ordering.Select(i => i.Text ?? i.Name));

    public override bool SummaryAddsToText => false;

    public override Item[] Items => ordering;

    public override string? FindProblem(string folder) =>
        ordering.Length < 2 || !Shuffling.AreAllDifferent(ordering) ? "ordering needs at least two items that are all different" : null;

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with
    {
        Fields = [new FieldView("Reihenfolge", MaxPoints[0], null)],
        Ordering = new OrderingView(context.ToViews(board.Items, letters: true), context.ShowSolution ? board.Solution : null),
    };
}
