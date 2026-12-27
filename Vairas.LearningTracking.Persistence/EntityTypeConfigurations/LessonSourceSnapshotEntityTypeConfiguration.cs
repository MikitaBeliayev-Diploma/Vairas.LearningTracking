namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class LessonSourceSnapshotEntityTypeConfiguration : IEntityTypeConfiguration<LessonSourceSnapshot>
{
    public void Configure(EntityTypeBuilder<LessonSourceSnapshot> builder)
    {
        builder.ToTable("lesson_source_snapshot");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Kind).HasConversion<string>();
    }
}
