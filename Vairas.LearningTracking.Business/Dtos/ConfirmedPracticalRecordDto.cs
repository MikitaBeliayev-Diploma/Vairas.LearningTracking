namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Exact current confirmed version and credited teaching duration.</summary>
public sealed record ConfirmedPracticalRecordDto(Guid RecordId, long Revision, int ActualMinutes);
