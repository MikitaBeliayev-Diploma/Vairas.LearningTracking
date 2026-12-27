namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Current minimal assessment outcome. Marks, journal details and comments are deliberately absent.</summary>
public sealed record NotificationSourceDto(
    Guid SchoolId,
    Guid SourceId,
    long Revision,
    string Kind,
    string Status,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    Guid[] EnrollmentIds,
    Guid? TeacherId,
    DateTimeOffset? AssessedAt,
    string? Outcome
);
