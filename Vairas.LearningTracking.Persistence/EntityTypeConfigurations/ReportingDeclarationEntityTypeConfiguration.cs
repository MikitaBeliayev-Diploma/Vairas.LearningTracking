namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class ReportingDeclarationEntityTypeConfiguration : IEntityTypeConfiguration<ReportingDeclaration>
{
    public void Configure(EntityTypeBuilder<ReportingDeclaration> builder)
    {
        builder.ToTable("reporting_declaration");
        builder.HasKey(x => x.Id);
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
