namespace Vairas.LearningTracking.Business.Models;

/// <summary>What an instructor or a learner says about the current version of a practical record.</summary>
public sealed record PracticalAnswer(
    Guid SchoolId,
    Guid RecordId,
    long Revision,
    ResponseKind Response,
    string? Reason,
    Guid Operation
);
