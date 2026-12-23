using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

/// <summary>One running quiz: serializes changes, saves them to disk and pushes new views.</summary>
public sealed class QuizSession : IDisposable
{
    private readonly IReadOnlyDictionary<string, Category> catalog;
    private readonly IHubContext<QuizHub> hub;
    private readonly ILogger logger;
    private readonly TimeProvider time;
    private readonly string file;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly HashSet<string> connections = [];
    private readonly Dictionary<string, string> teamByConnection = [];
    private readonly ITimer expiryTimer;
    private readonly Quiz quiz;
    private bool deleted;

    public QuizSession(
        QuizState state, string file, IReadOnlyDictionary<string, Category> content,
        IHubContext<QuizHub> hub, ILogger logger, TimeProvider time)
    {
        (this.file, this.hub, this.logger, this.time) = (file, hub, logger, time);
        catalog = content.ToDictionary(c => c.Key, c => c.Value.For(state.Code));
        quiz = new Quiz(state, catalog, time);
        expiryTimer = time.CreateTimer(_ => _ = ExpireAsync(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        ScheduleExpiry();
    }

    public string Code => quiz.State.Code;

    public async Task<T> ChangeAsync<T>(Func<Quiz, T> change)
    {
        using var _ = await EnterAsync();
        var result = change(quiz);
        await CommitAsync();
        return result;
    }

    public async Task<QuizSummary> SummarizeAsync()
    {
        using var _ = await EnterAsync();
        return new QuizSummary(Code, quiz.State.CreatedAt, quiz.State.Phase, quiz.State.Teams.Select(t => t.Name).ToArray());
    }

    public async Task SaveAsync()
    {
        using var _ = await EnterAsync();
        await CommitAsync();
    }

    /// <summary>Registers a connection for updates and returns its current view.</summary>
    public async Task<QuizView> WatchAsync(string connectionId, Role role, string? teamId)
    {
        using var _ = await EnterAsync();
        if (role == Role.Team)
        {
            quiz.FindTeam(teamId ?? "");
            teamByConnection[connectionId] = teamId!;
        }
        connections.Add(connectionId);
        await hub.Groups.AddToGroupAsync(connectionId, GroupName(role, teamId));
        if (role == Role.Team) await BroadcastAsync();
        return Build(role, teamId);
    }

    public async Task DisconnectAsync(string connectionId)
    {
        await gate.WaitAsync();
        try
        {
            connections.Remove(connectionId);
            if (teamByConnection.Remove(connectionId) && !deleted) await BroadcastAsync();
        }
        finally { gate.Release(); }
    }

    public async Task DeleteAsync()
    {
        using var _ = await EnterAsync();
        deleted = true;
        expiryTimer.Dispose();
        File.Delete(file);
        await hub.Clients.Clients(connections).SendAsync("quizGone");
    }

    private async Task<IDisposable> EnterAsync()
    {
        await gate.WaitAsync();
        if (!deleted) return new Releaser(gate);
        gate.Release();
        throw new QuizException(QuizRegistry.NotFound);
    }

    private sealed class Releaser(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose() => gate.Release();
    }

    private async Task ExpireAsync()
    {
        try
        {
            using var _ = await EnterAsync();
            if (quiz.ExpireTimer()) await CommitAsync();
            else ScheduleExpiry();
        }
        catch (QuizException) { /* deleted in the meantime */ }
        catch (Exception e) { logger.LogError(e, "Expiring the timer failed"); }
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

        // The phones of a removed team have to go back to the join page.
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

    private string GroupName(Role role, string? teamId) => $"{Code}:{(role == Role.Team ? teamId : role)}";

    public void Dispose() => expiryTimer.Dispose();
}
