namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ReadinessRequirementResultEntityTypeConfiguration
    : IEntityTypeConfiguration<ReadinessRequirementResult>
{
    public void Configure(EntityTypeBuilder<ReadinessRequirementResult> builder)
    {
        builder.ToTable("readiness_requirement_result");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Status).HasConversion<string>();
    }
}
