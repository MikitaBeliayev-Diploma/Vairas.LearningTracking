namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TrainingEvidenceItemEntityTypeConfiguration : IEntityTypeConfiguration<TrainingEvidenceItem>
{
    public void Configure(EntityTypeBuilder<TrainingEvidenceItem> builder)
    {
        builder.ToTable("training_evidence_item");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
