namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the scheduling service asks about one learner: whether the programme applies, what is still required and whether an assessment may be appointed.</summary>
public interface IPlanningEvidenceService
{
    Task<ProgrammeApplicabilityResponse> ApplicabilityAsync(
        ProgrammeApplicabilityRequest request,
        CancellationToken ct
    );

    Task<TrainingRequirementEvidence> RequirementAsync(TrainingRequirementRequest r, CancellationToken ct);

    Task<AssessmentEvidence> AssessmentEvidenceAsync(AssessmentEvidenceRequest value, CancellationToken ct);
}
