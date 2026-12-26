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
            async () =>
            {
                var root = await programRepository.FindAsync(program, ct).RequiredAsync();
                if (root.Revision != command.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                TrainingProgramVersion v;
                if (versionId is Guid existing)
                {
                    v = await programRepository.FindVersionAsync(existing, ct).RequiredAsync();
                    if (v.ProgramId != program || v.Status != ProgramStatus.Draft)
                    {
                        throw new ConflictException(FailureReasons.PublishedCurriculumImmutable);
                    }

                    await programRepository.RemoveCurriculumAsync(existing, ct);
                    await unitOfWork.SaveChangesAsync(ct);
                }
                else
                {
                    var prior = await programRepository.ListVersionsAsync(program, ct);
                    v = new TrainingProgramVersion
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = command.SchoolId,
                        ProgramId = program,
                        Version = prior.Count == 0 ? 1 : prior.Max(x => x.Version) + 1,
                        CreatedBy = actor.UserId,
                        CreatedAt = Now,
                    };
                    programRepository.Add(v);
                }
                v.PathwayCode = command.PathwayCode;
                v.RequiredTheoryMinutes = command.RequiredTheoryMinutes;
                v.RequiredPracticalMinutes = command.RequiredPracticalMinutes;
                v.TheoryMinutesPerUnit = command.TheoryMinutesPerUnit;
                v.PracticalMinutesPerUnit = command.PracticalMinutesPerUnit;
                v.EffectiveFrom = command.EffectiveFrom;
                v.EffectiveTo = command.EffectiveTo;
                v.JournalChecklistVersionId = command.ChecklistVersionId;
                v.LegalBasisVerified = command.Sources.Length > 0 && command.Sources.All(x => x.Verified);
                // The SQL-owned deferred FK graph is not an EF navigation graph. Persist the Draft parent before its immediate immutability guards inspect children.
                await unitOfWork.SaveChangesAsync(ct);
                foreach (var t in command.Topics)
                {
                    programRepository.Add(
                        new TrainingTopic
                        {
                            Id = t.TopicId,
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            TopicKey = t.Key,
                            Name = t.Name,
                            Description = t.Description,
                        }
                    );
                }

                foreach (var x in command.Sources)
                {
                    programRepository.Add(
                        new ProgramRuleSource
                        {
                            Id = x.SourceId,
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            RuleCode = x.RuleCode,
                            SourceUri = x.SourceUri,
                            SourceEdition = x.Edition,
                            Applicability = x.Applicability,
                            UnitDescription = x.UnitDescription,
                            EffectiveFrom = x.EffectiveFrom,
                            EffectiveTo = x.EffectiveTo,
                            VerifiedBy = x.Verified ? actor.UserId : null,
                            VerifiedAt = x.Verified ? Now : null,
                        }
                    );
                }

                foreach (var d in command.Assessments)
                {
                    var stable = await programRepository.FindDefinitionAsync(d.DefinitionId, ct);
                    if (stable is null)
                    {
                        // The code names the assessment inside its programme, whichever version it appears in.
                        if (await programRepository.FindDefinitionByCodeAsync(program, d.Code, ct) is not null)
                        {
                            throw new ConflictException(FailureReasons.AssessmentCodeTaken);
                        }

                        programRepository.Add(
                            new AssessmentDefinition
                            {
                                Id = d.DefinitionId,
                                SchoolId = v.SchoolId,
                                ProgramId = program,
                                Code = d.Code,
                            }
                        );
                    }
                    else if (stable.ProgramId != program || stable.Code != d.Code)
                    {
                        throw new ConflictException(FailureReasons.AssessmentIdentityMismatch);
                    }

                    programRepository.Add(
                        new AssessmentDefinitionVersion
                        {
                            Id = d.DefinitionVersionId,
                            SchoolId = v.SchoolId,
                            ProgramId = program,
                            ProgramVersionId = v.Id,
                            DefinitionId = d.DefinitionId,
                            Name = d.Name,
                            TrainingKind = d.TrainingKind,
                            Stage = d.Stage,
                            MinimumMark = d.MinimumMark,
                            MaximumMark = d.MaximumMark,
                            PassingMark = d.PassingMark,
                            RequiredForCompletion = d.RequiredForCompletion,
                        }
                    );
                    foreach (var topic in d.TopicIds)
                    {
                        programRepository.Add(
                            new AssessmentTopic
                            {
                                Id = Guid.NewGuid(),
                                SchoolId = v.SchoolId,
                                ProgramVersionId = v.Id,
                                DefinitionVersionId = d.DefinitionVersionId,
                                TopicId = topic,
                            }
                        );
                    }

                    foreach (var r in d.Requirements)
                    {
                        programRepository.Add(
                            new AdmissionRequirement
                            {
                                Id = r.RequirementId,
                                SchoolId = v.SchoolId,
                                ProgramVersionId = v.Id,
                                DefinitionVersionId = d.DefinitionVersionId,
                                Code = r.Code,
                                Kind = r.Kind,
                                MinimumMinutes = r.MinimumMinutes,
                                MinimumMark = r.MinimumMark,
                                PrerequisiteDefinitionVersionId = r.PrerequisiteDefinitionVersionId,
                            }
                        );
                    }
                }
                foreach (var p in command.PlanningPolicies)
                {
                    programRepository.Add(
                        new LessonPlanningPolicy
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            Kind = p.Kind,
                            LessonMinutes = p.LessonMinutes,
                            AllowShortFinalLesson = p.AllowShortFinalLesson,
                            MinimumFinalLessonMinutes = p.MinimumFinalLessonMinutes,
                        }
                    );
                }

                root.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await programVersionReader.ReadAsync(root, v, ct);
            },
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
            async () =>
            {
                var v = await programRepository.FindVersionAsync(version, ct).RequiredAsync();
                var p = await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync();
                if (p.Revision != command.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                if (action == "publish")
                {
                    if (v.Status != ProgramStatus.Draft)
                    {
                        throw new ConflictException(FailureReasons.NotDraft);
                    }

                    LearningRules.Curriculum(
                        v,
                        await programRepository.ListDefinitionVersionsAsync(version, ct),
                        await programRepository.ListRequirementsAsync(version, ct),
                        await programRepository.ListRuleSourcesAsync(version, ct),
                        await programRepository.ListPlanningPoliciesAsync(version, ct),
                        Today
                    );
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

                    v.Status = ProgramStatus.Published;
                    v.PublishedBy = actor.UserId;
                    v.PublishedAt = Now;
                }
                else
                {
                    InputRules.RequireText(command.Reason);
                    if (v.Status != ProgramStatus.Published)
                    {
                        throw new ConflictException(FailureReasons.NotPublished);
                    }

                    v.Status = ProgramStatus.Retired;
                    v.RetiredAt = LearningTime.NotBefore(Now, v.PublishedAt);
                }
                p.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await programVersionReader.ReadAsync(p, v, ct);
            },
            ct
        );
    }
}
