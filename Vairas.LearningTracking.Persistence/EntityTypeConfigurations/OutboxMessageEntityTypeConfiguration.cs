namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class OutboxMessageEntityTypeConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_message");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        // The delivery worker looks for what is not sent yet and is due.
        builder.HasIndex(x => new { x.SentAt, x.NextAttemptAt });
    }
}
