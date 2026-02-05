namespace SqlJobRunner.Domain;

public class JobExecutionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobDefinitionId { get; set; }
    public JobDefinition JobDefinition { get; set; } = default!;

    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset FinishedAtUtc { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
