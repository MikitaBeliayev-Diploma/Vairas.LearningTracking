namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ReadinessDecisionEntityTypeConfiguration : IEntityTypeConfiguration<ReadinessDecision>
{
    public void Configure(EntityTypeBuilder<ReadinessDecision> builder)
    {
        builder.ToTable("readiness_decision");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
