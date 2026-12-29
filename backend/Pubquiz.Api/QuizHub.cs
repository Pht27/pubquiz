using Microsoft.AspNetCore.SignalR;

namespace Pubquiz.Api;

/// <summary>
/// The API for all three views. A connection belongs to the quiz it watches; all other methods refer to that quiz.
/// There is deliberately no authorization: everyone at the table is trusted.
/// </summary>
public class QuizHub(QuizRegistry registry, TemplateStore templates) : Hub
{
    private const string CodeKey = "code";

    public async Task<QuizView> Watch(string code, Role role, string? teamId)
    {
        var session = registry.Get(code);
        Context.Items[CodeKey] = session.Code;
        return await session.WatchAsync(Context.ConnectionId, role, teamId);
    }

    // Team
    public Task<string> Join(string name) => Change(q => q.Join(name).Id);
    public Task Submit(string teamId, string categoryId, int questionIndex, string[] values) =>
        Change(q => q.Submit(teamId, categoryId, questionIndex, values));
    public Task SetJoker(string teamId, string categoryId, bool enabled) => Change(q => q.SetJoker(teamId, categoryId, enabled));
    public Task PickCategory(string step, string categoryId) => Change(q => q.PickCategory(step, categoryId));

    // Quizmaster
    public Task DeleteQuiz() => registry.DeleteAsync(Code);
    public Task SetCategories(string[] ids) => Change(q => q.SetCategories(ids));
    public Task SetTeamsPick(bool enabled) => Change(q => q.SetTeamsPick(enabled));
    public Task SetFirstCategory(string? categoryId) => Change(q => q.SetFirstCategory(categoryId));
    public Task SetRounds(int? rounds) => Change(q => q.SetRounds(rounds));
    public Task SelectQuestions(string categoryId, string[]? keys) => Change(q => q.SelectQuestions(categoryId, keys));
    public Task ToggleQuestion(string categoryId, string key, bool selected) => Change(q => q.ToggleQuestion(categoryId, key, selected));
    // These return the names of all templates.
    public async Task<string[]> SaveTemplate(string name)
    {
        await templates.SaveAsync(await registry.Get(Code).ReadAsync(q => q.ToTemplate(name)));
        return templates.Names;
    }
    public async Task<string[]> LoadTemplate(string name)
    {
        var template = templates.Get(name);
        await Change(q => q.Apply(template));
        return templates.Names;
    }
    public async Task<string[]> DeleteTemplate(string name)
    {
        await templates.DeleteAsync(name);
        return templates.Names;
    }
    public Task Finish() => Change(q => q.Finish());
    public Task Next(string step) => Change(q => q.Next(step));
    public Task Previous(string step) => Change(q => q.Previous(step));
    public Task JumpToCategory(int index) => Change(q => q.JumpToCategory(index));
    public Task StartTimer() => Change(q => q.StartTimer());
    public Task ExtendTimer(int seconds) => Change(q => q.ExtendTimer(seconds));
    public Task LockInput() => Change(q => q.LockInput());
    public Task ShowNextHint() => Change(q => q.ShowNextHint());
    public Task ControlMedia(MediaAction action, MediaTarget target) => Change(q => q.ControlMedia(action, target));
    public Task ShowStandings(bool shown) => Change(q => q.ShowStandings(shown));
    public Task PlaySound(Sound sound) => Change(q => q.PlaySound(sound));
    public Task StopSound() => Change(q => q.StopSound());
    public Task Grade(string teamId, string categoryId, int questionIndex, int slot, double points) =>
        Change(q => q.Grade(teamId, categoryId, questionIndex, slot, points));
    public Task Adjust(string teamId, double delta) => Change(q => q.Adjust(teamId, delta));
    public Task RenameTeam(string teamId, string name) => Change(q => q.Rename(teamId, name));
    public Task RemoveTeam(string teamId) => Change(q => q.RemoveTeam(teamId));

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.ContainsKey(CodeKey))
        {
            try { await registry.Get(Code).DisconnectAsync(Context.ConnectionId); }
            catch (QuizException) { /* the quiz was deleted */ }
        }
        await base.OnDisconnectedAsync(exception);
    }

    private string Code => Context.Items[CodeKey] as string ?? throw new QuizException("Noch nicht verbunden. Bitte versuch es gleich noch einmal.");

    private Task<T> Change<T>(Func<Quiz, T> change) => registry.Get(Code).ChangeAsync(change);

    private Task Change(Action<Quiz> change) => Change(q => { change(q); return true; });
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
