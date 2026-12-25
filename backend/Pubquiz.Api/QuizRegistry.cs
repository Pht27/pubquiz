using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

public record QuizSummary(string Code, DateTimeOffset CreatedAt, Phase Phase, string[] Teams);

/// <summary>All quizzes on this server, one file each.</summary>
public sealed class QuizRegistry : IDisposable
{
    public const string NotFound = "Dieses Quiz gibt es nicht.";

    /// <summary>No vowels, so that codes never form words; no look-alikes.</summary>
    private const string CodeLetters = "BCDFGHJKLMNPQRSTVWXZ";
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    private readonly ConcurrentDictionary<string, QuizSession> sessions = new();
    private readonly IReadOnlyDictionary<string, Category> catalog;
    private readonly IHubContext<QuizHub> hub;
    private readonly ILogger<QuizRegistry> logger;
    private readonly TimeProvider time;
    private readonly string directory;

    public QuizRegistry(
        IReadOnlyDictionary<string, Category> catalog, IHubContext<QuizHub> hub, ILogger<QuizRegistry> logger,
        TimeProvider time, IConfiguration configuration)
    {
        (this.catalog, this.hub, this.logger, this.time) = (catalog, hub, logger, time);
        directory = Path.Combine(configuration["DataPath"] ?? "data", "quizzes");
        Directory.CreateDirectory(directory);
        foreach (var file in Directory.GetFiles(directory, "*.json"))
        {
            if (File.GetLastWriteTimeUtc(file) < time.GetUtcNow() - MaxAge) File.Delete(file);
            else if (LoadState(file) is { } state) sessions[state.Code] = Open(state);
        }
    }

    public QuizSession Get(string code) =>
        sessions.TryGetValue(code.ToUpperInvariant(), out var session) ? session : throw new QuizException(NotFound);

    public async Task<QuizSession> CreateAsync()
    {
        while (true)
        {
            var code = new string(Random.Shared.GetItems<char>(CodeLetters, 4));
            var session = Open(new QuizState { Code = code, CreatedAt = time.GetUtcNow() });
            if (sessions.TryAdd(code, session))
            {
                await session.SaveAsync();
                return session;
            }
            session.Dispose();
        }
    }

    public async Task DeleteAsync(string code)
    {
        var session = Get(code);
        await session.DeleteAsync();
        sessions.TryRemove(session.Code, out _);
    }

    /// <summary>Newest first.</summary>
    public async Task<QuizSummary[]> ListAsync()
    {
        var result = new List<QuizSummary>();
        foreach (var session in sessions.Values)
        {
            try { result.Add(await session.SummarizeAsync()); }
            catch (QuizException) { /* deleted in the meantime */ }
        }
        return result.OrderByDescending(q => q.CreatedAt).ToArray();
    }

    private QuizSession Open(QuizState state) =>
        new(state, Path.Combine(directory, state.Code + ".json"), catalog, hub, logger, time);

    private QuizState? LoadState(string file)
    {
        try
        {
            var state = JsonSerializer.Deserialize<QuizState>(File.ReadAllText(file))!;
            if (FitsCatalog(state)) return state;
            logger.LogWarning("{File} does not fit the current content", file);
        }
        catch (JsonException e)
        {
            logger.LogError(e, "{File} is unreadable", file);
        }
        File.Move(file, file + ".bak", overwrite: true);
        return null;
    }

    /// <summary>Content may have changed with a deployment since the state was saved.</summary>
    private bool FitsCatalog(QuizState state) =>
        state.CategoryIds.All(catalog.ContainsKey)
        && (state.CategoryIndex >= state.CategoryIds.Count
            || state.QuestionIndex < Played(state, state.CategoryIds[state.CategoryIndex])!.Questions.Length)
        && state.Answers.All(entry =>
        {
            var parts = entry.Key.Split('/');
            return Played(state, parts[0]) is { } category
                && SelectionExists(state, parts[0])
                && int.Parse(parts[1]) is var index && index < category.Questions.Length
                && Scoring.MaxPoints(category.Questions[index]).Length == entry.Value.Values.Length;
        });

    private Category? Played(QuizState state, string categoryId) =>
        catalog.GetValueOrDefault(categoryId)?.With(state.Selections.GetValueOrDefault(categoryId));

    /// <summary>If a selected question is gone, the answers no longer belong to the right positions.</summary>
    private bool SelectionExists(QuizState state, string categoryId) =>
        state.Selections.GetValueOrDefault(categoryId)?.All(key => catalog[categoryId].Questions.Any(q => q.Key == key)) != false;

    public void Dispose()
    {
        foreach (var session in sessions.Values) session.Dispose();
    }
}
