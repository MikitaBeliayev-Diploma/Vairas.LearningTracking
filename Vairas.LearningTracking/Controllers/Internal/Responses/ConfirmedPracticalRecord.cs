namespace Vairas.LearningTracking.Controllers.Internal.Responses;

/// <summary>Exact current confirmed version and credited teaching duration.</summary>
public sealed record ConfirmedPracticalRecord(Guid RecordId, long Revision, int ActualMinutes);
