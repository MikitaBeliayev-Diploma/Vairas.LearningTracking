namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentReadinessEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentReadiness>
{
    public void Configure(EntityTypeBuilder<AssessmentReadiness> builder)
    {
        builder.ToTable("assessment_readiness");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
