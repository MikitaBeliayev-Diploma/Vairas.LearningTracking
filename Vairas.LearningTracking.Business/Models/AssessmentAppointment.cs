namespace Vairas.LearningTracking.Business.Models;

/// <summary>Exact optional calendar allocation; this does not prove an assessment was performed.</summary>
public sealed record AssessmentAppointment(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid DefinitionVersionId,
    Guid TeacherId,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt
);
