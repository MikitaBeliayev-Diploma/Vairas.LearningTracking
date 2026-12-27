namespace Vairas.LearningTracking.Business.Commands;

/// <summary>A performed attempt; the server derives its pass/fail outcome from the pinned scale.</summary>
public sealed record RecordAssessmentResultCommand(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentDefinitionVersionId,
    int Mark,
    DateTimeOffset AssessedAt,
    Guid? ReadinessDecisionId = null,
    Guid? AppointmentId = null,
    string? Comment = null,
    TopicMarkDto[]? TopicMarks = null
);
