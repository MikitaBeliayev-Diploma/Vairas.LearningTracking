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

    public async Task<DocumentReleaseDto> DecideDocumentAsync(
        Guid operation,
        DecideDocumentReleaseCommand command,
        CancellationToken ct
    )
    {
        InputRules.RequireId(operation);
        InputRules.RequireId(command.DocumentVersionId);
        InputRules.RequireId(command.SnapshotId);
        if (
            command.Purpose
                is not (DocumentPurposes.Publication or DocumentPurposes.CurrentUse or DocumentPurposes.Withdrawal)
            || command.Kind is not ("PracticalJournal" or "CompletionReport")
            || command.ArtifactDigest.Length != 64
            || command.ArtifactDigest.Any(c => !Uri.IsHexDigit(c))
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeDocumentAsync(
            command.SchoolId,
            command.EnrollmentId,
            command.ActorUserId,
            ct,
            command.Purpose is DocumentPurposes.Publication or DocumentPurposes.Withdrawal,
            command.TeacherId
        );
        var withdrawal = command.Purpose == DocumentPurposes.Withdrawal;
        // A withdrawal does not depend on the evidence, so it is recorded even while Scheduling cannot be read.
        if (!withdrawal)
        {
            await lessonSources.RefreshAsync(
                command.SchoolId,
                command.EnrollmentId,
                LearningActor.System(operation.ToString("D")),
                ct
            );
        }

        var fingerprint = Wire.Hash(Wire.Save(command));
        // OpenAsync(write:true) uses the same school advisory lock as corrections and dependency changes.
        await using var transaction = await unitOfWork.BeginTransactionAsync(command.SchoolId, true, ct);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var prior = await evidenceRepository.FindReleaseDecisionAsync(operation, ct);
        if (prior is not null)
        {
            if (prior.Fingerprint != fingerprint || prior.ActorId != command.ActorUserId)
            {
                throw new ConflictException(FailureReasons.IdempotencyKeyReused);
            }

            return prior.ToDto();
        }
        var snapshot = await evidenceRepository.FindSnapshotAsync(command.SnapshotId, ct).RequiredAsync();
        if (snapshot.EnrollmentId != command.EnrollmentId)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var training = await trainingRepository.FindAsync(command.EnrollmentId, ct).RequiredAsync();
        var accepted =
            withdrawal
            || snapshot.Status == EvidenceStatus.Ready
                && (await evidenceReader.CurrentAsync(snapshot, ct)).Current
                && training.DependencyRevision == command.ExpectedDependencyRevision
                && snapshot.DependencyRevision == command.ExpectedDependencyRevision
                && (snapshot.Kind == EvidenceKind.Journal ? "PracticalJournal" : "CompletionReport") == command.Kind
                && (command.Kind != "CompletionReport" || authority.EnrollmentStatus is "Active" or "Completed");
        var d = new DocumentReleaseDecision
        {
            Id = operation,
            SchoolId = command.SchoolId,
            EnrollmentId = command.EnrollmentId,
            ActorId = command.ActorUserId,
            SnapshotId = snapshot.Id,
            Purpose = command.Purpose,
            Fingerprint = fingerprint,
            Status = accepted ? "Accepted" : "Rejected",
            EvaluatedRevision = training.DependencyRevision,
            DecidedAt = Now,
            Reason =
                withdrawal ? "Withdrawn by an administrator."
                : accepted ? "Ready at this owner decision instant."
                : "Exact current Ready evidence is required.",
        };
        evidenceRepository.Add(d);
        await transaction.CommitAsync(ct);
        return d.ToDto();
    }

    public async Task<DocumentReleaseDto?> DocumentDecisionAsync(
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
        return d.ToDto();
    }
}
