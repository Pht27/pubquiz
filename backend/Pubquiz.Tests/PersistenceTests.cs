using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Pubquiz.Api;

namespace Pubquiz.Tests;

/// <summary>Records what is sent. Sending to <see cref="Stalled"/> never finishes, like to a phone without reception.</summary>
public class FakeHub : IHubContext<QuizHub>, IHubClients, IGroupManager
{
    public readonly List<(string Target, string Method, object? Argument)> Sent = [];
    public string? Stalled;

    public IHubClients Clients => this;
    public IGroupManager Groups => this;
    public IClientProxy All => throw new NotSupportedException();
    public IClientProxy AllExcept(IReadOnlyList<string> excluded) => throw new NotSupportedException();
    public IClientProxy Client(string connectionId) => new Proxy(this, connectionId);

    IClientProxy IHubClients<IClientProxy>.Clients(IReadOnlyList<string> ids) => new Proxy(this, string.Join(',', ids));
    public IClientProxy Group(string groupName) => new Proxy(this, groupName);
    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excluded) => throw new NotSupportedException();
    IClientProxy IHubClients<IClientProxy>.Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
    public IClientProxy User(string userId) => throw new NotSupportedException();
    public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken token = default) => Task.CompletedTask;
    public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken token = default) => Task.CompletedTask;

    private class Proxy(FakeHub hub, string target) : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken token = default)
        {
            lock (hub.Sent) hub.Sent.Add((target, method, args.FirstOrDefault()));
            return target == hub.Stalled ? new TaskCompletionSource().Task : Task.CompletedTask;
        }
    }
}

/// <summary>A server with its own empty data folder.</summary>
public abstract class ServerTests : IDisposable
{
    protected static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    protected readonly FakeHub Hub = new();
    protected readonly string Folder = Directory.CreateTempSubdirectory("pubquiz-test-").FullName;
    protected IConfiguration Configuration => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["DataPath"] = Folder }).Build();

    protected static Question Text(string text, string solution) => new([new Field("Antwort", solution)], Text: text);

    protected static Dictionary<string, Category> Content(params Question[] questions) =>
        new() { ["a"] = new Category("A", questions) { Id = "a" } };

    protected QuizRegistry Start(Dictionary<string, Category> catalog) =>
        new(catalog, Hub, NullLogger<QuizRegistry>.Instance, TimeProvider.System, Configuration);

    protected string FileOf(string code) => Path.Combine(Folder, "quizzes", code + ".json");

    public void Dispose() => Directory.Delete(Folder, recursive: true);
}

public class QuizRegistryTests : ServerTests
{
    private readonly Question[] questions = [Text("Eins?", "Madrid"), Text("Zwei?", "Kairo"), Text("Drei?", "Bern")];

