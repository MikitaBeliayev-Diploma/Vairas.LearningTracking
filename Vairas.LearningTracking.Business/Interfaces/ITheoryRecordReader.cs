namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A theory record of the journal as it is shown: the current version with the attendance.</summary>
public interface ITheoryRecordReader
{
    Task<TheoryRecordResult> ReadAsync(TheoryTrainingRecord record, CancellationToken ct);
}
