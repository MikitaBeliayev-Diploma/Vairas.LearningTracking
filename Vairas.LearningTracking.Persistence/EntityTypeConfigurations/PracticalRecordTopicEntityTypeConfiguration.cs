namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class PracticalRecordTopicEntityTypeConfiguration : IEntityTypeConfiguration<PracticalRecordTopic>
{
    public void Configure(EntityTypeBuilder<PracticalRecordTopic> builder)
    {
        builder.ToTable("practical_record_topic");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
