using System.Collections.Immutable;
using System.Text.Json;

namespace Pubquiz.Api;

/// <summary>A prepared setup for new quizzes. See <see cref="QuizState"/> for the meaning of the properties.</summary>
public record Template(string Name, string[] CategoryIds, bool TeamsPick, Dictionary<string, string[]> Selections, int? Rounds = null);

/// <summary>Saved templates, shared by all quizzes, in one file next to the quizzes.</summary>
public sealed class TemplateStore
{
    private readonly string file;
    private readonly SemaphoreSlim gate = new(1, 1);
    private ImmutableSortedDictionary<string, Template> templates;

    public TemplateStore(IConfiguration configuration, ILogger<TemplateStore> logger)
    {
        var directory = configuration["DataPath"] ?? "data";
        Directory.CreateDirectory(directory);
        file = Path.Combine(directory, "templates.json");
        templates = Load(logger).ToImmutableSortedDictionary(t => t.Name, t => t, StringComparer.OrdinalIgnoreCase);
    }

    public string[] Names => templates.Values.Select(t => t.Name).ToArray();

    public Template Get(string name) => templates.GetValueOrDefault(name) ?? throw new QuizException("Diese Vorlage gibt es nicht mehr.");

    /// <summary>Replaces a template with the same name.</summary>
    public Task SaveAsync(Template template)
    {
        var name = template.Name.Trim();
        if (name.Length is 0 or > 40) throw new QuizException("Der Name der Vorlage muss 1 bis 40 Zeichen haben.");
        if (template.CategoryIds.Length == 0) throw new QuizException("Wähle zuerst mindestens eine Kategorie.");
        return ChangeAsync(t => t.Remove(name).Add(name, template with { Name = name }));
    }

    public Task DeleteAsync(string name) => ChangeAsync(t => t.Remove(name));

    private async Task ChangeAsync(Func<ImmutableSortedDictionary<string, Template>, ImmutableSortedDictionary<string, Template>> change)
    {
        await gate.WaitAsync();
        try
        {
            var changed = change(templates);
            // Write to a temporary file first, so a crash cannot leave a half-written file behind.
            await File.WriteAllTextAsync(file + ".tmp", JsonSerializer.Serialize(changed.Values));
            File.Move(file + ".tmp", file, overwrite: true);
            templates = changed;
        }
        finally { gate.Release(); }
    }

    private Template[] Load(ILogger logger)
    {
        if (!File.Exists(file)) return [];
        try { return JsonSerializer.Deserialize<Template[]>(File.ReadAllText(file))!; }
        catch (JsonException e)
        {
            logger.LogError(e, "{File} is unreadable", file);
            File.Move(file, file + ".bak", overwrite: true);
            return [];
        }
    }
}
