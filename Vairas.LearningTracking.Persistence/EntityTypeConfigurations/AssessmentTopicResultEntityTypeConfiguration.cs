namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class AssessmentTopicResultEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentTopicResult>
{
    public void Configure(EntityTypeBuilder<AssessmentTopicResult> builder)
    {
        builder.ToTable("assessment_topic_result");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
