using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

/// <summary>Owns the one running quiz: serializes changes, saves them to disk and pushes new views.</summary>
public sealed class QuizService : IDisposable
{
    private readonly IReadOnlyDictionary<string, Category> catalog;
    private readonly IHubContext<QuizHub> hub;
    private readonly ILogger<QuizService> logger;
    private readonly TimeProvider time;
    private readonly string file;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, string> teamByConnection = [];
    private readonly ITimer expiryTimer;
    private Quiz quiz;

    public QuizService(
        IReadOnlyDictionary<string, Category> catalog, IHubContext<QuizHub> hub, ILogger<QuizService> logger,
        TimeProvider time, IConfiguration configuration)
    {
        (this.catalog, this.hub, this.logger, this.time) = (catalog, hub, logger, time);
        var directory = configuration["DataPath"] ?? "data";
        Directory.CreateDirectory(directory);
        file = Path.Combine(directory, "quiz.json");
        quiz = new Quiz(LoadState(), catalog, time);
        expiryTimer = time.CreateTimer(_ => _ = ExpireAsync(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        ScheduleExpiry();
    }

    public Task ChangeAsync(Action<Quiz> change) => ChangeAsync(q => { change(q); return true; });

    public async Task<T> ChangeAsync<T>(Func<Quiz, T> change)
    {
        await gate.WaitAsync();
        try
        {
            var result = change(quiz);
            await CommitAsync();
            return result;
        }
        finally { gate.Release(); }
    }

    public async Task StartNewAsync()
    {
        await gate.WaitAsync();
        try
        {
            quiz = new Quiz(new QuizState { Version = quiz.State.Version }, catalog, time);
            await CommitAsync();
        }
        finally { gate.Release(); }
    }

    /// <summary>Registers a connection for updates and returns its current view.</summary>
    public async Task<QuizView> WatchAsync(string connectionId, Role role, string? teamId)
    {
        await gate.WaitAsync();
        try
        {
            if (role == Role.Team)
            {
                quiz.FindTeam(teamId ?? "");
                teamByConnection[connectionId] = teamId!;
            }
            await hub.Groups.AddToGroupAsync(connectionId, GroupName(role, teamId));
            if (role == Role.Team) await BroadcastAsync();
            return Build(role, teamId);
        }
        finally { gate.Release(); }
    }

    public async Task DisconnectAsync(string connectionId)
    {
        await gate.WaitAsync();
        try
        {
            if (teamByConnection.Remove(connectionId)) await BroadcastAsync();
        }
        finally { gate.Release(); }
    }

    private async Task ExpireAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (quiz.ExpireTimer()) await CommitAsync();
            else ScheduleExpiry();
        }
        catch (Exception e) { logger.LogError(e, "Expiring the timer failed"); }
        finally { gate.Release(); }
    }

    private async Task CommitAsync()
    {
        ScheduleExpiry();
        quiz.State.Version++;
        // Write to a temporary file first, so a crash cannot leave a half-written state behind.
        await File.WriteAllTextAsync(file + ".tmp", JsonSerializer.Serialize(quiz.State));
        File.Move(file + ".tmp", file, overwrite: true);
        await SendAsync();
    }

    private Task BroadcastAsync()
    {
        quiz.State.Version++;
        return SendAsync();
    }

    private Task SendAsync()
    {
        var tasks = quiz.State.Teams.Select(t => Send(Role.Team, t.Id)).Append(Send(Role.Screen)).Append(Send(Role.Master)).ToList();

        // Teams vanish when they are removed or a new quiz starts; their phones have to go back to the join page.
        foreach (var (connectionId, _) in teamByConnection.Where(c => quiz.State.Teams.All(t => t.Id != c.Value)).ToList())
        {
            teamByConnection.Remove(connectionId);
            tasks.Add(hub.Clients.Client(connectionId).SendAsync("teamGone"));
        }
        return Task.WhenAll(tasks);

        Task Send(Role role, string? teamId = null) =>
            hub.Clients.Group(GroupName(role, teamId)).SendAsync("view", Build(role, teamId));
    }

    private QuizView Build(Role role, string? teamId) =>
        ViewBuilder.Build(quiz, catalog, teamByConnection.Values.ToHashSet(), time.GetUtcNow(), role, teamId);

    private void ScheduleExpiry()
    {
        var due = quiz.State.TimerEndsAt - time.GetUtcNow();
        // A few milliseconds late, so that the timer has certainly run out.
        expiryTimer.Change(
            due is null ? Timeout.InfiniteTimeSpan : (due.Value > TimeSpan.Zero ? due.Value : TimeSpan.Zero) + TimeSpan.FromMilliseconds(20),
            Timeout.InfiniteTimeSpan);
    }

    private QuizState LoadState()
    {
        if (!File.Exists(file)) return new QuizState();
        try
        {
            var state = JsonSerializer.Deserialize<QuizState>(File.ReadAllText(file))!;
            if (FitsCatalog(state)) return state;
            logger.LogWarning("The saved quiz does not fit the current content");
        }
        catch (JsonException e)
        {
            logger.LogError(e, "The saved quiz is unreadable");
        }
        File.Move(file, file + ".bak", overwrite: true);
        return new QuizState();
    }

    /// <summary>Content may have changed with a deployment since the state was saved.</summary>
    private bool FitsCatalog(QuizState state) =>
        state.CategoryIds.All(catalog.ContainsKey)
        && (state.CategoryIds.Count == 0 || state.QuestionIndex < catalog[state.CategoryIds[state.CategoryIndex]].Questions.Length)
        && state.Answers.All(entry =>
        {
            var parts = entry.Key.Split('/');
            return catalog.TryGetValue(parts[0], out var category)
                && int.Parse(parts[1]) is var index && index < category.Questions.Length
                && category.Questions[index].Fields.Length == entry.Value.Values.Length;
        });

    private static string GroupName(Role role, string? teamId) => role == Role.Team ? $"team:{teamId}" : role.ToString();

    public void Dispose()
    {
        expiryTimer.Dispose();
        gate.Dispose();
    }
}
