namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ReadinessEvaluationEntityTypeConfiguration : IEntityTypeConfiguration<ReadinessEvaluation>
{
    public void Configure(EntityTypeBuilder<ReadinessEvaluation> builder)
    {
        builder.ToTable("readiness_evaluation");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.FormalStatus).HasConversion<string>();
    }
}
