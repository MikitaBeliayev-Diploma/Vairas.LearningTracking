namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingEvidenceService(
    IUnitOfWork unitOfWork,
    ITrainingEvidenceRepository evidenceRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    ITrainingEvidenceReader evidenceReader,
    TimeProvider clock
) : ITrainingEvidenceService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandOutcome<TrainingEvidenceDto>> PrepareEvidenceAsync(
        Guid school,
        Guid enrollment,
        PrepareEvidenceCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (!Enum.IsDefined(command.Kind))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireAdministrator();
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "PrepareEvidence",
            enrollment,
            command,
            actor,
            authority,
            async () =>
            {
                var c = await creditCalculator.CalculateAsync(enrollment, ct);
                var snapshot = new TrainingEvidenceSnapshot
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    EnrollmentId = enrollment,
                    ProgramVersionId = c.Version.Id,
                    Kind = command.Kind,
                    ChecklistVersionId = c.Policy?.VersionId,
                    DependencyRevision = c.Training.DependencyRevision,
                    PreparedBy = actor.UserId,
                    PreparedAt = Now,
                    SourceVerifiedAt = c.SourcesVerified ? Now : null,
                };
                var basis = await evidenceReader.BuildBasisAsync(c, snapshot.Id, command.Kind, ct);
                if (
                    command.Kind == EvidenceKind.CompletionReport
                    && authority.EnrollmentStatus is not ("Active" or "Completed")
                )
                {
                    basis.Checks = basis
                        .Checks.Append(
                            new TrainingEvidenceCheck
                            {
                                Id = Guid.NewGuid(),
                                SchoolId = school,
                                SnapshotId = snapshot.Id,
                                EnrollmentId = enrollment,
                                CheckCode = "ENROLLMENT_STATUS",
                                FieldCode = "*",
                                CheckScope = CheckScope.Snapshot,
                                Outcome = CheckOutcome.Unsatisfied,
                                Explanation = "Enrollment is not eligible for a current completion report.",
                            }
                        )
                        .ToArray();
                }

                snapshot.Status = basis.Checks.All(x => x.Outcome == CheckOutcome.Satisfied)
                    ? EvidenceStatus.Ready
                    : EvidenceStatus.Incomplete;
                evidenceRepository.Add(snapshot);
                foreach (var item in basis.Items)
                {
                    evidenceRepository.Add(item);
                }

                foreach (var check in basis.Checks)
                {
                    evidenceRepository.Add(check);
                }

                return TrainingEvidenceMappings.ToDto(snapshot, basis.Checks, true);
            },
            ct
        );
    }

    public async Task<TrainingEvidenceDto> EvidenceAsync(
        Guid school,
        Guid snapshotId,
        LearningActor actor,
        CancellationToken ct
    )
    {
        TrainingEvidenceSnapshot snapshot;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            snapshot = await evidenceRepository.FindSnapshotAsync(snapshotId, ct).RequiredAsync();
        }

        var authority = await admission.AuthorizeAsync(school, actor, snapshot.EnrollmentId, ct);
        authority.RequireAdministrator();
        await lessonSources.RefreshAsync(school, snapshot.EnrollmentId, actor, ct);
        admission.Admit(actor);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var result = await evidenceReader.CurrentAsync(
            await evidenceRepository.FindSnapshotAsync(snapshotId, ct).RequiredAsync(),
            ct
        );
        return
            result.Kind == EvidenceKind.CompletionReport && authority.EnrollmentStatus is not ("Active" or "Completed")
            ? result with
            {
                Current = false,
            }
            : result;
    }

    public async Task<CommandOutcome<ReportingDeclarationDto>> DeclareAsync(
        Guid school,
        Guid enrollment,
        DeclareReportingCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(command.SnapshotId);
        InputRules.RequireText(command.Statement, 2000);
        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireAdministrator();
        if (authority.EnrollmentStatus is not ("Active" or "Completed"))
        {
            throw new UnprocessableEntityException(FailureReasons.EnrollmentNotCompletable);
        }

        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "DeclareManualReporting",
            enrollment,
            command,
            actor,
            authority,
            async () =>
            {
                var snapshot = await evidenceRepository.FindSnapshotAsync(command.SnapshotId, ct).RequiredAsync();
                if (
                    snapshot.EnrollmentId != enrollment
                    || snapshot.Kind != EvidenceKind.CompletionReport
                    || snapshot.Status != EvidenceStatus.Ready
                    || !(await evidenceReader.CurrentAsync(snapshot, ct)).Current
                )
                {
                    throw new UnprocessableEntityException(FailureReasons.CurrentReadyCompletionReportRequired);
                }

                // AC-080: only a report an administrator reviewed can be declared as reported.
                if (!await evidenceRepository.IsPublicationAcceptedAsync(snapshot.Id, ct))
                {
                    throw new UnprocessableEntityException(FailureReasons.PublishedCompletionReportRequired);
                }

                var declaration = new ReportingDeclaration
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    SnapshotId = snapshot.Id,
                    ActorId = actor.UserId,
                    DeclaredAt = Now,
                    Statement = command.Statement,
                    CommandId = operation,
                };
                evidenceRepository.Add(declaration);
                return new ReportingDeclarationDto(declaration.Id, snapshot.Id, declaration.DeclaredAt);
            },
            ct
        );
    }

    /// <summary>Administrator-only history of manual reporting declarations for one enrollment, newest first.</summary>
    public async Task<ReportingDeclarationDetailDto[]> DeclarationsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireAdministrator();
        admission.Admit(actor);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var snapshots = (await evidenceRepository.ListCompletionReportsAsync(enrollment, ct))
            .Select(x => x.Id)
            .ToHashSet();
        var declarations = await evidenceRepository.ListDeclarationsAsync(snapshots, ct);
        return declarations
            .OrderByDescending(x => x.DeclaredAt)
            .ThenBy(x => x.Id)
            .Select(x => new ReportingDeclarationDetailDto(x.Id, x.SnapshotId, x.ActorId, x.DeclaredAt, x.Statement))
            .ToArray();
    }

    public async Task<ConfirmedPracticalRecordsDto> ConfirmedAsync(Guid school, Guid enrollment, CancellationToken ct)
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
        var c = await creditCalculator.CalculateAsync(enrollment, ct);
        if (!c.SourcesVerified)
        {
            throw new ServiceUnavailableException(FailureReasons.CurrentEvidenceUnavailable);
        }

        return new(
            enrollment,
            $"training-{c.Training.DependencyRevision}",
            c.Practical.Where(x => x.Eligible)
                .Select(x => new ConfirmedPracticalRecordDto(
                    x.Record.Id,
                    x.Record.Revision,
                    x.Version.TrainingMinutes!.Value
                ))
                .ToArray()
        );
    }

    public async Task<TrainingEvidenceDto> CompletionAsync(Guid school, Guid enrollment, CancellationToken ct)
    {
        var authority = await admission.AuthorizeInternalAsync(school, enrollment, ct);
        await lessonSources.RefreshAsync(school, enrollment, LearningActor.System(Guid.NewGuid().ToString("D")), ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var latest = (await evidenceRepository.ListCompletionReportsAsync(enrollment, ct)).MaxBy(x => x.PreparedAt)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        var result = await evidenceReader.CurrentAsync(latest, ct);
        return authority.EnrollmentStatus is "Active" or "Completed" ? result : result with { Current = false };
    }
}
