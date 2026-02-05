using Cronos;
using Microsoft.EntityFrameworkCore;
using SqlJobRunner.Data;
using SqlJobRunner.Domain;
using SqlJobRunner.Dtos;
using SqlJobRunner.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AppDatabase")));

builder.Services.AddScoped<JobExecutor>();
builder.Services.AddHostedService<JobSchedulerService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/jobs", async (AppDbContext dbContext, CancellationToken ct) =>
{
    var jobs = await dbContext.Jobs
        .Include(x => x.Steps.OrderBy(s => s.Sequence))
        .Include(x => x.Schedules)
        .ToListAsync(ct);

    return Results.Ok(jobs.Select(MapToResponse));
});

app.MapPost("/api/jobs", async (CreateJobRequest request, AppDbContext dbContext, CancellationToken ct) =>
{
    var job = new JobDefinition
    {
        Name = request.Name.Trim(),
        Description = request.Description?.Trim() ?? string.Empty
    };

    dbContext.Jobs.Add(job);
    await dbContext.SaveChangesAsync(ct);
    return Results.Created($"/api/jobs/{job.Id}", MapToResponse(job));
});

app.MapPost("/api/jobs/{jobId:guid}/steps", async (Guid jobId, AddJobStepRequest request, AppDbContext dbContext, CancellationToken ct) =>
{
    var job = await dbContext.Jobs
        .Include(x => x.Steps)
        .FirstOrDefaultAsync(x => x.Id == jobId, ct);

    if (job is null)
    {
        return Results.NotFound();
    }

    if (job.Steps.Any(x => x.Sequence == request.Sequence))
    {
        return Results.BadRequest("Sequence already exists for this job.");
    }

    var step = new JobStep
    {
        JobDefinitionId = jobId,
        Name = request.Name.Trim(),
        Sequence = request.Sequence,
        SqlScript = request.SqlScript
    };

    dbContext.JobSteps.Add(step);
    await dbContext.SaveChangesAsync(ct);
    return Results.Created($"/api/jobs/{jobId}/steps/{step.Id}", new JobStepResponse(step.Id, step.Name, step.Sequence, step.SqlScript));
});

app.MapPost("/api/jobs/{jobId:guid}/schedules", async (Guid jobId, AddJobScheduleRequest request, AppDbContext dbContext, CancellationToken ct) =>
{
    var job = await dbContext.Jobs.FirstOrDefaultAsync(x => x.Id == jobId, ct);
    if (job is null)
    {
        return Results.NotFound();
    }

    try
    {
        _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId);
        _ = CronExpression.Parse(request.CronExpression, CronFormat.Standard);
    }
    catch (Exception ex)
    {
        return Results.BadRequest($"Invalid schedule setup: {ex.Message}");
    }

    var schedule = new JobSchedule
    {
        JobDefinitionId = jobId,
        Name = request.Name.Trim(),
        CronExpression = request.CronExpression.Trim(),
        TimeZoneId = request.TimeZoneId.Trim(),
        IsEnabled = true
    };

    dbContext.JobSchedules.Add(schedule);
    await dbContext.SaveChangesAsync(ct);

    return Results.Created($"/api/jobs/{jobId}/schedules/{schedule.Id}",
        new JobScheduleResponse(schedule.Id, schedule.Name, schedule.CronExpression, schedule.TimeZoneId, schedule.IsEnabled, schedule.LastRunAtUtc, schedule.NextRunAtUtc));
});

app.MapPost("/api/jobs/{jobId:guid}/run", async (Guid jobId, JobExecutor executor, CancellationToken ct) =>
{
    var job = await executor.LoadJobGraphAsync(jobId, ct);
    if (job is null)
    {
        return Results.NotFound();
    }

    await executor.ExecuteJobAsync(job, ct);
    return Results.Ok("Job started and completed successfully.");
});

app.Run();

static JobResponse MapToResponse(JobDefinition job)
{
    var orderedSteps = job.Steps.OrderBy(x => x.Sequence)
        .Select(x => new JobStepResponse(x.Id, x.Name, x.Sequence, x.SqlScript))
        .ToList();

    var schedules = job.Schedules
        .Select(x => new JobScheduleResponse(x.Id, x.Name, x.CronExpression, x.TimeZoneId, x.IsEnabled, x.LastRunAtUtc, x.NextRunAtUtc))
        .ToList();

    return new JobResponse(job.Id, job.Name, job.Description, job.IsEnabled, orderedSteps, schedules);
}
