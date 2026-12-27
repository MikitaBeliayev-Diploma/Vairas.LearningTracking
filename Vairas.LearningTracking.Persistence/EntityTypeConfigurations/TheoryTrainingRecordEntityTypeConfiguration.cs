namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TheoryTrainingRecordEntityTypeConfiguration : IEntityTypeConfiguration<TheoryTrainingRecord>
{
    public void Configure(EntityTypeBuilder<TheoryTrainingRecord> builder)
    {
        builder.ToTable("theory_training_record");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
