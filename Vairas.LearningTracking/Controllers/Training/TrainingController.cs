namespace Vairas.LearningTracking.Controllers.Training;

[Authorize(Policy = AuthorizationPolicies.LearningEntry), Route("api/v1/student-trainings")]
public sealed class TrainingController(
    ITrainingEnrollmentService enrollments,
    IReadinessService readiness,
    IReadinessDecisionService readinessDecisions,
    IAssessmentService assessments,
    IAssessmentCorrectionService assessmentCorrections,
    ITrainingEvidenceService evidence,
    ILearningActorFactory actors
) : VairasApiBaseController
{
    /// <summary>Read the exact assessment definitions and prerequisites pinned to an authorized enrollment.</summary>
    [HttpGet("{enrollmentId:guid}/assessment-definitions", Name = "getEnrollmentAssessmentDefinitions")]
    public async Task<ActionResult<DefinitionInput[]>> Definitions(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await enrollments.EnrollmentDefinitionsAsync(
                    schoolId,
                    enrollmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            )
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Read the topics of the programme version an authorized enrollment follows.</summary>
    [HttpGet("{enrollmentId:guid}/topics", Name = "getEnrollmentTopics")]
    public async Task<ActionResult<TopicInput[]>> Topics(Guid enrollmentId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await enrollments.EnrollmentTopicsAsync(
                    schoolId,
                    enrollmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            )
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Pin a verified published programme to one School-owned enrollment.</summary>
    [HttpPost(Name = "startStudentTraining"), ProducesResponseType<TrainingEnrollmentResponse>(201)]
    public async Task<ActionResult<TrainingEnrollmentResponse>> Start(
        StartTrainingRequest request,
        CancellationToken ct
    )
    {
        var r = await enrollments.StartAsync(
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/student-trainings/{r.Value.EnrollmentId:D}/progress?schoolId={request.SchoolId:D}"
        );
    }

    /// <summary>Get derived current hours, deficits, pending records and verification state.</summary>
    [HttpGet("{enrollmentId:guid}/progress", Name = "getStudentProgress")]
    public async Task<ActionResult<ProgressResponse>> Progress(Guid enrollmentId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await readiness.ProgressAsync(schoolId, enrollmentId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Evaluate the selected final assessment's formal pre-assessment prerequisites.</summary>
    [
        HttpPost("{enrollmentId:guid}/readiness-evaluations", Name = "evaluateReadiness"),
        ProducesResponseType<ReadinessResponse>(201)
    ]
    public async Task<ActionResult<ReadinessResponse>> Evaluate(
        Guid enrollmentId,
        Guid schoolId,
        EvaluateReadinessRequest request,
        CancellationToken ct
    )
    {
        var r = await readiness.EvaluateAsync(
            schoolId,
            enrollmentId,
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/student-trainings/{enrollmentId:D}/readiness?schoolId={schoolId:D}"
        );
    }

    /// <summary>Qualified assessor records a separate decision after current prerequisite validation.</summary>
    [HttpPost("{enrollmentId:guid}/readiness-decisions", Name = "decideReadiness")]
    public async Task<ActionResult<ReadinessResponse>> Decide(
        Guid enrollmentId,
        Guid schoolId,
        ReadinessDecisionRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await readinessDecisions.DecideAsync(
                    schoolId,
                    enrollmentId,
                    request.ToCommand(),
                    Operation(),
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).Value.ToResponse()
        );
    }

    /// <summary>Read current evaluations, decisions and invalidation state.</summary>
    [HttpGet("{enrollmentId:guid}/readiness", Name = "getReadiness")]
    public async Task<ActionResult<ReadinessResponse[]>> Readiness(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (await readiness.ReadinessAsync(schoolId, enrollmentId, await actors.CreateAsync(HttpContext, ct), ct))
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Read the whole readiness decision history of the enrollment (actor, time, decision, reason, basis, invalidation), newest first.</summary>
    [HttpGet("{enrollmentId:guid}/readiness-decisions", Name = "listReadinessDecisions")]
    public async Task<ActionResult<ReadinessDecisionHistoryItem[]>> ReadinessDecisions(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await readinessDecisions.ReadinessDecisionsAsync(
                    schoolId,
                    enrollmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            )
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Record a performed assessment attempt separately from scheduling and readiness.</summary>
    [
        HttpPost("{enrollmentId:guid}/assessments", Name = "recordAssessmentResult"),
        ProducesResponseType<AssessmentResponse>(201)
    ]
    public async Task<ActionResult<AssessmentResponse>> Assess(
        Guid enrollmentId,
        AssessmentResultRequest request,
        CancellationToken ct
    )
    {
        if (enrollmentId != request.EnrollmentId)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var r = await assessments.AssessAsync(
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/student-trainings/{enrollmentId:D}/assessments?schoolId={request.SchoolId:D}"
        );
    }

    /// <summary>Read each attempt's latest result with current historical validity.</summary>
    [HttpGet("{enrollmentId:guid}/assessments", Name = "getAssessmentResults")]
    public async Task<ActionResult<AssessmentResponse[]>> Assessments(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (await assessments.AssessmentsAsync(schoolId, enrollmentId, await actors.CreateAsync(HttpContext, ct), ct))
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Append an assessment correction, annulment or documented historical review.</summary>
    [HttpPost("/api/v1/assessments/{assessmentId:guid}/versions", Name = "reviseAssessmentResult")]
    public async Task<ActionResult<AssessmentResponse>> Correct(
        Guid assessmentId,
        Guid schoolId,
        CorrectAssessmentRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await assessmentCorrections.CorrectAssessmentAsync(
                    schoolId,
                    assessmentId,
                    request.ToCommand(),
                    Operation(),
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).Value.ToResponse()
        );
    }

    /// <summary>Read retained result versions, correction reasons and exact historical review provenance.</summary>
    [HttpGet("/api/v1/assessments/{assessmentId:guid}/versions", Name = "getAssessmentResultHistory")]
    public async Task<ActionResult<AssessmentVersionHistory[]>> History(
        Guid assessmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await assessments.AssessmentHistoryAsync(
                    schoolId,
                    assessmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            )
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Prepare immutable journal or completion evidence with explicit missing checklist items.</summary>
    [
        HttpPost("{enrollmentId:guid}/evidence-snapshots", Name = "prepareTrainingEvidence"),
        ProducesResponseType<EvidenceResponse>(201)
    ]
    public async Task<ActionResult<EvidenceResponse>> Prepare(
        Guid enrollmentId,
        Guid schoolId,
        PrepareEvidenceRequest request,
        CancellationToken ct
    )
    {
        var r = await evidence.PrepareEvidenceAsync(
            schoolId,
            enrollmentId,
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/training-evidence/{r.Value.SnapshotId:D}?schoolId={schoolId:D}"
        );
    }

    /// <summary>Read historical evidence plus its current release eligibility.</summary>
    [HttpGet("/api/v1/training-evidence/{snapshotId:guid}", Name = "getTrainingEvidence")]
    public async Task<ActionResult<EvidenceResponse>> Evidence(Guid snapshotId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await evidence.EvidenceAsync(schoolId, snapshotId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Record a declaration of manual external reporting; no submission is performed.</summary>
    [
        HttpPost("{enrollmentId:guid}/reporting-declarations", Name = "declareManualReporting"),
        ProducesResponseType<ReportingDeclarationResponse>(201)
    ]
    public async Task<ActionResult<ReportingDeclarationResponse>> Declare(
        Guid enrollmentId,
        Guid schoolId,
        ReportingDeclarationRequest request,
        CancellationToken ct
    )
    {
        var r = await evidence.DeclareAsync(
            schoolId,
            enrollmentId,
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/training-evidence/{r.Value.SnapshotId:D}?schoolId={schoolId:D}"
        );
    }

    /// <summary>Read the internal manual-reporting declarations of one enrollment; they are not external acknowledgements.</summary>
    [HttpGet("{enrollmentId:guid}/reporting-declarations", Name = "getReportingDeclarations")]
    public async Task<ActionResult<ReportingDeclarationDetail[]>> Declarations(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (await evidence.DeclarationsAsync(schoolId, enrollmentId, await actors.CreateAsync(HttpContext, ct), ct))
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }
}
