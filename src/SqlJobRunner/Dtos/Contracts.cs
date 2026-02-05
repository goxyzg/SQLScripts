namespace SqlJobRunner.Dtos;

public record CreateJobRequest(string Name, string? Description);
public record AddJobStepRequest(string Name, int Sequence, string SqlScript);
public record AddJobScheduleRequest(string Name, string CronExpression, string TimeZoneId);

public record JobResponse(Guid Id, string Name, string Description, bool IsEnabled, IReadOnlyList<JobStepResponse> Steps, IReadOnlyList<JobScheduleResponse> Schedules);
public record JobStepResponse(Guid Id, string Name, int Sequence, string SqlScript);
public record JobScheduleResponse(Guid Id, string Name, string CronExpression, string TimeZoneId, bool IsEnabled, DateTimeOffset? LastRunAtUtc, DateTimeOffset? NextRunAtUtc);
