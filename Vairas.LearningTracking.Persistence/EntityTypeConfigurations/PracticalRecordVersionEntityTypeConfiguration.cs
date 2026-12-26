namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class PracticalRecordVersionEntityTypeConfiguration : IEntityTypeConfiguration<PracticalRecordVersion>
{
    public void Configure(EntityTypeBuilder<PracticalRecordVersion> builder)
    {
        builder.ToTable("practical_record_version");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.Validation).HasConversion<string>();
        builder.Property(x => x.DistanceKm).HasPrecision(10, 3);
    }
}
