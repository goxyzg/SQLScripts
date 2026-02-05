using Cronos;
using Microsoft.EntityFrameworkCore;
using SqlJobRunner.Data;

namespace SqlJobRunner.Services;

public class JobSchedulerService(IServiceScopeFactory scopeFactory, ILogger<JobSchedulerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessSchedulesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduler loop failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }

    private async Task ProcessSchedulesAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<JobExecutor>();

        var now = DateTimeOffset.UtcNow;
        var schedules = await dbContext.JobSchedules
            .Include(x => x.JobDefinition)
            .ThenInclude(x => x.Steps)
            .Where(x => x.IsEnabled && x.JobDefinition.IsEnabled)
            .ToListAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZoneId);
            var expression = CronExpression.Parse(schedule.CronExpression, CronFormat.Standard);
            schedule.NextRunAtUtc ??= expression.GetNextOccurrence(now.UtcDateTime, tz, false)?.ToUniversalTime();

            if (schedule.NextRunAtUtc is null || schedule.NextRunAtUtc > now)
            {
                continue;
            }

            logger.LogInformation("Running job {JobName} from schedule {ScheduleName}", schedule.JobDefinition.Name, schedule.Name);
            await executor.ExecuteJobAsync(schedule.JobDefinition, cancellationToken);

            schedule.LastRunAtUtc = now;
            schedule.NextRunAtUtc = expression.GetNextOccurrence(now.UtcDateTime, tz, false)?.ToUniversalTime();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
