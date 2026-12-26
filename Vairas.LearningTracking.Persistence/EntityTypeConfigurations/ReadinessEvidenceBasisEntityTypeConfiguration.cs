namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ReadinessEvidenceBasisEntityTypeConfiguration : IEntityTypeConfiguration<ReadinessEvidenceBasis>
{
    public void Configure(EntityTypeBuilder<ReadinessEvidenceBasis> builder)
    {
        builder.ToTable("readiness_evidence_basis");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
