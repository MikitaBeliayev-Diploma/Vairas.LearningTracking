namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The results of assessments and their corrections.</summary>
public interface IAssessmentService
{
    Task<CommandResult<AssessmentResponse>> AssessAsync(
        AssessmentResultRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandResult<AssessmentResponse>> CorrectAssessmentAsync(
        Guid school,
        Guid assessment,
        CorrectAssessmentRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<AssessmentResponse[]> AssessmentsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<AssessmentVersionHistory[]> AssessmentHistoryAsync(
        Guid school,
        Guid assessment,
        LearningActor actor,
        CancellationToken ct
    );
}
