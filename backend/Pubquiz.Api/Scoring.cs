namespace Pubquiz.Api;

/// <summary>
/// Every answer is a list of strings, one per slot:
/// a text field; a color ("#e1020c"); items in the chosen order ("3,0,2"); the chosen options of a prompt ("2,5"); or, per group, its items ("0,3,7") followed by its title.
/// </summary>
public static class Scoring
{
    /// <summary>The maximum points of each slot.</summary>
    public static double[] MaxPoints(Question question) =>
        question.MatchBoard is { } match ? match.Solutions.Select(s => s.Length * question.Matching!.Points).ToArray()
        : question.Grouping is { } grouping ? grouping.Groups.SelectMany(_ => new[] { grouping.GroupPoints, grouping.TitlePoints }).ToArray()
        : question.Ordering is { } ordering ? [ordering.Length - 1]
        : question.Fields!.Select(f => f.Points).ToArray();

    /// <summary>Suggested points of each slot. Every hint after the first costs one point.</summary>
    public static double[] Suggest(Question question, string[] values, int hintsUsed)
    {
        if (question.MatchBoard is { } match)
            return match.Solutions.Select((solution, i) =>
                // Ignore surplus choices, so that ticking everything does not pay off.
                ParseIndexes(values[i]).Take(solution.Length).Intersect(solution).Count() * question.Matching!.Points).ToArray();

        if (question.GroupBoard is { } board) return SuggestGroups(question.Grouping!, board, values);

        if (question.OrderBoard is { } order) return [SuggestOrder(order, values[0])];

        if (question.Coloring is not null)
            return question.Fields!.Select((field, i) => field.Points * ColorMatcher.Share(field.Solution, values[i])).ToArray();

        // Every field can be solved only once, so naming the same solution twice does not count twice.
        var open = question.Fields!.ToList();
        return values.Select((value, i) =>
        {
            var field = question.AnyOrder
                ? open.Find(f => AnswerMatcher.Deduction(f, value) is not null)
                : question.Fields![i];
            if (field is null || AnswerMatcher.Deduction(field, value) is not { } deduction) return 0;
            open.Remove(field);
            return Math.Max(0, field.Points - deduction - (hintsUsed - 1));
        }).ToArray();
    }

    /// <summary>
    /// All but one of the items that are in order. A single item always is, so it is worth nothing.
    /// </summary>
    private static double SuggestOrder(OrderBoard board, string value) => Math.Max(0, ItemsInOrder(board, value).Length - 1);

    /// <summary>
    /// The items that remain if as few as possible are taken out to make the order right.
    /// Those that were not placed count as taken out.
    /// </summary>
    public static int[] ItemsInOrder(OrderBoard board, string value)
    {
        var chosen = ParseIndexes(value).Where(board.Solution.Contains).ToArray();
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

    private static double[] SuggestGroups(Grouping grouping, GroupBoard board, string[] values)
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
            if (isRecognizable && AnswerMatcher.Matches(new Field("", group.Title, group.Accepted), values[slot + 1]) && solvedTitles.Add(best))
                points[slot + 1] = grouping.TitlePoints;
        }
        return points;
    }

    private static int[] ParseIndexes(string value) =>
        value.Split(',').Select(part => int.TryParse(part, out var index) ? index : -1).Where(index => index >= 0).Distinct().ToArray();
}
