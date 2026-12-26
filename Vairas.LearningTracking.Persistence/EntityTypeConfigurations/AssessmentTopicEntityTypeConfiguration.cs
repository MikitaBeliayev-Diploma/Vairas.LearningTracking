namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentTopicEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentTopic>
{
    public void Configure(EntityTypeBuilder<AssessmentTopic> builder)
    {
        builder.ToTable("assessment_topic");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
