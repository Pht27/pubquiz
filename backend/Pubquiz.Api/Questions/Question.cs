using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Pubquiz.Api;

public enum MediaType { Image, Audio, Video }

public record Media(MediaType Type, string File);

/// <summary>
/// With <paramref name="Tolerance"/>, the solution is a number, and answers that are off by at most that much
/// get <paramref name="ToleranceDeduction"/> points less.
/// Those that are off by at most <paramref name="FullTolerance"/> get all points.
/// </summary>
public record Field(
    string Label, string Solution, string[]? Accepted = null, double Points = 1,
    int? Tolerance = null, double ToleranceDeduction = 0.5, int FullTolerance = 0);

/// <summary>
/// Exactly one of <paramref name="Fields"/>, <paramref name="Matching"/>, <paramref name="Grouping"/>, <paramref name="Ordering"/>
/// and <paramref name="Parliament"/> is set.
/// <paramref name="Ordering"/> lists items in the right order; their names, like dates, stay hidden until the reveal.
/// With <paramref name="NameItems"/>, teams have to come up with those names as well.
/// In <paramref name="Cloze"/>, each ___ is a gap for the next field, and ___1 one for the first field, which allows repetition.
/// <paramref name="Coloring"/> is an SVG whose areas have to be colored. The solutions of the fields are colors like #e1020c;
/// field n belongs to the elements with data-area="n", which are painted with var(--cN, some gray).
/// <paramref name="Passage"/> is a text to recognize. <paramref name="Original"/> is a text file with what it is based on,
/// which the reveal shows next to it unless the file is empty.
/// With <paramref name="AnyOrder"/>, each answer may go into any of the fields.
/// With <paramref name="AutoHints"/>, the timer runs per hint and shows the next one when it ends.
/// </summary>
public partial record Question(
    Field[]? Fields = null,
    Matching? Matching = null,
    Grouping? Grouping = null,
    Item[]? Ordering = null,
    string? Text = null,
    string? Cloze = null,
    bool AnyOrder = false,
    Item[]? Hints = null,
    bool AutoHints = false,
    Media[]? Media = null,
    Media[]? SolutionMedia = null,
    string? SolutionVideo = null,
    string? SolutionText = null,
    string? Note = null,
    int? Seconds = null,
    string? Coloring = null,
    Parliament? Parliament = null,
    string? Passage = null,
    string? Original = null,
    bool NameItems = false)
{
    /// <summary>The content of the file <see cref="Original"/>.</summary>
    [JsonIgnore]
    public string? OriginalText { get; init; }

    /// <summary>The field index of each gap in <see cref="Cloze"/>.</summary>
    [JsonIgnore]
    public int[] Gaps
    {
        get
        {
            var next = 0;
            return GapPattern().Matches(Cloze ?? "")
                .Select(m => m.Groups[1].Success ? int.Parse(m.Groups[1].Value) - 1 : next++).ToArray();
        }
    }

    // Mirrored in frontend/src/lib/cloze.ts
    [GeneratedRegex(@"___(\d)?")]
    private static partial Regex GapPattern();

    /// <summary>
    /// Identifies the question within its category by what the players get to see. So a saved selection survives
    /// corrected solutions and new or reordered questions.
    /// </summary>
    [JsonIgnore]
    public string Key => field ??= Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', [
        Text, Cloze,
        .. (Media ?? []).Select(m => m.File),
        .. (Fields ?? []).Select(f => f.Label),
        .. Items.Select(Shuffling.Key),
        .. Coloring is null ? [] : new[] { Coloring },
        .. Passage is null ? [] : new[] { Passage },
    ]))))[..12];

    /// <summary>All hints and everything to choose from.</summary>
    [JsonIgnore]
    public Item[] Items => [.. Hints ?? [], .. Kind.Items];

    [JsonIgnore]
    public YouTubeVideo? YouTubeVideo => field ??= SolutionVideo is null ? null : YouTubeVideo.Parse(SolutionVideo);

    /// <summary>The only place that finds out what kind a question is.</summary>
    [JsonIgnore]
    public QuestionKind Kind => field ??= this switch
    {
        { Matching: { } matching } => new MatchingKind(matching),
        { Grouping: { } grouping } => new GroupingKind(grouping),
        { Ordering: { } ordering } => new OrderingKind(ordering, NameItems),
        { Parliament: { } parliament } => new ParliamentKind(parliament),
        { Coloring: { } picture, Fields: { } fields } => new ColoringKind(picture, fields),
        { Fields: { } fields } => new TextKind(fields, AnyOrder),
        _ => throw new InvalidOperationException("The question asks for nothing."),
    };
}
