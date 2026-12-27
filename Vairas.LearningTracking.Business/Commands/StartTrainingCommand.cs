namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Initial immutable binding to an externally owned enrollment.</summary>
public sealed record StartTrainingCommand(Guid SchoolId, Guid EnrollmentId, Guid ProgramVersionId);
