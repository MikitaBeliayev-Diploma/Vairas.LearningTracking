namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Only current confirmed practical versions for an authorized document consumer.</summary>
public sealed record ConfirmedPracticalRecordsDto(
    Guid EnrollmentId,
    string SnapshotVersion,
    ConfirmedPracticalRecordDto[] Records
);
