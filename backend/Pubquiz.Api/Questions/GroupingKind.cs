namespace Pubquiz.Api;

/// <summary>The reveal shows <paramref name="Image"/> next to the title.</summary>
public record ItemGroup(string Title, Item[] Items, string[]? Accepted = null, string? Image = null);

/// <summary>
/// Sort items into groups and name what each group has in common, or its <paramref name="TitleLabel"/>, like "Land".
/// With <paramref name="TitleDecoys"/>, teams choose the titles from a list, which contains these wrong ones as well.
/// </summary>
public record Grouping(
    ItemGroup[] Groups, double GroupPoints = 1, double TitlePoints = 1, string? TitleLabel = null, TitleOption[]? TitleDecoys = null);

/// <summary>A title to choose; the image is a file in the content and a URL for the clients.</summary>
public record TitleOption(string Title, string? Image = null);

/// <summary>A grouping question as played: items are shuffled, solutions are indexes into them.</summary>
public record GroupBoard(Item[] Items, int[][] Solutions)
{
    public static GroupBoard From(Grouping grouping)
    {
        var items = Shuffling.Shuffle(grouping.Groups.SelectMany(g => g.Items).ToArray());
        var keys = items.Select(Shuffling.Key).ToList();
        return new GroupBoard(items, grouping.Groups.Select(g => g.Items.Select(i => keys.IndexOf(Shuffling.Key(i))).Order().ToArray()).ToArray());
    }
}

/// <summary>
/// Items to sort into groups, plus what those have in common.
/// Every group has two slots: its items, like "0,3,7", and its title.
/// </summary>
public class GroupingKind(Grouping grouping) : QuestionKind
{
    private readonly GroupBoard board = GroupBoard.From(grouping);

    // Sorted, because the order must neither give away the decoys nor change.
    private readonly TitleOption[]? titles = grouping.TitleDecoys is not { } decoys ? null
        : [.. grouping.Groups.Select(g => new TitleOption(g.Title, g.Image)).Concat(decoys).OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase)];

    public override double[] MaxPoints { get; } =
        grouping.Groups.SelectMany(_ => new[] { grouping.GroupPoints, grouping.TitlePoints }).ToArray();

    public override double[] Suggest(string[] values, int hintsUsed)
    {
        var points = new double[values.Length];
        var solvedGroups = new HashSet<int>();
        var solvedTitles = new HashSet<int>();
        for (var slot = 0; slot < values.Length; slot += 2)
        {
            // Teams may enter the groups in any order, so find the solution their group resembles most.
            var chosen = ParseIndexes(values[slot]);
            var best = Enumerable.Range(0, board.Solutions.Length).MaxBy(g => board.Solutions[g].Intersect(chosen).Count());
            var solution = board.Solutions[best];
            if (solution.ToHashSet().SetEquals(chosen) && solvedGroups.Add(best)) points[slot] = grouping.GroupPoints;

            var isRecognizable = solution.Intersect(chosen).Count() * 2 > solution.Length;
            var group = grouping.Groups[best];
            var isRightTitle = titles is null
                ? AnswerMatcher.Matches(new Field("", group.Title, group.Accepted), values[slot + 1])
                : values[slot + 1] == group.Title;
            if (isRecognizable && isRightTitle && solvedTitles.Add(best))
                points[slot + 1] = grouping.TitlePoints;
        }
        return points;
    }

    public override string Summary => string.Join(", ", grouping.Groups.Select(g => g.Title));

    public override Item[] Items => grouping.Groups.SelectMany(g => g.Items).ToArray();

    public override IEnumerable<string> Files => grouping.Groups.Select(g => g.Image).Concat((grouping.TitleDecoys ?? []).Select(t => t.Image)).OfType<string>();

    public override string? FindProblem(string folder)
    {
        if (grouping.Groups.Length == 0 || grouping.Groups.Any(g => g.Items.Length == 0) || !Shuffling.AreAllDifferent(Items))
            return "grouping needs groups with items that are all different";
        if (titles is not null && titles.DistinctBy(t => t.Title).Count() != titles.Length) return "grouping needs titles that are all different";
        // The phones offer the same number of places in every group.
        return grouping.Groups.DistinctBy(g => g.Items.Length).Count() > 1 ? "grouping needs groups that are equally large" : null;
    }

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with
    {
        Fields = MaxPoints.Select((points, i) => new FieldView(
            i % 2 == 0 ? $"Gruppe {i / 2 + 1}" : $"{grouping.TitleLabel ?? "Gemeinsamkeit"} {i / 2 + 1}", points, null)).ToArray(),
        Grouping = new GroupingView(
            context.ToViews(board.Items), board.Solutions.Length, board.Items.Length / board.Solutions.Length, grouping.TitleLabel,
            titles?.Select(t => t with { Image = t.Image is null ? null : context.Url(t.Image) }).ToArray(),
            context.ShowSolution
                ? grouping.Groups.Select((g, i) => new GroupSolutionView(g.Title, board.Solutions[i], g.Image is null ? null : context.Url(g.Image))).ToArray()
                : null),
    };
}
