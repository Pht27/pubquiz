using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pubquiz.Api;

public enum MediaType { Image, Audio, Video }

public record Media(MediaType Type, string File);

public record Field(string Label, string Solution, string[]? Accepted = null, double Points = 1);

public record Question(
    Field[] Fields,
    string? Text = null,
    string? Cloze = null,
    Media[]? Media = null,
    Media[]? SolutionMedia = null,
    string? Note = null,
    int? Seconds = null);

public record Category(string Title, Question[] Questions, string? Subtitle = null, string[]? Rules = null, int Seconds = 60)
{
    /// <summary>Name of the content folder.</summary>
    public string Id { get; init; } = "";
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
            Validate(category, dir);
            return category with { Id = id };
        }
        catch (Exception e)
        {
            throw new InvalidDataException($"content/{id}/category.json: {e.Message}", e);
        }
    }

    private static void Validate(Category category, string dir)
    {
        if (category.Questions.Length == 0) throw new InvalidDataException("no questions");

        foreach (var (question, index) in category.Questions.Select((q, i) => (q, i + 1)))
        {
            if (question.Fields.Length == 0) throw new InvalidDataException($"question {index} has no fields");

            var gaps = question.Cloze?.Split("___").Length - 1;
            if (gaps is not null && gaps != question.Fields.Length)
                throw new InvalidDataException($"question {index} has {gaps} gaps but {question.Fields.Length} fields");

            foreach (var media in (question.Media ?? []).Concat(question.SolutionMedia ?? []))
                if (!File.Exists(Path.Combine(dir, media.File)))
                    throw new InvalidDataException($"question {index}: file {media.File} is missing");
        }
    }
}
