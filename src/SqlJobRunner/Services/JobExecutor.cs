using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SqlJobRunner.Data;
using SqlJobRunner.Domain;

namespace SqlJobRunner.Services;

public class JobExecutor(AppDbContext dbContext, IConfiguration configuration, ILogger<JobExecutor> logger)
{
    private readonly string _targetConnectionString = configuration.GetConnectionString("TargetSqlServer")
        ?? throw new InvalidOperationException("ConnectionStrings:TargetSqlServer is required.");

    public async Task ExecuteJobAsync(JobDefinition job, CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;

        try
        {
            var orderedSteps = job.Steps.OrderBy(x => x.Sequence).ToList();
            if (orderedSteps.Count == 0)
            {
                throw new InvalidOperationException($"Job '{job.Name}' has no steps.");
            }

            await using var connection = new SqlConnection(_targetConnectionString);
            await connection.OpenAsync(cancellationToken);

            foreach (var step in orderedSteps)
            {
                logger.LogInformation("Executing job {JobName} step {StepName} (#{Sequence})", job.Name, step.Name, step.Sequence);
                await using var command = new SqlCommand(step.SqlScript, connection)
                {
                    CommandTimeout = 300
                };

                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            dbContext.JobExecutionLogs.Add(new JobExecutionLog
            {
                JobDefinitionId = job.Id,
                StartedAtUtc = started,
                FinishedAtUtc = DateTimeOffset.UtcNow,
                Success = true,
                Message = "Execution finished successfully."
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error executing job {JobName}", job.Name);
            dbContext.JobExecutionLogs.Add(new JobExecutionLog
            {
                JobDefinitionId = job.Id,
                StartedAtUtc = started,
                FinishedAtUtc = DateTimeOffset.UtcNow,
                Success = false,
                Message = ex.Message[..Math.Min(ex.Message.Length, 3900)]
            });
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    public async Task<JobDefinition?> LoadJobGraphAsync(Guid jobId, CancellationToken cancellationToken)
        => await dbContext.Jobs
            .Include(x => x.Steps)
            .Include(x => x.Schedules)
            .FirstOrDefaultAsync(x => x.Id == jobId, cancellationToken);
}
