using Microsoft.EntityFrameworkCore;
using SqlJobRunner.Domain;

namespace SqlJobRunner.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<JobDefinition> Jobs => Set<JobDefinition>();
    public DbSet<JobStep> JobSteps => Set<JobStep>();
    public DbSet<JobSchedule> JobSchedules => Set<JobSchedule>();
    public DbSet<JobExecutionLog> JobExecutionLogs => Set<JobExecutionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JobDefinition>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(1000);

            builder.HasMany(x => x.Steps)
                .WithOne(x => x.JobDefinition)
                .HasForeignKey(x => x.JobDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Schedules)
                .WithOne(x => x.JobDefinition)
                .HasForeignKey(x => x.JobDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobStep>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.SqlScript).IsRequired();
            builder.HasIndex(x => new { x.JobDefinitionId, x.Sequence }).IsUnique();
        });

        modelBuilder.Entity<JobSchedule>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.CronExpression).HasMaxLength(100).IsRequired();
            builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<JobExecutionLog>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Message).HasMaxLength(4000);
        });
    }
}
