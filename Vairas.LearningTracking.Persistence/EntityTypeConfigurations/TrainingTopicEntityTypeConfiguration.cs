namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TrainingTopicEntityTypeConfiguration : IEntityTypeConfiguration<TrainingTopic>
{
    public void Configure(EntityTypeBuilder<TrainingTopic> builder)
    {
        builder.ToTable("training_topic");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
