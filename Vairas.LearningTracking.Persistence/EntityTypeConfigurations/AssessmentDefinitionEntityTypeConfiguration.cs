namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentDefinitionEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentDefinition>
{
    public void Configure(EntityTypeBuilder<AssessmentDefinition> builder)
    {
        builder.ToTable("assessment_definition");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
