namespace Vairas.LearningTracking.Business.Services;

public sealed class ProgramVersionService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IProgrammeReader programmeReader,
    IProgramVersionReader programVersionReader,
    TimeProvider clock
) : IProgramVersionService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private DateOnly Today => LearningTime.Today(clock);

    public async Task<CommandOutcome<ProgramVersionDto>> SaveVersionAsync(
        Guid program,
        Guid? versionId,
        SaveProgramVersionCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(program);
        ProgramVersionRules.Validate(command);
        var authority = await admission.AuthorizeAsync(command.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            command.SchoolId,
            operation,
            versionId is null ? "CreateProgramVersion" : "EditProgramDraft",
            versionId ?? program,
            command,
            actor,
            authority,
            () => SaveDraftAsync(program, versionId, command, actor, ct),
            ct
        );
    }

    public async Task<CommandOutcome<ProgramVersionDto>> LifecycleAsync(
        Guid school,
        Guid version,
        string action,
        ChangeProgramVersionStatusCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (action is not ("publish" or "retire"))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            action,
            version,
            command,
            actor,
            authority,
            () => ChangeStatusAsync(school, version, action, command, actor, ct),
            ct
        );
    }

    private async Task<ProgramVersionDto> SaveDraftAsync(
        Guid program,
        Guid? versionId,
        SaveProgramVersionCommand command,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var root = await programRepository.FindAsync(program, ct).RequiredAsync();
        if (root.Revision != command.ExpectedRevision)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        var v = versionId is Guid existing
            ? await EmptyDraftAsync(program, existing, ct)
            : await NewDraftAsync(program, command.SchoolId, actor, ct);
        v.Describe(
            command.PathwayCode,
            command.RequiredTheoryMinutes,
            command.RequiredPracticalMinutes,
            command.TheoryMinutesPerUnit,
            command.PracticalMinutesPerUnit,
            command.EffectiveFrom,
            command.EffectiveTo,
            command.ChecklistVersionId,
            legalBasisVerified: command.Sources.Length > 0 && command.Sources.All(x => x.Verified)
        );
        // The SQL-owned deferred FK graph is not an EF navigation graph. Persist the Draft parent before its immediate immutability guards inspect children.
        await unitOfWork.SaveChangesAsync(ct);
        await AddCurriculumAsync(v, command, actor, ct);
        root.MarkChanged();
        await unitOfWork.SaveChangesAsync(ct);
        return await programVersionReader.ReadAsync(root, v, ct);
    }

    /// <summary>Only a draft can be rewritten; its curriculum is removed and written again from the command.</summary>
    private async Task<TrainingProgramVersion> EmptyDraftAsync(Guid program, Guid versionId, CancellationToken ct)
    {
        var v = await programRepository.FindVersionAsync(versionId, ct).RequiredAsync();
        if (v.ProgramId != program || v.Status != ProgramStatus.Draft)
        {
            throw new ConflictException(FailureReasons.PublishedCurriculumImmutable);
        }

        await programRepository.RemoveCurriculumAsync(versionId, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return v;
    }

    private async Task<TrainingProgramVersion> NewDraftAsync(
        Guid program,
        Guid schoolId,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var prior = await programRepository.ListVersionsAsync(program, ct);
        var v = new TrainingProgramVersion
        {
            Id = Guid.NewGuid(),
            SchoolId = schoolId,
            ProgramId = program,
            Version = prior.Count == 0 ? 1 : prior.Max(x => x.Version) + 1,
            CreatedBy = actor.UserId,
            CreatedAt = Now,
        };
        programRepository.Add(v);
        return v;
    }

    private async Task AddCurriculumAsync(
        TrainingProgramVersion v,
        SaveProgramVersionCommand command,
        LearningActor actor,
        CancellationToken ct
    )
    {
        foreach (var topic in command.Topics)
        {
            programRepository.Add(CurriculumMappings.ToTopic(topic, v));
        }

        foreach (var source in command.Sources)
        {
            programRepository.Add(
                CurriculumMappings.ToRuleSource(
                    source,
                    v,
                    source.Verified ? actor.UserId : null,
                    source.Verified ? Now : null
                )
            );
        }

        foreach (var definition in command.Assessments)
        {
            await AddAssessmentAsync(v, definition, ct);
        }

        foreach (var policy in command.PlanningPolicies)
        {
            programRepository.Add(CurriculumMappings.ToPlanningPolicy(policy, v));
        }
    }

    private async Task AddAssessmentAsync(TrainingProgramVersion v, AssessmentDefinitionDto d, CancellationToken ct)
    {
        var stable = await programRepository.FindDefinitionAsync(d.DefinitionId, ct);
        if (stable is null)
        {
            // The code names the assessment inside its programme, whichever version it appears in.
            if (await programRepository.FindDefinitionByCodeAsync(v.ProgramId, d.Code, ct) is not null)
            {
                throw new ConflictException(FailureReasons.AssessmentCodeTaken);
            }

            programRepository.Add(CurriculumMappings.ToDefinition(d, v));
        }
        else if (stable.ProgramId != v.ProgramId || stable.Code != d.Code)
        {
            throw new ConflictException(FailureReasons.AssessmentIdentityMismatch);
        }

        programRepository.Add(CurriculumMappings.ToDefinitionVersion(d, v));
        foreach (var topic in d.TopicIds)
        {
            programRepository.Add(CurriculumMappings.ToAssessmentTopic(topic, d, v));
        }

        foreach (var requirement in d.Requirements)
        {
            programRepository.Add(CurriculumMappings.ToRequirement(requirement, d, v));
        }
    }

    private async Task<ProgramVersionDto> ChangeStatusAsync(
        Guid school,
        Guid version,
        string action,
        ChangeProgramVersionStatusCommand command,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var v = await programRepository.FindVersionAsync(version, ct).RequiredAsync();
        var p = await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync();
        if (p.Revision != command.ExpectedRevision)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        if (action == "publish")
        {
            await PublishAsync(school, p, v, actor, ct);
        }
        else
        {
            InputRules.RequireText(command.Reason);
            if (v.Status != ProgramStatus.Published)
            {
                throw new ConflictException(FailureReasons.NotPublished);
            }

            v.Retire(LearningTime.NotBefore(Now, v.PublishedAt));
        }

        p.MarkChanged();
        await unitOfWork.SaveChangesAsync(ct);
        return await programVersionReader.ReadAsync(p, v, ct);
    }

    private async Task PublishAsync(
        Guid school,
        TrainingProgram p,
        TrainingProgramVersion v,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (v.Status != ProgramStatus.Draft)
        {
            throw new ConflictException(FailureReasons.NotDraft);
        }

        LearningRules.Curriculum(
            v,
            await programRepository.ListDefinitionVersionsAsync(v.Id, ct),
            await programRepository.ListRequirementsAsync(v.Id, ct),
            await programRepository.ListRuleSourcesAsync(v.Id, ct),
            await programRepository.ListPlanningPoliciesAsync(v.Id, ct),
            Today
        );
        await AttestChecklistAsync(school, p, v, ct);
        await RequireFreePeriodAsync(p, v, ct);
        v.Publish(actor.UserId, Now);
    }

    /// <summary>The checklist a version is published with is recorded once; a later change of its content is refused.</summary>
    private async Task AttestChecklistAsync(
        Guid school,
        TrainingProgram p,
        TrainingProgramVersion v,
        CancellationToken ct
    )
    {
        var policy = programmeReader.FindPolicy(p, v)
            ?? throw new UnprocessableEntityException(FailureReasons.VerifiedChecklistRequired);
        var attestation = await programRepository.FindAttestationAsync(policy.VersionId, ct);
        var checksum = Wire.Hash(Wire.Save(policy));
        if (attestation is not null && attestation.Checksum != checksum)
        {
            throw new UnprocessableEntityException(FailureReasons.ChecklistVersionContentChanged);
        }

        if (attestation is null)
        {
            programRepository.Add(
                new PolicyAttestation
                {
                    Id = policy.VersionId,
                    SchoolId = school,
                    Checksum = checksum,
                    AttestedAt = Now,
                }
            );
        }
    }

    /// <summary>Two published versions of one category and pathway never apply on the same day.</summary>
    private async Task RequireFreePeriodAsync(TrainingProgram p, TrainingProgramVersion v, CancellationToken ct)
    {
        var programs = await programRepository.ListByCategoryAsync(p.CategoryCode, ct);
        var ids = programs.Select(x => x.Id).ToArray();
        var published = await programRepository.ListPublishedVersionsAsync(ids, v.PathwayCode, ct);
        if (
            published.Any(x =>
                (x.EffectiveTo is null || x.EffectiveTo >= v.EffectiveFrom)
                && (v.EffectiveTo is null || v.EffectiveTo >= x.EffectiveFrom)
            )
        )
        {
            throw new ConflictException(FailureReasons.PublishedPeriodOverlap);
        }
    }
}
