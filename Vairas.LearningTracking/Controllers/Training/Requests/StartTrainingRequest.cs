namespace Vairas.LearningTracking.Controllers.Training.Requests;

/// <summary>Initial immutable binding to an externally owned enrollment.</summary>
public sealed record StartTrainingRequest(Guid SchoolId, Guid EnrollmentId, Guid ProgramVersionId);
