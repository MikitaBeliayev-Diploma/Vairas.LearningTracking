namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class LessonPlanningPolicyEntityTypeConfiguration : IEntityTypeConfiguration<LessonPlanningPolicy>
{
    public void Configure(EntityTypeBuilder<LessonPlanningPolicy> builder)
    {
        builder.ToTable("lesson_planning_policy");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Kind).HasConversion<string>();
        // A programme version has one planning policy for theory and one for practice.
        builder
            .HasIndex(x => new
            {
                x.SchoolId,
                x.ProgramVersionId,
                x.Kind,
            })
            .IsUnique();
    }
}
