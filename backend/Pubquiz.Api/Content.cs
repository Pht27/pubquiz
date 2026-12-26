using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Pubquiz.Api;

public enum MediaType { Image, Audio, Video }

public record Media(MediaType Type, string File);

/// <summary>
/// With <paramref name="Tolerance"/>, the solution is a number, and answers that are off by at most that much
/// get <paramref name="ToleranceDeduction"/> points less.
/// </summary>
public record Field(
    string Label, string Solution, string[]? Accepted = null, double Points = 1,
    int? Tolerance = null, double ToleranceDeduction = 0.5);

/// <summary>Something to match or group. <paramref name="Name"/> stays hidden until the reveal.</summary>
[JsonConverter(typeof(ItemConverter))]
public record Item(string? Text = null, string[]? Images = null, string? Name = null);

public record MatchPair(Item Prompt, Item[] Answers);

/// <summary>Match options to prompts. <paramref name="Points"/> count per correct option.</summary>
public record Matching(MatchPair[] Pairs, Item[]? Distractors = null, double Points = 1);

/// <summary>The reveal shows <paramref name="Image"/> next to the title.</summary>
public record ItemGroup(string Title, Item[] Items, string[]? Accepted = null, string? Image = null);

/// <summary>
/// Sort items into groups and name what each group has in common, or its <paramref name="TitleLabel"/>, like "Land".
/// </summary>
public record Grouping(ItemGroup[] Groups, double GroupPoints = 1, double TitlePoints = 1, string? TitleLabel = null);

/// <summary>
/// Exactly one of <paramref name="Fields"/>, <paramref name="Matching"/>, <paramref name="Grouping"/> and <paramref name="Ordering"/> is set.
/// <paramref name="Ordering"/> lists items in the right order; their names, like dates, stay hidden until the reveal.
/// In <paramref name="Cloze"/>, each ___ is a gap for the next field, and ___1 one for the first field, which allows repetition.
/// <paramref name="Coloring"/> is an SVG whose areas have to be colored. The solutions of the fields are colors like #e1020c;
/// field n belongs to the elements with data-area="n", which are painted with var(--cN, some gray).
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
    string? Coloring = null)
{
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
    ]))))[..12];

    /// <summary>Everything in hints, matching, grouping and ordering.</summary>
    [JsonIgnore]
    public Item[] Items => [
        .. Hints ?? [],
        .. Matching?.Pairs.SelectMany(p => p.Answers.Prepend(p.Prompt)) ?? [],
        .. Matching?.Distractors ?? [],
        .. Grouping?.Groups.SelectMany(g => g.Items) ?? [],
        .. Ordering ?? [],
    ];

    [JsonIgnore]
    public YouTubeVideo? YouTubeVideo => field ??= SolutionVideo is null ? null : YouTubeVideo.Parse(SolutionVideo);

    [JsonIgnore]
    public MatchBoard? MatchBoard => field ??= Matching is null ? null : MatchBoard.From(Matching);

    [JsonIgnore]
    public GroupBoard? GroupBoard => field ??= Grouping is null ? null : GroupBoard.From(Grouping);

    [JsonIgnore]
    public OrderBoard? OrderBoard => field ??= Ordering is null ? null : OrderBoard.From(Ordering);
}

public partial record YouTubeVideo(string Id, int StartSeconds, string Url)
{
    /// <summary>Understands the usual links (watch, shorts, youtu.be) with an optional start like t=90 or t=1m30s.</summary>
    public static YouTubeVideo? Parse(string url)
    {
        if (IdPattern().Match(url) is not { Success: true } id) return null;
        var start = StartPattern().Match(url);
        int Number(string group) => start.Groups[group].Success ? int.Parse(start.Groups[group].Value) : 0;
        return new YouTubeVideo(id.Groups[1].Value, Number("h") * 3600 + Number("m") * 60 + Number("s"), url);
    }

    [GeneratedRegex(@"^https://(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:.*&)?v=|shorts/)|youtu\.be/)([\w-]{11})(?![\w-])")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"[?&]t=(?:(?<h>\d{1,2})h)?(?:(?<m>\d{1,3})m)?(?:(?<s>\d{1,5})s?)?(?:&|$)")]
    private static partial Regex StartPattern();
}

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
/// Shuffles depending only on the content. Answers are stored as positions, so the order must survive a restart.
/// </summary>
public static class Shuffling
{
    public static string Key(Item item) => $"{item.Text}|{string.Join('|', item.Images ?? [])}";

    public static Item[] Shuffle(Item[] items)
    {
        Random(string.Concat(items.Select(Key))).Shuffle(items);
        return items;
    }

    /// <summary>A random generator that always behaves the same for the same text.</summary>
    public static Random Random(string text) => new(text.Aggregate(17, (hash, c) => unchecked(hash * 31 + c)));
}

/// <summary>Allows plain strings as a short form for items that only have text.</summary>
public class ItemConverter : JsonConverter<Item>
{
    private record Data(string? Text = null, string[]? Images = null, string? Name = null);

    public override Item Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return new Item(reader.GetString());
        var data = JsonSerializer.Deserialize<Data>(ref reader, options)!;
        return new Item(data.Text, data.Images, data.Name);
    }

    public override void Write(Utf8JsonWriter writer, Item value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new Data(value.Text, value.Images, value.Name), options);
}

