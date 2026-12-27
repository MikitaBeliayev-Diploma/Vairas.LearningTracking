namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class InboxMessageEntityTypeConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_message");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
