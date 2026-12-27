namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Scheduling asks whether an additional lesson of <paramref name="Kind"/> addresses an outstanding requirement (US-010).</summary>
public sealed record CheckTrainingRequirementCommand(
    Guid SchoolId,
    Guid EnrollmentId,
    TrainingKind Kind,
    Guid ActorUserId
);
