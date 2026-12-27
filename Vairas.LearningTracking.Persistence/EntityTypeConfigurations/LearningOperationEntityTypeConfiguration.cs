namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class LearningOperationEntityTypeConfiguration : IEntityTypeConfiguration<LearningOperation>
{
    public void Configure(EntityTypeBuilder<LearningOperation> builder)
    {
        builder.ToTable("learning_operation");
        // The Idempotency-Key is chosen by the client, so it is unique inside a school only.
        builder.HasKey(x => new { x.SchoolId, x.Id });
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ResultJson).HasColumnType("text");
    }
}
