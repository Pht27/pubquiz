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
    /// <summary>Quizzes that have not changed for so long are deleted.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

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
        DeleteOldFiles("*");
        foreach (var file in Directory.GetFiles(directory, "*.json"))
            if (LoadState(file) is { } state) sessions[state.Code] = Open(state);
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

    /// <summary>Deletes quizzes and files that were set aside, once they have not changed for <see cref="MaxAge"/>.</summary>
    public async Task DeleteOldAsync()
    {
        foreach (var session in sessions.Values)
        {
            try
            {
                if (await session.DeleteIfUnchangedSinceAsync(OldestAllowed)) sessions.TryRemove(session.Code, out _);
            }
            catch (QuizException) { /* deleted in the meantime */ }
        }
        // The other files belong to sessions.
        DeleteOldFiles("*.bak");
        DeleteOldFiles("*.tmp");
    }

    private DateTimeOffset OldestAllowed => time.GetUtcNow() - MaxAge;

    private void DeleteOldFiles(string pattern)
    {
        foreach (var file in Directory.GetFiles(directory, pattern))
            if (File.GetLastWriteTimeUtc(file) < OldestAllowed) File.Delete(file);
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
            var saved = File.ReadAllText(file);
            var state = JsonSerializer.Deserialize<QuizState>(saved) ?? throw new JsonException("empty file");
            if (ContentChanges.Adopt(state, catalog))
            {
                SaveAdopted(state, saved, file);
                return state;
            }
            logger.LogWarning("{File} does not fit the current content", file);
        }
        catch (JsonException e)
        {
            logger.LogError(e, "{File} is unreadable", file);
        }
        File.Move(file, file + ".bak", overwrite: true);
        // Leaves the full time to have a look at it.
        File.SetLastWriteTimeUtc(file + ".bak", time.GetUtcNow().UtcDateTime);
        return null;
    }

    /// <summary>The next deployment may only build upon the content that the state fits now.</summary>
    private static void SaveAdopted(QuizState state, string saved, string file)
    {
        var adopted = JsonSerializer.Serialize(state);
        if (adopted == saved) return;
        // Nobody has used the quiz, so it must not live longer.
        var changedAt = File.GetLastWriteTimeUtc(file);
        SafeFile.WriteAsync(file, adopted).GetAwaiter().GetResult();
        File.SetLastWriteTimeUtc(file, changedAt);
    }

    public void Dispose()
    {
        foreach (var session in sessions.Values) session.Dispose();
    }
}
