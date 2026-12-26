namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the scheduling service asks for before it plans a lesson or an assessment.</summary>
public interface IPlanningService
{
    Task<ProgrammeApplicabilityResponse> ApplicabilityAsync(
        ProgrammeApplicabilityRequest request,
        CancellationToken ct
    );

    Task<TrainingRequirementEvidence> RequirementAsync(TrainingRequirementRequest r, CancellationToken ct);

    Task<AssessmentEvidence> AssessmentEvidenceAsync(AssessmentEvidenceRequest value, CancellationToken ct);

    Task<LearningPlan> PlanAsync(PlanningInputsRequest request, CancellationToken ct);
}
