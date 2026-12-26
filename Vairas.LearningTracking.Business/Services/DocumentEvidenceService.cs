namespace Vairas.LearningTracking.Business.Services;

public sealed class DocumentEvidenceService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    ILessonSourceRepository sourceRepository,
    IPracticalRecordRepository practicalRepository,
    ITheoryRecordRepository theoryRepository,
    IAssessmentRepository assessmentRepository,
    ITrainingEvidenceRepository evidenceRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    ITrainingEvidenceReader evidenceReader,
    TimeProvider clock
) : IDocumentEvidenceService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private async Task<LearningAuthority> DocumentAuthority(
        Guid school,
        Guid enrollment,
        Guid actor,
        CancellationToken ct,
        bool admin = true,
        Guid? teacher = null
    )
    {
        InputRules.RequireId(actor);
        var authority = await owners.AuthorityAsync(school, actor, enrollment, teacher, null, ct);
        if (
            authority.SchoolId != school
            || authority.ActorUserId != actor
            || authority.EnrollmentId != enrollment
            || authority.ValidUntil <= Now
            || (
                admin
                    ? !authority.Administrator
                    : !authority.Administrator && !authority.Self && !authority.AssignedTeacher
            )
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        return authority;
    }

    public async Task<DocumentEvidencePayload> DocumentEvidenceAsync(
        Guid school,
        Guid enrollment,
        Guid snapshotId,
        Guid actor,
        CancellationToken ct
    )
    {
        await DocumentAuthority(school, enrollment, actor, ct);
        await lessonSources.RefreshAsync(school, enrollment, LearningActor.System(Guid.NewGuid().ToString("D")), ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var snapshot = await evidenceRepository.FindSnapshotAsync(snapshotId, ct).RequiredAsync();
        if (snapshot.EnrollmentId != enrollment)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var credit = await creditCalculator.CalculateAsync(enrollment, ct);
        var rows = new List<DocumentEvidenceRow>();
        foreach (var item in (await evidenceRepository.ListItemsAsync(snapshotId, enrollment, ct)).OrderBy(x => x.Id))
        {
            if (item.PracticalRecordVersionId is Guid practical)
            {
                var v = await practicalRepository.FindVersionAsync(practical, ct).RequiredAsync();
                var source = await sourceRepository.FindSnapshotAsync(v.SourceSnapshotId, ct).RequiredAsync();
                var links = await practicalRepository.ListTopicsAsync(v.Id, ct);
                var topicIds = links.Select(x => x.TopicId).ToArray();
                var topics = (await programRepository.ListTopicsByIdsAsync(topicIds, ct))
                    .OrderBy(x => x.TopicKey)
                    .Select(x => x.TopicKey)
                    .ToArray();
                var confirmations = (await practicalRepository.ListResponsesOfVersionAsync(v.Id, ct))
                    .Where(x => x.Sequence <= item.RecordResponseSequence)
                    .OrderBy(x => x.Sequence)
                    .Select(x => $"{x.ActorRole}:{x.Response}:{x.ActorId:D}:{x.RespondedAt:O}")
                    .ToArray();
                rows.Add(
                    new(
                        "Practical",
                        item.Id,
                        item.LessonId,
                        item.ObservedState,
                        item.CreditedMinutesAtSnapshot ?? 0,
                        source.ActualStart,
                        source.ActualEnd,
                        v.DistanceKm,
                        topics,
                        confirmations,
                        null,
                        null,
                        null,
                        v.Id,
                        source.Id
                    )
                );
            }
            else if (item.TheoryAttendanceId is Guid theory)
            {
                var attendance = await theoryRepository.FindAttendanceAsync(theory, ct).RequiredAsync();
                if (attendance.EnrollmentId != enrollment)
                {
                    throw new ServiceUnavailableException(FailureReasons.EvidenceOwnerMismatch);
                }

                var v = await theoryRepository.FindVersionAsync(attendance.RecordVersionId, ct).RequiredAsync();
                var source = await sourceRepository.FindSnapshotAsync(v.SourceSnapshotId, ct).RequiredAsync();
                rows.Add(
                    new(
                        "Theory",
                        item.Id,
                        item.LessonId,
                        item.ObservedState,
                        item.CreditedMinutesAtSnapshot ?? 0,
                        source.ActualStart,
                        source.ActualEnd,
                        null,
                        [],
                        v.ConfirmedAt is not null && v.ConfirmedAt <= snapshot.PreparedAt
                            ? [$"Teacher:Confirm:{v.ConfirmedBy}:{v.ConfirmedAt:O}"]
                            : [],
                        null,
                        null,
                        null,
                        v.Id,
                        source.Id
                    )
                );
            }
            else if (item.ResultVersionId is Guid result)
            {
                var v = await assessmentRepository.FindResultVersionAsync(result, ct).RequiredAsync();
                rows.Add(
                    new(
                        "Assessment",
                        item.Id,
                        null,
                        item.ObservedState,
                        0,
                        null,
                        null,
                        null,
                        [],
                        [],
                        v.Outcome.ToString(),
                        v.Mark,
                        v.AssessedAt,
                        v.Id
                    )
                );
            }
        }
        var checks = (await evidenceRepository.ListChecksAsync(snapshotId, ct))
            .OrderBy(x => x.CheckCode)
            .ThenBy(x => x.FieldCode)
            .Select(x => new DocumentEvidenceCheck(x.CheckCode, x.FieldCode, x.Outcome.ToString(), x.Explanation))
            .ToArray();
        var current = await evidenceReader.CurrentAsync(snapshot, ct);
        var rules = (await programRepository.ListRuleSourcesAsync(snapshot.ProgramVersionId, ct))
            .OrderBy(x => x.RuleCode)
            .Select(x => new DocumentEvidenceRuleSource(
                x.RuleCode,
                x.SourceUri,
                x.SourceEdition,
                x.Applicability,
                x.VerifiedBy,
                x.VerifiedAt
            ))
            .ToArray();
        return new(
            school,
            enrollment,
            snapshotId,
            snapshot.Kind == EvidenceKind.Journal ? "PracticalJournal" : "CompletionReport",
            snapshot.DependencyRevision,
            credit.Training.DependencyRevision,
            snapshot.Status.ToString(),
            current.Current,
            credit.SourcesVerified,
            $"evidence-{snapshot.Id:D}-{snapshot.DependencyRevision}",
            "learning-document-evidence-v1",
            snapshot.PreparedAt,
            rows.OrderBy(x => x.ActualStart ?? x.AssessedAt ?? DateTimeOffset.MaxValue).ThenBy(x => x.ItemId).ToArray(),
            checks,
            snapshot.ProgramVersionId,
            snapshot.ChecklistVersionId,
            rules,
            // AC-040: the report names who prepared it and the confirmed training it is based on.
            snapshot.PreparedBy,
            credit.TheoryMinutes,
            credit.PracticalMinutes
        );
    }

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

        var authority = await DocumentAuthority(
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

        await DocumentAuthority(school, d.EnrollmentId, actor, ct);
        return ReleaseDto(d);
    }

    private static DocumentReleaseResponse ReleaseDto(DocumentReleaseDecision d) =>
        new(d.Id, d.Status, d.EvaluatedRevision, d.DecidedAt, d.Reason);

    public async Task<long> DocumentRevisionAsync(Guid school, Guid enrollment, CancellationToken ct)
    {
        await admission.AuthorizeInternalAsync(school, enrollment, ct);
        if (
            !await lessonSources.RefreshAsync(
                school,
                enrollment,
                LearningActor.System(Guid.NewGuid().ToString("D")),
                ct
            )
        )
        {
            throw new ServiceUnavailableException(FailureReasons.SourceUnavailable);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return (await trainingRepository.FindAsync(enrollment, ct).RequiredAsync()).DependencyRevision;
    }
}
