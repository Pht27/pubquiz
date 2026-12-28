namespace Pubquiz.Api;

/// <summary>
/// Everything that differs between the kinds of questions. An answer is a list of strings, one per slot;
/// what they mean is up to the kind.
/// </summary>
public abstract class QuestionKind
{
    /// <summary>The maximum points of each slot.</summary>
    public abstract double[] MaxPoints { get; }

    /// <summary>Suggested points of each slot.</summary>
    /// <param name="hintsUsed">Every hint after the first costs one point.</param>
    public abstract double[] Suggest(string[] values, int hintsUsed);

    /// <summary>Describes the solution in a few words, for the quizmaster.</summary>
    public abstract string Summary { get; }

    /// <summary>Whether <see cref="Summary"/> is useful in addition to the text of the question.</summary>
    public virtual bool SummaryAddsToText => true;

    /// <summary>Everything to choose from. If there is anything, answers refer to its positions.</summary>
    public virtual Item[] Items => [];

    /// <summary>Files that are needed apart from those of <see cref="Items"/>.</summary>
    public virtual IEnumerable<string> Files => [];

    /// <summary>Checks the content at the start of the server. All files are known to exist.</summary>
    public abstract string? FindProblem(string folder);

    /// <summary>Adds the slots and what else the clients need for this kind.</summary>
    public abstract QuestionView AddTo(QuestionView view, ViewContext context);

    /// <summary>For kinds in which the order counts: the chosen items that are in the right order among themselves.</summary>
    public virtual int[]? ItemsInOrder(string[] values) => null;

    /// <summary>Reads positions that are saved like "2,5".</summary>
    protected static int[] ParseIndexes(string value) =>
        value.Split(',').Select(part => int.TryParse(part, out var index) ? index : -1).Where(index => index >= 0).Distinct().ToArray();
}

/// <param name="ShowSolution">Whether solutions and names of items may be seen.</param>
public record ViewContext(string CategoryId, bool ShowSolution)
{
    public string Url(string file) => $"/media/{CategoryId}/{Uri.EscapeDataString(file)}";

    /// <summary>Labels the items with numbers or letters.</summary>
    public ItemView[] ToViews(Item[] items, bool letters = false) => items.Select((item, i) => new ItemView(
        letters ? ((char)('A' + i)).ToString() : (i + 1).ToString(),
        item.Text, (item.Images ?? []).Select(Url).ToArray(), ShowSolution ? item.Name : null, item.Alt)).ToArray();
}
