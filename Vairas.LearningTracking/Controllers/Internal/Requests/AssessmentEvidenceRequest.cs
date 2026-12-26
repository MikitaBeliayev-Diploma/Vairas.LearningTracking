namespace Vairas.LearningTracking.Controllers.Internal.Requests;

/// <summary>Readiness lookup requested on behalf of an authenticated Scheduling user.</summary>
public sealed record AssessmentEvidenceRequest(AssessmentAllocationRequest Request, Guid ActorUserId);
