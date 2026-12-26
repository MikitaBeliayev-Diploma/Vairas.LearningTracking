namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class TheoryRecordVersionEntityTypeConfiguration : IEntityTypeConfiguration<TheoryRecordVersion>
{
    public void Configure(EntityTypeBuilder<TheoryRecordVersion> builder)
    {
        builder.ToTable("theory_record_version");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
