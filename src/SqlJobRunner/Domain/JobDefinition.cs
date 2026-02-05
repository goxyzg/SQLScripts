namespace SqlJobRunner.Domain;

public class JobDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public List<JobStep> Steps { get; set; } = [];
    public List<JobSchedule> Schedules { get; set; } = [];
}
