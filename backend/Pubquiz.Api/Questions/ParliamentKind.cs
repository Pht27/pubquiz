namespace Pubquiz.Api;

/// <summary>
/// Parties to assign to their share of the seats. <paramref name="Parties"/> maps everything to choose from, decoys included,
/// to its color. The chart shows <paramref name="Seats"/> from left to right in the given order, and
/// <paramref name="Others"/>, members of tiny parties or without a parliamentary group, at the end. Nobody has to guess those.
/// </summary>
public record Parliament(OrderedDictionary<string, string> Parties, OrderedDictionary<string, int> Seats, int Others = 0);

/// <summary>Every party in the parliament is a slot with the position of the chosen party, like "3".</summary>
public class ParliamentKind(Parliament parliament) : QuestionKind
{
    private readonly string[] parties = [.. parliament.Parties.Keys];
    private readonly KeyValuePair<string, int>[] seats = [.. parliament.Seats];

    public override double[] MaxPoints { get; } = parliament.Seats.Select(_ => 1.0).ToArray();

    public override double[] Suggest(string[] values, int hintsUsed)
    {
        // Parties with equally many seats look the same, so they may be swapped, but each counts only once.
        var used = new HashSet<string>();
        return seats.Select((slot, i) =>
            ParseIndexes(values[i]) is [var index] && index < parties.Length
            && parliament.Seats.TryGetValue(parties[index], out var count) && count == slot.Value
            && used.Add(parties[index]) ? 1.0 : 0).ToArray();
    }

    public override string Summary => string.Join(" · ", seats.Select(s => $"{s.Key} {Percentage(s.Value)}"));

    public override Item[] Items => parties.Select(p => new Item(p)).ToArray();

    public override string? FindProblem(string folder)
    {
        if (seats.Length == 0 || seats.Any(s => s.Value <= 0) || parliament.Others < 0) return "parliament needs parties with seats";
        if (seats.FirstOrDefault(s => !parliament.Parties.ContainsKey(s.Key)).Key is { } unknown) return $"{unknown} is missing in parties";
        return parliament.Parties.Values.All(ColorMatcher.IsColor) ? null : "parties need colors like #e1020c";
    }

    public override QuestionView AddTo(QuestionView view, ViewContext context) => view with
    {
        Fields = seats.Select(slot => new FieldView(Percentage(slot.Value), 1,
            context.ShowSolution ? string.Join(" oder ", seats.Where(s => s.Value == slot.Value).Select(s => s.Key)) : null)).ToArray(),
        Parliament = new ParliamentView(
            parliament.Parties.Select(p => new PartyView(p.Key, p.Value)).ToArray(),
            seats.Select(s => s.Value).ToArray(), parliament.Others, Percentage(parliament.Others),
            context.ShowSolution ? seats.Select(s => Array.IndexOf(parties, s.Key)).ToArray() : null),
    };

    private string Percentage(int count)
    {
        var tenths = (int)Math.Round(1000.0 * count / (seats.Sum(s => s.Value) + parliament.Others), MidpointRounding.AwayFromZero);
        return $"{tenths / 10},{tenths % 10} %";
    }
}
