namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Exact prospective School association decision.</summary>
public sealed record ProgrammeApplicabilityDto(
    bool Allowed,
    Guid SchoolId,
    Guid EnrollmentId,
    Guid GroupId,
    Guid ProgramVersionId,
    DateTimeOffset ValidUntil
);
