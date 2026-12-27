namespace Vairas.LearningTracking.Persistence.EntityTypeConfigurations;

public sealed class PolicyAttestationEntityTypeConfiguration : IEntityTypeConfiguration<PolicyAttestation>
{
    public void Configure(EntityTypeBuilder<PolicyAttestation> builder)
    {
        builder.ToTable("policy_attestation");
        // The same checklist version is attested by each school that publishes a programme on it.
        builder.HasKey(x => new { x.SchoolId, x.Id });
        // The service chooses the identifier before the row is saved.
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}
