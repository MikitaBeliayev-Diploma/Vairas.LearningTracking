namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TrainingEvidenceSnapshotEntityTypeConfiguration : IEntityTypeConfiguration<TrainingEvidenceSnapshot>
{
    public void Configure(EntityTypeBuilder<TrainingEvidenceSnapshot> builder)
    {
        builder.ToTable("training_evidence_snapshot");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
