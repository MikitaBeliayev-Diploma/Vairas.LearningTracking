namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ProgramRuleSourceEntityTypeConfiguration : IEntityTypeConfiguration<ProgramRuleSource>
{
    public void Configure(EntityTypeBuilder<ProgramRuleSource> builder)
    {
        builder.ToTable("program_rule_source");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
