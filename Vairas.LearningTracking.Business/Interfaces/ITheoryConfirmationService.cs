namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The confirmation of a theory record by the teacher who gave the lesson.</summary>
public interface ITheoryConfirmationService
{
    Task<CommandOutcome<TheoryRecordDto>> ConfirmTheoryAsync(
        Guid school,
        Guid id,
        long revision,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
