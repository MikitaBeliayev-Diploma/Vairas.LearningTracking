namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A practical record of the journal as it is shown: the current version with the answers given so far.</summary>
public interface IPracticalRecordReader
{
    /// <summary>A teacher who is not assigned to the learner's group still reads the records of the lessons that teacher gave.</summary>
    Task<bool> IsOwnLessonAsync(PracticalTrainingRecord record, LearningActor actor, CancellationToken ct);

    Task<PracticalRecordResult> ReadAsync(PracticalTrainingRecord record, CancellationToken ct);
}
