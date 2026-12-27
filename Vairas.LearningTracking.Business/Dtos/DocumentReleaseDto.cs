namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Durable historical owner decision; no reusable release token.</summary>
public sealed record DocumentReleaseDto(
    Guid OperationId,
    string Status,
    long EvaluatedRevision,
    DateTimeOffset DecidedAt,
    string Reason
);
