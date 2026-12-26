namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TrainingEvidenceCheckEntityTypeConfiguration : IEntityTypeConfiguration<TrainingEvidenceCheck>
{
    public void Configure(EntityTypeBuilder<TrainingEvidenceCheck> builder)
    {
        builder.ToTable("training_evidence_check");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.CheckScope).HasConversion<string>();
        builder.Property(x => x.Outcome).HasConversion<string>();
    }
}
