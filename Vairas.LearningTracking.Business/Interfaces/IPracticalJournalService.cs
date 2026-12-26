namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The practical part of the journal: the record of a driving lesson and the answers of both participants.</summary>
public interface IPracticalJournalService
{
    Task<PracticalRecordDto[]> PracticalRecordsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandOutcome<PracticalRecordDto>> PracticalAsync(
        Guid? id,
        PracticalFactsDto facts,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<PracticalRecordDto> PracticalReadAsync(Guid school, Guid id, LearningActor actor, CancellationToken ct);
}
