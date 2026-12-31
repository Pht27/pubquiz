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

/// <summary>
/// Items to put in order. The first slot has all of them in the chosen order, like "3,0,2".
/// With <paramref name="nameItems"/>, there is another slot for the name of each item, in the order they are shown.
/// </summary>
public class OrderingKind(Item[] ordering, bool nameItems = false) : QuestionKind
{
    private readonly OrderBoard board = OrderBoard.From(ordering);

    public override double[] MaxPoints { get; } = [ordering.Length - 1, .. nameItems ? ordering.Select(_ => 1.0) : []];

    /// <summary>All but one of the items that are in order. A single item always is, so it is worth nothing.</summary>
    public override double[] Suggest(string[] values, int hintsUsed) =>
    [
        Math.Max(0, ItemsInOrder(values).Length - 1),
        .. nameItems ? board.Items.Select((item, i) => IsNamed(item, values[i + 1]) ? 1.0 : 0) : [],
    ];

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
            var position = Position(chosen[i], values);
            var before = best.Take(i).Where(items => Position(items[^1], values) < position);
            best[i] = [.. before.MaxBy(items => items.Length) ?? [], chosen[i]];
        }
        return best.MaxBy(items => items.Length) ?? [];
    }

    /// <summary>
    /// Where the item belongs. If the team took it for another one, that one's place counts,
    /// so mixing up two items costs their names but not the order as well.
    /// </summary>
    private int Position(int item, string[] values)
    {
        var named = nameItems && !IsNamed(board.Items[item], values[item + 1])
            ? Array.FindIndex(ordering, other => IsNamed(other, values[item + 1])) : -1;
        return named >= 0 ? named : Array.IndexOf(board.Solution, item);
    }

    private static bool IsNamed(Item item, string answer) => AnswerMatcher.Matches(new Field("", item.Name!), answer);

    public override string Summary => string.Join(", ", ordering.Select(i => i.Text ?? i.Name));

    public override bool SummaryAddsToText => false;

    public override Item[] Items => ordering;

    public override string? FindProblem(string folder)
    {
        if (ordering.Length < 2 || !Shuffling.AreAllDifferent(ordering)) return "ordering needs at least two items that are all different";
        return nameItems && ordering.Any(i => i.Name is null) ? "nameItems needs a name for every item" : null;
    }

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with
    {
        Fields =
        [
            new FieldView("Reihenfolge", MaxPoints[0], null),
            .. nameItems ? context.ToViews(board.Items, letters: true).Select(i => new FieldView($"Name {i.Label}", 1, i.Name)) : [],
        ],
        Ordering = new OrderingView(context.ToViews(board.Items, letters: true), context.ShowSolution ? board.Solution : null, nameItems),
    };
}