    /// <summary>Plays the category with only the first question answered correctly. Returns the code of the quiz.</summary>
    private async Task<string> PlayAsync(Dictionary<string, Category> catalog, string[]? selection = null)
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        await session.ChangeAsync(quiz =>
        {
            var team = quiz.Join("Team");
            quiz.SetCategories(["a"]);
            quiz.SelectQuestions("a", selection);
            while (quiz.State.Phase != Phase.Final)
            {
                if (quiz.State.Phase == Phase.Question)
                    quiz.Submit(team.Id, "a", quiz.State.QuestionIndex, [quiz.State.QuestionIndex == 0 ? quiz.Question!.Fields![0].Solution : "falsch"]);
                quiz.Next(quiz.Step);
            }
            return true;
        });
        return session.Code;
    }

    private async Task<double> TotalAfterRestartAsync(string code, Dictionary<string, Category> catalog)
    {
        using var registry = Start(catalog);
        return await registry.Get(code).ReadAsync(quiz => quiz.Scores.Total(quiz.State.Teams[0]));
    }

    [Fact]
    public async Task Quizzes_survive_a_restart()
    {
        var code = await PlayAsync(Content(questions));
        Assert.Equal(3.5, await TotalAfterRestartAsync(code, Content(questions)));
        Assert.Equal(3.5, await TotalAfterRestartAsync(code.ToLowerInvariant(), Content(questions)));
    }

    [Fact]
    public async Task Reordered_questions_keep_their_answers()
    {
        var code = await PlayAsync(Content(questions));
        Assert.Equal(3.5, await TotalAfterRestartAsync(code, Content([.. questions.Reverse()])));
    }

    [Fact]
    public async Task New_questions_do_not_change_the_points()
    {
        var code = await PlayAsync(Content(questions));
        Assert.Equal(3.5, await TotalAfterRestartAsync(code, Content([Text("Neu?", "Rom"), .. questions, Text("Auch neu?", "Oslo")])));
    }

    [Fact]
    public async Task Reworded_questions_keep_their_answers()
    {
        var code = await PlayAsync(Content(questions));
        var changedAt = DateTime.UtcNow.AddDays(-3);
        File.SetLastWriteTimeUtc(FileOf(code), changedAt);
        Question[] reworded = [Text("Wie heißt eins?", "Madrid"), .. questions[1..]];
        Assert.Equal(3.5, await TotalAfterRestartAsync(code, Content(reworded)));
        Assert.Equal(changedAt, File.GetLastWriteTimeUtc(FileOf(code)), TimeSpan.FromSeconds(2)); // must not live longer
        // Remembered, so that the next change is no problem either.
        Assert.Equal(3.5, await TotalAfterRestartAsync(code, Content([.. reworded.Reverse()])));
    }

    [Fact]
    public async Task Corrected_solutions_count_for_earlier_answers()
    {
        var code = await PlayAsync(Content(questions));
        Assert.Equal(6.5, await TotalAfterRestartAsync(code, Content([questions[0], Text("Zwei?", "falsch"), questions[2]])));
    }

    [Fact]
    public async Task Selected_questions_keep_their_answers()
    {
        var code = await PlayAsync(Content(questions), [questions[1].Key, questions[2].Key]);
        Assert.Equal(5, await TotalAfterRestartAsync(code, Content([.. questions.Reverse()])));
        Assert.Equal(5, await TotalAfterRestartAsync(code, Content([questions[0], Text("Zwo?", "Kairo"), questions[2]])));
    }

    [Fact]
    public async Task Without_an_answered_question_the_quiz_is_set_aside()
    {
        var code = await PlayAsync(Content(questions));
        using var registry = Start(Content(questions[1..]));
        Assert.Throws<QuizException>(() => registry.Get(code));
        Assert.True(File.Exists(FileOf(code) + ".bak"));
    }

    [Fact]
    public async Task Changed_items_make_stored_positions_worthless()
    {
        Question Order(string last) => new(Ordering: [new Item("Eins"), new Item("Zwei"), new Item(last)]);
        var catalog = Content(Order("Drei"));
        string code;
        using (var registry = Start(catalog))
        {
            var session = await registry.CreateAsync();
            code = session.Code;
            await session.ChangeAsync(quiz =>
            {
                quiz.SetCategories(["a"]);
                quiz.Next(quiz.Step);
                quiz.Next(quiz.Step);
                quiz.Submit(quiz.Join("Team").Id, "a", 0, ["0,1,2"]);
                return true;
            });
        }
        using var restarted = Start(Content(Order("Vier")));
        Assert.Throws<QuizException>(() => restarted.Get(code));
    }

    [Theory]
    [InlineData("{ kaputt")]
    [InlineData("null")]
    [InlineData("""{"Code":"KPTT","Answers":{"a":{"Values":[""],"Points":[null]}}}""")]
    public async Task Unreadable_files_do_not_stop_the_server(string content)
    {
        var code = await PlayAsync(Content(questions));
        await File.WriteAllTextAsync(FileOf("KPTT"), content);
        using var registry = Start(Content(questions));
        Assert.Equal(code, Assert.Single(await registry.ListAsync()).Code);
        Assert.True(File.Exists(FileOf("KPTT") + ".bak"));
    }

    [Fact]
    public async Task Old_quizzes_are_deleted_at_the_start()
    {
        var code = await PlayAsync(Content(questions));
        File.SetLastWriteTimeUtc(FileOf(code), DateTime.UtcNow.AddDays(-31));
        using var registry = Start(Content(questions));
        Assert.Empty(await registry.ListAsync());
        Assert.False(File.Exists(FileOf(code)));
    }
}

public class HousekeepingTests : ServerTests
{
    private static readonly DateTime LongAgo = DateTime.UtcNow.AddDays(-31);
    private readonly Dictionary<string, Category> catalog = Content(Text("Eins?", "Madrid"));

    [Fact]
    public async Task Deletes_old_quizzes_while_the_server_runs()
    {
        using var registry = Start(catalog);
        var (old, current) = (await registry.CreateAsync(), await registry.CreateAsync());
        await old.WatchAsync("screen", Role.Screen, null);
        File.SetLastWriteTimeUtc(FileOf(old.Code), LongAgo);

        await registry.DeleteOldAsync();

        Assert.Equal(current.Code, Assert.Single(await registry.ListAsync()).Code);
        Assert.False(File.Exists(FileOf(old.Code)));
        Assert.True(File.Exists(FileOf(current.Code)));
        Assert.Equal("screen", Assert.Single(Hub.Sent, s => s.Method == "quizGone").Target);
    }