/// <summary>An <paramref name="Unfinished"/> category cannot be added to a quiz, but quizzes that already have it keep working.</summary>
public record Category(
    string Title, Question[] Questions, string? Subtitle = null, string[]? Rules = null, int Seconds = 60, bool Unfinished = false)
{
    /// <summary>Name of the content folder.</summary>
    public string Id { get; init; } = "";

    public Question? Find(string key) => Array.Find(Questions, q => q.Key == key);

    /// <summary>
    /// The category with only the selected questions (see <see cref="Question.Key"/>), or all of them without a selection.
    /// If there are <paramref name="known"/> ones, they determine the order, and others do not count.
    /// </summary>
    public Category With(string[]? selection, string[]? known)
    {
        var questions = known is null ? Questions : known.Select(Find).OfType<Question>().ToArray();
        // Selected questions may have disappeared with a deployment.
        var selected = questions.Where(q => selection?.Contains(q.Key) == true).ToArray();
        return this with { Questions = selected.Length > 0 ? selected : questions };
    }
}

/// <summary>Loads all categories from <c>content/&lt;id&gt;/category.json</c>. Fails at startup if one is invalid.</summary>
public static class ContentLoader
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static Category[] Load(string root) =>
        Directory.GetDirectories(root)
            .Where(dir => File.Exists(Path.Combine(dir, "category.json")))
            .Order(StringComparer.Ordinal)
            .Select(LoadCategory)
            .ToArray();

    private static Category LoadCategory(string dir)
    {
        var id = Path.GetFileName(dir);
        try
        {
            var category = JsonSerializer.Deserialize<Category>(File.ReadAllText(Path.Combine(dir, "category.json")), Options)
                ?? throw new InvalidDataException("empty file");
            if (category.Questions.Length == 0) throw new InvalidDataException("no questions");
            for (var i = 0; i < category.Questions.Length; i++)
                if (FindProblem(category.Questions[i], dir) is { } problem)
                    throw new InvalidDataException($"question {i + 1}: {problem}");
            if (category.Questions.DistinctBy(q => q.Key).Count() != category.Questions.Length)
                throw new InvalidDataException("two questions look the same to the players");
            return category with { Id = id };
        }
        catch (Exception e)
        {
            throw new InvalidDataException($"content/{id}/category.json: {e.Message}", e);
        }
    }

    private static string? FindProblem(Question question, string dir)
    {
        if (new object?[] { question.Fields, question.Matching, question.Grouping, question.Ordering }.Count(x => x is not null) != 1)
            return "needs exactly one of fields, matching, grouping and ordering";
        if (question.Fields?.Length == 0) return "has no fields";
        if (question.Hints is not null && (question.Hints.Length == 0 || question.Fields is null)) return "hints need content and fields";
        if (question.AutoHints && question.Hints is null) return "autoHints needs hints";
        if (question.Fields?.Any(f => f.Tolerance is not null && !int.TryParse(f.Solution, out _)) == true)
            return "tolerance needs a whole number as solution";
        if (question.SolutionVideo is not null && question.YouTubeVideo is null) return "solutionVideo is not a YouTube link";
        if (question.Cloze is not null
            && (question.Gaps.Length == 0 || question.Gaps.Any(gap => gap < 0 || gap >= (question.Fields?.Length ?? 0))))
            return "cloze needs gaps with a field for each";
        if (question.Coloring is not null)
        {
            if (question.Fields?.All(f => ColorMatcher.IsColor(f.Solution)) != true) return "coloring needs fields with colors like #e1020c";
            var svg = Path.Combine(dir, question.Coloring);
            if (!File.Exists(svg)) return $"file {question.Coloring} is missing";
            var picture = File.ReadAllText(svg);
            for (var i = 1; i <= question.Fields.Length; i++)
                if (!picture.Contains($"data-area=\"{i}\"") || !picture.Contains($"var(--c{i},")) return $"{question.Coloring} has no area {i}";
        }
        if (question.Matching is { } matching && (matching.Pairs.Length == 0 || matching.Pairs.Any(p => p.Answers.Length == 0)))
            return "matching needs pairs with answers";

        var items = question.Items;
        if (items.Any(i => i.Text is null && i.Images is not { Length: > 0 })) return "an item has neither text nor images";
        if (question.Grouping is { } grouping
            && (grouping.Groups.Length == 0 || grouping.Groups.Any(g => g.Items.Length == 0)
                || items.DistinctBy(Shuffling.Key).Count() != items.Length))
            return "grouping needs groups with items that are all different";
        // The phones offer the same number of places in every group.
        if (question.Grouping?.Groups.DistinctBy(g => g.Items.Length).Count() > 1) return "grouping needs groups that are equally large";
        if (question.Ordering is { } ordering && (ordering.Length < 2 || ordering.DistinctBy(Shuffling.Key).Count() != ordering.Length))
            return "ordering needs at least two items that are all different";

        var missing = (question.Media ?? []).Concat(question.SolutionMedia ?? []).Select(m => m.File)
            .Concat(items.SelectMany(i => i.Images ?? []))
            .Concat(question.Grouping?.Groups.Select(g => g.Image).OfType<string>() ?? [])
            .FirstOrDefault(file => !File.Exists(Path.Combine(dir, file)));
        return missing is null ? null : $"file {missing} is missing";
    }
}
