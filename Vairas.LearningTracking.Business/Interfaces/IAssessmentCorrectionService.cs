namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The correction of a recorded assessment result.</summary>
public interface IAssessmentCorrectionService
{
    Task<CommandResult<AssessmentResponse>> CorrectAssessmentAsync(
        Guid school,
        Guid assessment,
        CorrectAssessmentRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
