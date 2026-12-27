namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Re-checks whoever approved the readiness of an enrollment and withdraws the approvals that no longer hold.</summary>
public interface IApproverRevalidation
{
    Task RevalidateAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);
}
