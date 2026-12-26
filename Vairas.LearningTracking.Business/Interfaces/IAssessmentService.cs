namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The results of assessments and their corrections.</summary>
public interface IAssessmentService
{
    Task<CommandOutcome<AssessmentDto>> AssessAsync(
        RecordAssessmentResultCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<AssessmentDto[]> AssessmentsAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task<AssessmentVersionDto[]> AssessmentHistoryAsync(
        Guid school,
        Guid assessment,
        LearningActor actor,
        CancellationToken ct
    );
}
