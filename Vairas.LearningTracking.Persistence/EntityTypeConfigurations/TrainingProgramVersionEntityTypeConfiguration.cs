namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TrainingProgramVersionEntityTypeConfiguration : IEntityTypeConfiguration<TrainingProgramVersion>
{
    public void Configure(EntityTypeBuilder<TrainingProgramVersion> builder)
    {
        builder.ToTable("training_program_version");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Status).HasConversion<string>();
    }
}
