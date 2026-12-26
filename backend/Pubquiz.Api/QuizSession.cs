using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

/// <summary>One running quiz: serializes changes, saves them to disk and pushes new views.</summary>
public sealed class QuizSession : IDisposable
{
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
        quiz = new Quiz(state, content, time);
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

    public async Task<T> ReadAsync<T>(Func<Quiz, T> read)
    {
        using var _ = await EnterAsync();
        return read(quiz);
    }

    public Task<QuizSummary> SummarizeAsync() =>
        ReadAsync(q => new QuizSummary(Code, q.State.CreatedAt, q.State.Phase, q.State.Teams.Select(t => t.Name).ToArray()));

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
        if (role == Role.Team) Broadcast();
        return CreateViews().Build(role, teamId);
    }

    public async Task DisconnectAsync(string connectionId)
    {
        await gate.WaitAsync();
        try
        {
            connections.Remove(connectionId);
            if (teamByConnection.Remove(connectionId) && !deleted) Broadcast();
        }
        finally { gate.Release(); }
    }

    public async Task DeleteAsync()
    {
        using var _ = await EnterAsync();
        Delete();
    }

    /// <summary>Returns whether the quiz was deleted.</summary>
    public async Task<bool> DeleteIfUnchangedSinceAsync(DateTimeOffset moment)
    {
        using var _ = await EnterAsync();
        if (File.GetLastWriteTimeUtc(file) >= moment) return false;
        Delete();
        return true;
    }

    private void Delete()
    {
        deleted = true;
        expiryTimer.Dispose();
        File.Delete(file);
        Send(hub.Clients.Clients(connections), "quizGone");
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
        await SafeFile.WriteAsync(file, JsonSerializer.Serialize(quiz.State));
        SendViews();
    }

    private void Broadcast()
    {
        quiz.State.Version++;
        SendViews();
    }

    private void SendViews()
    {
        var views = CreateViews();
        foreach (var team in quiz.State.Teams) SendView(Role.Team, team.Id);
        SendView(Role.Screen);
        SendView(Role.Master);

        // The phones of a removed team have to go back to the join page.
        foreach (var (connectionId, _) in teamByConnection.Where(c => quiz.State.Teams.All(t => t.Id != c.Value)).ToList())
        {
            teamByConnection.Remove(connectionId);
            Send(hub.Clients.Client(connectionId), "teamGone");
        }

        void SendView(Role role, string? teamId = null) =>
            Send(hub.Clients.Group(GroupName(role, teamId)), "view", views.Build(role, teamId));
    }

    /// <summary>
    /// Does not wait for the clients, because a single phone without reception would hold up the whole quiz.
    /// Should views overtake each other, clients drop the older ones by their version.
    /// </summary>
    private void Send(IClientProxy clients, string method, params object[] arguments)
    {
        _ = SendAsync();

        async Task SendAsync()
        {
            try { await clients.SendCoreAsync(method, arguments); }
            catch (Exception e) { logger.LogWarning(e, "Sending {Method} failed", method); }
        }
    }

    private ViewBuilder CreateViews() => new(quiz, teamByConnection.Values.ToHashSet(), time.GetUtcNow());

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