    [Theory]
    [InlineData(".bak", true)]
    [InlineData(".bak", false)]
    [InlineData(".tmp", true)]
    [InlineData(".tmp", false)]
    public async Task Deletes_old_leftovers(string extension, bool atStart)
    {
        var (old, recent) = (FileOf("OLDX") + extension, FileOf("NEWX") + extension);
        Directory.CreateDirectory(Path.GetDirectoryName(old)!);
        using var running = atStart ? null : Start(catalog);
        foreach (var file in new[] { old, recent }) await File.WriteAllTextAsync(file, "");
        File.SetLastWriteTimeUtc(old, LongAgo);

        if (running is not null) await running.DeleteOldAsync();
        else Start(catalog).Dispose();

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
    }

    [Fact]
    public async Task Files_set_aside_get_the_full_time()
    {
        Directory.CreateDirectory(Path.Combine(Folder, "quizzes"));
        await File.WriteAllTextAsync(FileOf("KPTT"), "{ kaputt");
        File.SetLastWriteTimeUtc(FileOf("KPTT"), DateTime.UtcNow.AddDays(-29));
        Start(catalog).Dispose();
        Assert.Equal(DateTime.UtcNow, File.GetLastWriteTimeUtc(FileOf("KPTT") + ".bak"), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Runs_once_a_day()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        File.SetLastWriteTimeUtc(FileOf(session.Code), LongAgo);
        var clock = new ManualTimer();
        using var housekeeping = new Housekeeping(registry, clock, NullLogger<Housekeeping>.Instance);
        await housekeeping.StartAsync(default);
        Assert.Equal(TimeSpan.FromDays(1), await clock.Started.WaitAsync(Patience));

        clock.Tick();
        for (var i = 0; i < 100 && File.Exists(FileOf(session.Code)); i++) await Task.Delay(50);
        Assert.False(File.Exists(FileOf(session.Code)));
        await housekeeping.StopAsync(default);
    }

    private class ManualTimer : TimeProvider, ITimer
    {
        private readonly TaskCompletionSource<TimeSpan> started = new();
        private Action tick = () => { };
        /// <summary>Has the period as soon as the timer is created, which happens in the background.</summary>
        public Task<TimeSpan> Started => started.Task;
        public void Tick() => tick();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            tick = () => callback(state);
            started.SetResult(period);
            return this;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

public class QuizSessionTests : ServerTests
{
    private readonly Dictionary<string, Category> catalog = Content(Text("Eins?", "Madrid"));

    [Fact]
    public async Task A_phone_without_reception_does_not_hold_up_the_others()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        var teamId = await session.ChangeAsync(quiz => quiz.Join("Funkloch").Id);
        Hub.Stalled = $"{session.Code}:{teamId}";

        await session.WatchAsync("phone", Role.Team, teamId).WaitAsync(Patience);
        await session.ChangeAsync(quiz => quiz.Join("Andere")).WaitAsync(Patience);
        Assert.Equal(2, ((QuizView)Hub.Sent.Last(s => s.Target == $"{session.Code}:Screen").Argument!).Teams.Length);
        Hub.Stalled = "phone,laptop";
        await session.WatchAsync("laptop", Role.Master, null).WaitAsync(Patience);
        await registry.DeleteAsync(session.Code).WaitAsync(Patience);
    }

    [Fact]
    public async Task Views_have_rising_versions_and_no_solutions()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        await session.ChangeAsync(quiz => { quiz.SetCategories(["a"]); quiz.Next(quiz.Step); quiz.Next(quiz.Step); return true; });
        await session.ChangeAsync(quiz => quiz.Join("Team"));

        var views = Hub.Sent.Where(s => s.Target == $"{session.Code}:Screen").Select(s => (QuizView)s.Argument!).ToList();
        Assert.Equal(views.Select(v => v.Version).Distinct().Order(), views.Select(v => v.Version));
        Assert.Null(views[^1].Question!.Fields[0].Solution);
    }

    [Fact]
    public async Task Rejected_changes_are_neither_saved_nor_sent()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        var (saved, sent) = (await File.ReadAllTextAsync(FileOf(session.Code)), Hub.Sent.Count);
        await Assert.ThrowsAsync<QuizException>(() => session.ChangeAsync(quiz => quiz.Join("")));
        Assert.Equal(saved, await File.ReadAllTextAsync(FileOf(session.Code)));
        Assert.Equal(sent, Hub.Sent.Count);
        await session.ChangeAsync(quiz => quiz.Join("Team")).WaitAsync(Patience); // and the quiz goes on
    }

