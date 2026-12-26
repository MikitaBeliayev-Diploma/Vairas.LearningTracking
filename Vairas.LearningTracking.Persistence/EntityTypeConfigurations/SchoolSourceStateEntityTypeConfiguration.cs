namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class SchoolSourceStateEntityTypeConfiguration : IEntityTypeConfiguration<SchoolSourceState>
{
    public void Configure(EntityTypeBuilder<SchoolSourceState> builder)
    {
        builder.ToTable("school_source_state");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
