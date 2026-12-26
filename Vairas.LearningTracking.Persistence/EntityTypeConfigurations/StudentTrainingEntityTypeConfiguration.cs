namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class StudentTrainingEntityTypeConfiguration : IEntityTypeConfiguration<StudentTraining>
{
    public void Configure(EntityTypeBuilder<StudentTraining> builder)
    {
        builder.ToTable("student_training");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
