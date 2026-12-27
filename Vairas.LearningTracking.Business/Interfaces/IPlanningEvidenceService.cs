namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the scheduling service asks about one learner: whether the programme applies, what is still required and whether an assessment may be appointed.</summary>
public interface IPlanningEvidenceService
{
    Task<ProgrammeApplicabilityDto> ApplicabilityAsync(
        CheckProgrammeApplicabilityCommand command,
        CancellationToken ct
    );

    Task<TrainingRequirementEvidenceDto> RequirementAsync(CheckTrainingRequirementCommand r, CancellationToken ct);

    Task<AssessmentEvidenceDto> AssessmentEvidenceAsync(CheckAssessmentEvidenceCommand value, CancellationToken ct);
}
