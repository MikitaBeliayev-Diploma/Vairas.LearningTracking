namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class EnrollmentSourceStateEntityTypeConfiguration : IEntityTypeConfiguration<EnrollmentSourceState>
{
    public void Configure(EntityTypeBuilder<EnrollmentSourceState> builder)
    {
        builder.ToTable("enrollment_source_state");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
