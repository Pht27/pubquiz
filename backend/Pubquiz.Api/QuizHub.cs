using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

/// <summary>
/// The API for all three views. There is deliberately no authorization: everyone at the table is trusted.
/// </summary>
public class QuizHub(QuizService service) : Hub
{
    public Task<QuizView> Watch(Role role, string? teamId) => service.WatchAsync(Context.ConnectionId, role, teamId);

    // Team
    public Task<string> Join(string name) => service.ChangeAsync(q => q.Join(name).Id);
    public Task Submit(string teamId, string categoryId, int questionIndex, string[] values) =>
        service.ChangeAsync(q => q.Submit(teamId, categoryId, questionIndex, values));

    // Quizmaster
    public Task NewQuiz() => service.StartNewAsync();
    public Task SetCategories(string[] ids) => service.ChangeAsync(q => q.SetCategories(ids));
    public Task Next(string step) => service.ChangeAsync(q => q.Next(step));
    public Task Previous(string step) => service.ChangeAsync(q => q.Previous(step));
    public Task JumpToCategory(int index) => service.ChangeAsync(q => q.JumpToCategory(index));
    public Task StartTimer() => service.ChangeAsync(q => q.StartTimer());
    public Task ExtendTimer(int seconds) => service.ChangeAsync(q => q.ExtendTimer(seconds));
    public Task LockInput() => service.ChangeAsync(q => q.LockInput());
    public Task ControlMedia(MediaAction action) => service.ChangeAsync(q => q.ControlMedia(action));
    public Task Grade(string teamId, string categoryId, int questionIndex, int fieldIndex, double points) =>
        service.ChangeAsync(q => q.Grade(teamId, categoryId, questionIndex, fieldIndex, points));
    public Task Adjust(string teamId, double delta) => service.ChangeAsync(q => q.Adjust(teamId, delta));
    public Task RenameTeam(string teamId, string name) => service.ChangeAsync(q => q.Rename(teamId, name));
    public Task RemoveTeam(string teamId) => service.ChangeAsync(q => q.RemoveTeam(teamId));

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await service.DisconnectAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}

/// <summary>Passes the messages of rule violations on to the client; other errors stay hidden.</summary>
public class QuizExceptionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext context, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try { return await next(context); }
        catch (QuizException e) { throw new HubException(e.Message); }
    }
}
