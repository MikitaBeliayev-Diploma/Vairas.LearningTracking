namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class DocumentReleaseDecisionEntityTypeConfiguration : IEntityTypeConfiguration<DocumentReleaseDecision>
{
    public void Configure(EntityTypeBuilder<DocumentReleaseDecision> builder)
    {
        builder.ToTable("document_release_decision");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
