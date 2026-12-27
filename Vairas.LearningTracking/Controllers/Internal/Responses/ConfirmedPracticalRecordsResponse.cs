namespace Vairas.LearningTracking.Controllers.Internal.Responses;

/// <summary>Only current confirmed practical versions for an authorized document consumer.</summary>
public sealed record ConfirmedPracticalRecordsResponse(
    Guid EnrollmentId,
    string SnapshotVersion,
    ConfirmedPracticalRecord[] Records
);
