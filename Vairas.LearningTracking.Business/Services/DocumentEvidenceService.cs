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
    ILearningAdmission admission,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    ITrainingEvidenceReader evidenceReader
) : IDocumentEvidenceService
{
    public async Task<DocumentEvidenceDto> DocumentEvidenceAsync(
        Guid school,
        Guid enrollment,
        Guid snapshotId,
        Guid actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeDocumentAsync(school, enrollment, actor, ct);
        await lessonSources.RefreshAsync(school, enrollment, LearningActor.System(Guid.NewGuid().ToString("D")), ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var snapshot = await evidenceRepository.FindSnapshotAsync(snapshotId, ct).RequiredAsync();
        if (snapshot.EnrollmentId != enrollment)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var credit = await creditCalculator.CalculateAsync(enrollment, ct);
        var rows = new List<DocumentEvidenceRowDto>();
        foreach (var item in (await evidenceRepository.ListItemsAsync(snapshotId, enrollment, ct)).OrderBy(x => x.Id))
        {
            if (await RowOfAsync(item, snapshot, ct) is { } row)
            {
                rows.Add(row);
            }
        }

        var checks = (await evidenceRepository.ListChecksAsync(snapshotId, ct))
            .OrderBy(x => x.CheckCode)
            .ThenBy(x => x.FieldCode)
            .Select(x => new DocumentEvidenceCheckDto(x.CheckCode, x.FieldCode, x.Outcome.ToString(), x.Explanation))
            .ToArray();
        var current = await evidenceReader.CurrentAsync(snapshot, ct);
        var rules = (await programRepository.ListRuleSourcesAsync(snapshot.ProgramVersionId, ct))
            .OrderBy(x => x.RuleCode)
            .Select(x => new DocumentEvidenceRuleSourceDto(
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

    /// <summary>One row of the document for a lesson record or an assessment result the snapshot observed.</summary>
    private async Task<DocumentEvidenceRowDto?> RowOfAsync(
        TrainingEvidenceItem item,
        TrainingEvidenceSnapshot snapshot,
        CancellationToken ct
    )
    {
        if (item.PracticalRecordVersionId is Guid practical)
        {
            return await PracticalRowAsync(item, practical, ct);
        }

        if (item.TheoryAttendanceId is Guid theory)
        {
            return await TheoryRowAsync(item, theory, snapshot, ct);
        }

        if (item.ResultVersionId is Guid result)
        {
            return await AssessmentRowAsync(item, result, ct);
        }

        return null;
    }

    /// <summary>The practical record as it stood at preparation: answers given later are left out.</summary>
    private async Task<DocumentEvidenceRowDto> PracticalRowAsync(
        TrainingEvidenceItem item,
        Guid versionId,
        CancellationToken ct
    )
    {
        var v = await practicalRepository.FindVersionAsync(versionId, ct).RequiredAsync();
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
        return new(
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
        );
    }

    private async Task<DocumentEvidenceRowDto> TheoryRowAsync(
        TrainingEvidenceItem item,
        Guid attendanceId,
        TrainingEvidenceSnapshot snapshot,
        CancellationToken ct
    )
    {
        var attendance = await theoryRepository.FindAttendanceAsync(attendanceId, ct).RequiredAsync();
        if (attendance.EnrollmentId != snapshot.EnrollmentId)
        {
            throw new ServiceUnavailableException(FailureReasons.EvidenceOwnerMismatch);
        }

        var v = await theoryRepository.FindVersionAsync(attendance.RecordVersionId, ct).RequiredAsync();
        var source = await sourceRepository.FindSnapshotAsync(v.SourceSnapshotId, ct).RequiredAsync();
        return new(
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
        );
    }

    private async Task<DocumentEvidenceRowDto> AssessmentRowAsync(
        TrainingEvidenceItem item,
        Guid resultVersionId,
        CancellationToken ct
    )
    {
        var v = await assessmentRepository.FindResultVersionAsync(resultVersionId, ct).RequiredAsync();
        return new(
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
        );
    }
}
