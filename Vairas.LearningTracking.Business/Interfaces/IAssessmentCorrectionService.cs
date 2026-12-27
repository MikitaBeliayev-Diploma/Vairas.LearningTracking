namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The correction of a recorded assessment result.</summary>
public interface IAssessmentCorrectionService
{
    Task<CommandOutcome<AssessmentDto>> CorrectAssessmentAsync(
        Guid school,
        Guid assessment,
        CorrectAssessmentCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
