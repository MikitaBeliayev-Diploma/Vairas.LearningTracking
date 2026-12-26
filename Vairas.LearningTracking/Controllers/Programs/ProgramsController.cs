namespace Vairas.LearningTracking.Controllers.Programs;

[Authorize(Policy = AuthorizationPolicies.LearningEntry), Route("api/v1/training-programs")]
public sealed class ProgramsController(
    ITrainingProgramService programs,
    IProgramVersionService programVersions,
    ILearningActorFactory actors
) : VairasApiBaseController
{
    /// <summary>Create a school-owned programme identity.</summary>
    [HttpPost(Name = "createTrainingProgram"), ProducesResponseType<ProgramResponse>(201)]
    public async Task<ActionResult<ProgramResponse>> Create(CreateProgramRequest request, CancellationToken ct)
    {
        var r = await programs.CreateProgramAsync(
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/training-programs?schoolId={request.SchoolId:D}"
        );
    }

    /// <summary>List the current administrator's school programmes.</summary>
    [HttpGet(Name = "listTrainingPrograms")]
    public async Task<ActionResult<ProgramResponse[]>> List(Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (await programs.ProgramsAsync(schoolId, await actors.CreateAsync(HttpContext, ct), ct))
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>List all retained draft, published and retired versions in the administrator's school.</summary>
    [HttpGet("{programId:guid}/versions", Name = "listProgramVersions")]
    public async Task<ActionResult<ProgramVersionResponse[]>> Versions(
        Guid programId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (await programs.ProgramVersionsAsync(schoolId, programId, await actors.CreateAsync(HttpContext, ct), ct))
                .Select(x => x.ToResponse())
                .ToArray()
        );
    }

    /// <summary>Create an editable curriculum version under optimistic programme revision.</summary>
    [
        HttpPost("{programId:guid}/versions", Name = "createProgramVersion"),
        ProducesResponseType<ProgramVersionResponse>(201)
    ]
    public async Task<ActionResult<ProgramVersionResponse>> CreateVersion(
        Guid programId,
        ProgramVersionRequest request,
        CancellationToken ct
    )
    {
        var r = await programVersions.SaveVersionAsync(
            programId,
            null,
            request.ToCommand(),
            Operation(),
            await actors.CreateAsync(HttpContext, ct),
            ct
        );
        return CreatedOrReplay(
            r.Replayed,
            r.Value.ToResponse(),
            $"/api/v1/training-program-versions/{r.Value.ProgramVersionId:D}?schoolId={request.SchoolId:D}"
        );
    }

    /// <summary>Replace draft content; published and retired content is immutable.</summary>
    [HttpPut("{programId:guid}/versions/{versionId:guid}", Name = "editProgramDraft")]
    public async Task<ActionResult<ProgramVersionResponse>> Edit(
        Guid programId,
        Guid versionId,
        ProgramVersionRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await programVersions.SaveVersionAsync(
                    programId,
                    versionId,
                    request.ToCommand(),
                    Operation(),
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).Value.ToResponse()
        );
    }

    /// <summary>Read the complete exact curriculum version.</summary>
    [HttpGet("/api/v1/training-program-versions/{versionId:guid}", Name = "getProgramVersion")]
    public async Task<ActionResult<ProgramVersionResponse>> Get(Guid versionId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await programs.VersionAsync(schoolId, versionId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Publish or retire a version with current verified applicability and explicit revision.</summary>
    [HttpPost(
        "/api/v1/training-program-versions/{versionId:guid}/{transition:regex(^(publish|retire)$)}",
        Name = "changeProgramLifecycle"
    )]
    public async Task<ActionResult<ProgramVersionResponse>> Lifecycle(
        Guid versionId,
        string transition,
        Guid schoolId,
        RevisionRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await programVersions.LifecycleAsync(
                    schoolId,
                    versionId,
                    transition,
                    request.ToCommand(),
                    Operation(),
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).Value.ToResponse()
        );
    }
}
