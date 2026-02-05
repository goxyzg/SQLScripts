namespace SqlJobRunner.Domain;

public class JobStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobDefinitionId { get; set; }
    public JobDefinition JobDefinition { get; set; } = default!;

    public int Sequence { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SqlScript { get; set; } = string.Empty;
}
