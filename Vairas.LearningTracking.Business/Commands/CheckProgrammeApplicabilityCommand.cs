namespace Vairas.LearningTracking.Business.Commands;

/// <summary>School checks a prospective association without requiring it already to have been committed.</summary>
public sealed record CheckProgrammeApplicabilityCommand(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid GroupId,
    Guid ProgramVersionId
);
