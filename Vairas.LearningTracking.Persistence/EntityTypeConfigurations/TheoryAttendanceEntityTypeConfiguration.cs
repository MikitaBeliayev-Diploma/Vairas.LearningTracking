namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TheoryAttendanceEntityTypeConfiguration : IEntityTypeConfiguration<TheoryAttendance>
{
    public void Configure(EntityTypeBuilder<TheoryAttendance> builder)
    {
        builder.ToTable("theory_attendance");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
