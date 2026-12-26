namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class PracticalRecordResponseEntityTypeConfiguration : IEntityTypeConfiguration<PracticalRecordResponse>
{
    public void Configure(EntityTypeBuilder<PracticalRecordResponse> builder)
    {
        builder.ToTable("practical_record_response");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // Stored as the name of the value.
        builder.Property(x => x.ActorRole).HasConversion<string>();
        builder.Property(x => x.Response).HasConversion<string>();
    }
}
