namespace Pubquiz.Api;

/// <summary>Deletes old quizzes once a day, so that neither the disk nor the memory fills up.</summary>
public class Housekeeping(QuizRegistry registry, TimeProvider time, ILogger<Housekeeping> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The registry itself cleans up at the start.
        using var timer = new PeriodicTimer(Interval, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // An error here would stop the whole server.
            try { await registry.DeleteOldAsync(); }
            catch (Exception e) { logger.LogError(e, "Deleting old quizzes failed"); }
        }
    }
}
