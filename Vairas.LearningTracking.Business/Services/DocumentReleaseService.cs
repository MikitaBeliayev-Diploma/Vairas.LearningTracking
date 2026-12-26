namespace Vairas.LearningTracking.Business.Services;

public sealed class DocumentReleaseService(
    IUnitOfWork unitOfWork,
    IStudentTrainingRepository trainingRepository,
    ITrainingEvidenceRepository evidenceRepository,
    ILearningAdmission admission,
    ILessonSourceService lessonSources,
    ITrainingEvidenceReader evidenceReader,
    TimeProvider clock
) : IDocumentReleaseService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<DocumentReleaseResponse> DecideDocumentAsync(
        Guid operation,
        DocumentReleaseRequest request,
        CancellationToken ct
    )
    {
        InputRules.RequireId(operation);
        InputRules.RequireId(request.DocumentVersionId);
        InputRules.RequireId(request.SnapshotId);
        if (
            request.Purpose is not ("Publication" or "CurrentUse")
            || request.Kind is not ("PracticalJournal" or "CompletionReport")
            || request.ArtifactDigest.Length != 64
            || request.ArtifactDigest.Any(c => !Uri.IsHexDigit(c))
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeDocumentAsync(
            request.SchoolId,
            request.EnrollmentId,
            request.ActorUserId,
            ct,
            request.Purpose == "Publication",
            request.TeacherId
        );
        await lessonSources.RefreshAsync(
            request.SchoolId,
            request.EnrollmentId,
            LearningActor.System(operation.ToString("D")),
            ct
        );
        var fingerprint = Wire.Hash(Wire.Save(request));
        // OpenAsync(write:true) uses the same school advisory lock as corrections and dependency changes.
        await using var transaction = await unitOfWork.BeginTransactionAsync(request.SchoolId, true, ct);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var prior = await evidenceRepository.FindReleaseDecisionAsync(operation, ct);
        if (prior is not null)
        {
            if (prior.Fingerprint != fingerprint || prior.ActorId != request.ActorUserId)
            {
                throw new ConflictException(FailureReasons.IdempotencyKeyReused);
            }

            return ReleaseDto(prior);
        }
        var snapshot = await evidenceRepository.FindSnapshotAsync(request.SnapshotId, ct).RequiredAsync();
        if (snapshot.EnrollmentId != request.EnrollmentId)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var current = await evidenceReader.CurrentAsync(snapshot, ct);
        var training = await trainingRepository.FindAsync(request.EnrollmentId, ct).RequiredAsync();
        var accepted =
            snapshot.Status == EvidenceStatus.Ready
            && current.Current
            && training.DependencyRevision == request.ExpectedDependencyRevision
            && snapshot.DependencyRevision == request.ExpectedDependencyRevision
            && (snapshot.Kind == EvidenceKind.Journal ? "PracticalJournal" : "CompletionReport") == request.Kind
            && (request.Kind != "CompletionReport" || authority.EnrollmentStatus is "Active" or "Completed");
        var d = new DocumentReleaseDecision
        {
            Id = operation,
            SchoolId = request.SchoolId,
            EnrollmentId = request.EnrollmentId,
            ActorId = request.ActorUserId,
            Fingerprint = fingerprint,
            Status = accepted ? "Accepted" : "Rejected",
            EvaluatedRevision = training.DependencyRevision,
            DecidedAt = Now,
            Reason = accepted ? "Ready at this owner decision instant." : "Exact current Ready evidence is required.",
        };
        evidenceRepository.Add(d);
        await transaction.CommitAsync(ct);
        return ReleaseDto(d);
    }

    public async Task<DocumentReleaseResponse?> DocumentDecisionAsync(
        Guid school,
        Guid operation,
        Guid actor,
        CancellationToken ct
    )
    {
        DocumentReleaseDecision? d;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            d = await evidenceRepository.FindReleaseDecisionAsync(operation, ct);
        }

        // A decision asked for by someone else is answered as if there were none.
        if (d is null || d.ActorId != actor)
        {
            return null;
        }

        await admission.AuthorizeDocumentAsync(school, d.EnrollmentId, actor, ct);
        return ReleaseDto(d);
    }

    private static DocumentReleaseResponse ReleaseDto(DocumentReleaseDecision d) =>
        new(d.Id, d.Status, d.EvaluatedRevision, d.DecidedAt, d.Reason);
}
