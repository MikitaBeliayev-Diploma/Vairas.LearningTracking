namespace Vairas.LearningTracking.Controllers.Internal;

[Route("internal/v1")]
public sealed class InternalController(
    ITrainingEvidenceService evidence,
    IPlanningService planning,
    IPlanningEvidenceService planningEvidence
) : VairasApiBaseController
{
    /// <summary>Return exact current confirmed practical versions for an authorized document workload.</summary>
    [
        HttpGet(
            "student-trainings/{enrollmentId:guid}/confirmed-practical-records",
            Name = "getConfirmedPracticalRecords"
        ),
        Authorize(Policy = AuthorizationPolicies.EvidenceRead)
    ]
    public async Task<ActionResult<ConfirmedPracticalRecordsResponse>> Confirmed(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok((await evidence.ConfirmedAsync(schoolId, enrollmentId, ct)).ToResponse());
    }

    /// <summary>Return prepared completion evidence and its current release eligibility.</summary>
    [
        HttpGet("student-trainings/{enrollmentId:guid}/completion-evidence", Name = "getCompletionEvidence"),
        Authorize(Policy = AuthorizationPolicies.EvidenceRead)
    ]
    public async Task<ActionResult<EvidenceResponse>> Completion(Guid enrollmentId, Guid schoolId, CancellationToken ct)
    {
        return Ok((await evidence.CompletionAsync(schoolId, enrollmentId, ct)).ToResponse());
    }

    /// <summary>Resolve finite versioned curriculum demands for the exact Scheduling input basis.</summary>
    [
        HttpPost("scheduling/planning-inputs", Name = "getLearningPlanningInputs"),
        Authorize(Policy = AuthorizationPolicies.PlanningRead)
    ]
    public async Task<ActionResult<LearningPlan>> Plan(PlanningInputsRequest request, CancellationToken ct)
    {
        return Ok((await planning.PlanAsync(request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Verify the exact current assessment applicability and readiness basis.</summary>
    [
        HttpPost("scheduling/assessment-evidence", Name = "getLearningAssessmentEvidence"),
        Authorize(Policy = AuthorizationPolicies.ReadinessRead)
    ]
    public async Task<ActionResult<AssessmentEvidence>> Assessment(
        AssessmentEvidenceRequest request,
        CancellationToken ct
    )
    {
        return Ok((await planningEvidence.AssessmentEvidenceAsync(request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Report whether an additional lesson of the given kind addresses an outstanding requirement of the enrollment (US-010).</summary>
    [
        HttpPost("scheduling/training-requirement", Name = "getLearningTrainingRequirement"),
        Authorize(Policy = AuthorizationPolicies.ReadinessRead)
    ]
    public async Task<ActionResult<TrainingRequirementEvidence>> Requirement(
        TrainingRequirementRequest request,
        CancellationToken ct
    )
    {
        return Ok((await planningEvidence.RequirementAsync(request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Verify a prospective School association without circularly requiring the association itself.</summary>
    [
        HttpPost("scheduling/programme-applicability", Name = "checkProgrammeApplicability"),
        Authorize(Policy = AuthorizationPolicies.ProgrammesRead)
    ]
    public async Task<ActionResult<ProgrammeApplicabilityResponse>> Applicability(
        ProgrammeApplicabilityRequest request,
        CancellationToken ct
    )
    {
        return Ok((await planningEvidence.ApplicabilityAsync(request.ToCommand(), ct)).ToResponse());
    }
}
