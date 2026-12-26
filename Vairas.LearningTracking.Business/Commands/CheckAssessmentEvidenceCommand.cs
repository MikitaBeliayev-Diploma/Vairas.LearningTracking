namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Readiness lookup requested on behalf of an authenticated Scheduling user.</summary>
public sealed record CheckAssessmentEvidenceCommand(AssessmentAllocationDto Request, Guid ActorUserId);
