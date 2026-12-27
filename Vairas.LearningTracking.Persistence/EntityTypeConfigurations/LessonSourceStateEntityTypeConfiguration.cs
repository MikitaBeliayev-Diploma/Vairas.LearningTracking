namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class LessonSourceStateEntityTypeConfiguration : IEntityTypeConfiguration<LessonSourceState>
{
    public void Configure(EntityTypeBuilder<LessonSourceState> builder)
    {
        builder.ToTable("lesson_source_state");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Freshness).HasConversion<string>();
    }
}
