namespace Vairas.LearningTracking.Controllers.Internal.Responses;

/// <summary>Exact prospective School association decision.</summary>
public sealed record ProgrammeApplicabilityResponse(
    bool Allowed,
    Guid SchoolId,
    Guid EnrollmentId,
    Guid GroupId,
    Guid ProgramVersionId,
    DateTimeOffset ValidUntil
);
