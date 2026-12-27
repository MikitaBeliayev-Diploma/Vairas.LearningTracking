namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class PracticalTrainingRecordEntityTypeConfiguration : IEntityTypeConfiguration<PracticalTrainingRecord>
{
    public void Configure(EntityTypeBuilder<PracticalTrainingRecord> builder)
    {
        builder.ToTable("practical_training_record");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
