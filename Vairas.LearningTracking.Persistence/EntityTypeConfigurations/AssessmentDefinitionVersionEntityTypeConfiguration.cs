namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentDefinitionVersionEntityTypeConfiguration
    : IEntityTypeConfiguration<AssessmentDefinitionVersion>
{
    public void Configure(EntityTypeBuilder<AssessmentDefinitionVersion> builder)
    {
        builder.ToTable("assessment_definition_version");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.TrainingKind).HasConversion<string>();
        builder.Property(x => x.Stage).HasConversion<string>();
    }
}
