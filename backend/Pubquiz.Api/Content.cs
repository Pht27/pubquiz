using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pubquiz.Api;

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
            return category with { Id = id, Questions = category.Questions.Select(q => ReadOriginal(q, dir)).ToArray() };
        }
        catch (Exception e)
        {
            throw new InvalidDataException($"content/{id}/category.json: {e.Message}", e);
        }
    }

    private static Question ReadOriginal(Question question, string dir) =>
        question.Original is { } file && File.ReadAllText(Path.Combine(dir, file)).Trim() is { Length: > 0 } text
            ? question with { OriginalText = text } : question;

    private static string? FindProblem(Question question, string dir)
    {
        if (new object?[] { question.Fields, question.Matching, question.Grouping, question.Ordering, question.Parliament }.Count(x => x is not null) != 1)
            return "needs exactly one of fields, matching, grouping, ordering and parliament";
        if (question.Fields?.Length == 0) return "has no fields";
        if (question.NameItems && question.Ordering is null) return "nameItems needs ordering";
        if (question.Coloring is not null && question.Fields is null) return "coloring needs fields";
        if (question.Hints is not null && (question.Hints.Length == 0 || question.Fields is null)) return "hints need content and fields";
        if (question.AutoHints && question.Hints is null) return "autoHints needs hints";
        if (question.SolutionVideo is not null && question.YouTubeVideo is null) return "solutionVideo is not a YouTube link";
        if (question.Cloze is not null
            && (question.Gaps.Length == 0 || question.Gaps.Any(gap => gap < 0 || gap >= (question.Fields?.Length ?? 0))))
            return "cloze needs gaps with a field for each";

        if (question.Passage is not null && (question.Fields is null || question.Cloze is not null)) return "passage needs fields and no cloze";
        if (question.Original is not null && question.Passage is null) return "original needs a passage";

        var items = question.Items;
        if (items.Any(i => i.Text is null && i.Images is not { Length: > 0 })) return "an item has neither text nor images";
        var missing = (question.Media ?? []).Concat(question.SolutionMedia ?? []).Select(m => m.File)
            .Concat(items.SelectMany(i => i.Images ?? []))
            .Concat(question.Kind.Files)
            .Concat(question.Original is { } original ? [original] : [])
            .FirstOrDefault(file => !File.Exists(Path.Combine(dir, file)));
        return missing is null ? question.Kind.FindProblem(dir) : $"file {missing} is missing";
    }
}
