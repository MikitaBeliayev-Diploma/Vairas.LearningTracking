namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The theory part of the journal: the record of a group lesson with the attendance of each learner.</summary>
public interface ITheoryJournalService
{
    Task<CommandOutcome<TheoryRecordDto>> TheoryAsync(
        Guid? id,
        TheoryFactsDto facts,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<GroupRoster> TheoryRosterAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct);

    Task<TheoryRecordDto[]> TheoryRecordsAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct);

    Task<TheoryRecordDto> TheoryReadAsync(Guid school, Guid id, LearningActor actor, CancellationToken ct);
}
