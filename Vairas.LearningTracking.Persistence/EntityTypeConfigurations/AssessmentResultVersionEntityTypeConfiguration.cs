namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentResultVersionEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentResultVersion>
{
    public void Configure(EntityTypeBuilder<AssessmentResultVersion> builder)
    {
        builder.ToTable("assessment_result_version");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
