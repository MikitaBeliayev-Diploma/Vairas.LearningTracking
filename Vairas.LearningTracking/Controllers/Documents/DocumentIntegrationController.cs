namespace Vairas.LearningTracking.Controllers.Documents;

[Route("internal/v1/documents")]
public sealed class DocumentIntegrationController(
    IDocumentEvidenceService documents,
    IDocumentReleaseService documentReleases,
    UserProfileClient users
) : VairasApiBaseController
{
    /// <summary>Expand exactly one retained enrollment evidence snapshot for document rendering.</summary>
    [
        HttpGet("evidence/{snapshotId:guid}", Name = "getDocumentEvidence"),
        Authorize(Policy = AuthorizationPolicies.DocumentsRead)
    ]
    public async Task<ActionResult<DocumentEvidencePayload>> Evidence(
        Guid snapshotId,
        Guid schoolId,
        Guid enrollmentId,
        Guid actorUserId,
        CancellationToken ct
    )
    {
        await users.RequireActiveAsync(actorUserId, ct);
        return Ok(
            (await documents.DocumentEvidenceAsync(schoolId, enrollmentId, snapshotId, actorUserId, ct)).ToResponse()
        );
    }

    /// <summary>Evaluate the authoritative current dependency revision after source reconciliation.</summary>
    [
        HttpGet("enrollments/{enrollmentId:guid}/revision", Name = "getDocumentEvidenceRevision"),
        Authorize(Policy = AuthorizationPolicies.DocumentsRead)
    ]
    public async Task<ActionResult<DocumentRevisionResponse>> Revision(
        Guid enrollmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(new DocumentRevisionResponse(await documents.DocumentRevisionAsync(schoolId, enrollmentId, ct)));
    }

    /// <summary>Commit an idempotent Ready decision under the same local lock as evidence corrections.</summary>
    [
        HttpPost("decisions/{operationId:guid}", Name = "decideDocumentRelease"),
        Authorize(Policy = AuthorizationPolicies.DocumentsDecide)
    ]
    public async Task<ActionResult<DocumentReleaseResponse>> Decide(
        Guid operationId,
        DocumentReleaseRequest request,
        CancellationToken ct
    )
    {
        await users.RequireActiveAsync(request.ActorUserId, ct);
        return Ok((await documentReleases.DecideDocumentAsync(operationId, request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Recover the historical outcome of a decision after a lost response.</summary>
    [
        HttpGet("decisions/{operationId:guid}", Name = "getDocumentReleaseDecision"),
        Authorize(Policy = AuthorizationPolicies.DocumentsDecide)
    ]
    public async Task<ActionResult<DocumentReleaseResponse>> Decision(
        Guid operationId,
        Guid schoolId,
        Guid actorUserId,
        CancellationToken ct
    )
    {
        await users.RequireActiveAsync(actorUserId, ct);
        var result = await documentReleases.DocumentDecisionAsync(schoolId, operationId, actorUserId, ct);
        return result is null ? NotFound() : Ok(result.ToResponse());
    }
}
