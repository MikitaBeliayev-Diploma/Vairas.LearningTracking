namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Append an authorized correction or historical review outcome without rewriting the performed attempt.</summary>
public sealed record CorrectAssessmentCommand(
    long ExpectedRevision,
    int Mark,
    ResultStatus Status,
    string CorrectionReason,
    DateTimeOffset? ReviewedInvalidationAt = null,
    string? Comment = null,
    TopicMarkDto[]? TopicMarks = null
);