    [Fact]
    public async Task Knows_which_teams_are_connected()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        var teamId = await session.ChangeAsync(quiz => quiz.Join("Team").Id);
        async Task<bool> IsConnected() => (await session.WatchAsync("screen", Role.Screen, null)).Teams[0].Connected;

        Assert.False(await IsConnected());
        await session.WatchAsync("phone", Role.Team, teamId);
        Assert.True(await IsConnected());
        await session.DisconnectAsync("phone");
        Assert.False(await IsConnected());
        await Assert.ThrowsAsync<QuizException>(() => session.WatchAsync("phone", Role.Team, "unknown"));
    }

    [Fact]
    public async Task Tells_the_phones_of_a_removed_team_once()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        var teamId = await session.ChangeAsync(quiz => quiz.Join("Team").Id);
        await session.WatchAsync("phone", Role.Team, teamId);
        await session.ChangeAsync(quiz => { quiz.RemoveTeam(teamId); return true; });
        await session.ChangeAsync(quiz => quiz.Join("Neu"));
        Assert.Equal("phone", Assert.Single(Hub.Sent, s => s.Method == "teamGone").Target);
    }

    [Fact]
    public async Task Deleting_tells_everyone_and_removes_the_file()
    {
        using var registry = Start(catalog);
        var session = await registry.CreateAsync();
        await session.WatchAsync("screen", Role.Screen, null);
        await registry.DeleteAsync(session.Code);
        Assert.Equal("screen", Assert.Single(Hub.Sent, s => s.Method == "quizGone").Target);
        Assert.False(File.Exists(FileOf(session.Code)));
        Assert.Throws<QuizException>(() => registry.Get(session.Code));
        await Assert.ThrowsAsync<QuizException>(() => session.ChangeAsync(quiz => quiz.Join("Team")));
        await session.DisconnectAsync("screen");
    }

    [Fact]
    public async Task A_timer_that_ran_out_during_a_restart_closes_the_input()
    {
        Directory.CreateDirectory(Path.Combine(Folder, "quizzes"));
        await File.WriteAllTextAsync(FileOf("TMRX"), JsonSerializer.Serialize(new QuizState
        {
            Code = "TMRX", Phase = Phase.Question, CategoryIds = ["a"], TimerEndsAt = DateTimeOffset.UtcNow.AddMinutes(-1), TimerTotalSeconds = 60,
        }));
        using var registry = Start(catalog);
        for (var i = 0; i < 100 && await registry.Get("TMRX").ReadAsync(quiz => quiz.InputOpen); i++) await Task.Delay(50);
        Assert.False(await registry.Get("TMRX").ReadAsync(quiz => quiz.InputOpen));
    }
}

public class TemplateStoreTests : ServerTests
{
    private TemplateStore Open() => new(Configuration, NullLogger<TemplateStore>.Instance);
    private static Template Named(string name, params string[] categories) => new(name, categories, false, []);

    [Fact]
    public async Task Templates_survive_a_restart()
    {
        var store = Open();
        await store.SaveAsync(Named(" Winter ", "a"));
        await store.SaveAsync(Named("Herbst", "a"));
        await store.SaveAsync(Named("WINTER", "a", "b"));
        Assert.Equal(["Herbst", "WINTER"], Open().Names);
        Assert.Equal(["a", "b"], Open().Get("winter").CategoryIds);

        await store.DeleteAsync("herbst");
        Assert.Equal(["WINTER"], Open().Names);
        Assert.Throws<QuizException>(() => store.Get("Herbst"));
    }

    [Fact]
    public async Task Rejects_empty_names_and_setups()
    {
        await Assert.ThrowsAsync<QuizException>(() => Open().SaveAsync(Named(" ", "a")));
        await Assert.ThrowsAsync<QuizException>(() => Open().SaveAsync(Named(new string('x', 41), "a")));
        await Assert.ThrowsAsync<QuizException>(() => Open().SaveAsync(Named("Leer")));
    }

    [Fact]
    public async Task Keeps_an_unreadable_file_aside()
    {
        var file = Path.Combine(Folder, "templates.json");
        await File.WriteAllTextAsync(file, "{ kaputt");
        Assert.Empty(Open().Names);
        Assert.True(File.Exists(file + ".bak"));
    }
}
