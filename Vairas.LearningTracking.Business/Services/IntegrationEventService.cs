namespace Vairas.LearningTracking.Business.Services;

public sealed class IntegrationEventService(
    IUnitOfWork unitOfWork,
    IStudentTrainingRepository trainingRepository,
    ISchoolStateRepository schoolStateRepository,
    IReadinessRepository readinessRepository,
    ILearningOwners owners,
    IReadinessWithdrawal readinessWithdrawal,
    ILessonSourceService lessonSources,
    IInboxJournal inboxJournal,
    IApproverRevalidation approverRevalidation,
    TimeProvider clock
) : IIntegrationEventService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private static readonly string[] SchedulingEvents =
    [
        IncomingEventTypes.LessonCompleted,
        IncomingEventTypes.LessonParticipantsChanged,
    ];

    private static readonly string[] SchoolEvents =
    [
        IncomingEventTypes.StudentEnrollmentStarted,
        IncomingEventTypes.StudentEnrollmentCompleted,
        IncomingEventTypes.StudentEnrollmentEnded,
        IncomingEventTypes.SchoolLearningAuthorityChanged,
    ];

    private static void ValidateMessage(IntegrationMessage message)
    {
        if (
            message.EventId == Guid.Empty
            || message.SchoolId == Guid.Empty
            || message.AggregateId == Guid.Empty
            || message.AggregateVersion < 1
            || message.EventVersion != 1
            || message.OccurredAt == default
            || string.IsNullOrWhiteSpace(message.CorrelationId)
            || !(
                message.Producer == EventProducers.Scheduling && SchedulingEvents.Contains(message.EventType)
                || message.Producer == EventProducers.School && SchoolEvents.Contains(message.EventType)
            )
        )
        {
            throw new BadRequestException(FailureReasons.InvalidIntegrationMessage);
        }
    }

    public async Task ConsumeAsync(IntegrationMessage message, CancellationToken ct)
    {
        ValidateMessage(message);
        await using (await unitOfWork.BeginTransactionAsync(message.SchoolId, false, ct))
        {
            if (await inboxJournal.ReceivedAsync(message, ct))
            {
                return;
            }
        }
        var actor = LearningActor.System(message.CorrelationId);
        if (message.Producer == EventProducers.Scheduling)
        {
            var source = await owners.SourceAsync(message.SchoolId, message.AggregateId, ct);
            if (source.LessonRevision < message.AggregateVersion)
            {
                throw new ServiceUnavailableException(FailureReasons.OwnerRevisionNotVisible);
            }

            await lessonSources.ReconcileAsync(
                message.SchoolId,
                message.AggregateId,
                source,
                actor,
                ct,
                message.EventId,
                message
            );
        }
        else if (message.EventType == IncomingEventTypes.SchoolLearningAuthorityChanged)
        {
            var authority = await owners.AuthorityAsync(message.SchoolId, Guid.Empty, null, null, null, ct);
            if (
                authority.SchoolId != message.SchoolId
                || authority.SchoolRevision < message.AggregateVersion
                || authority.ValidUntil <= Now
            )
            {
                throw new ServiceUnavailableException(FailureReasons.InvalidSchoolRevision);
            }

            await RevalidateSchoolAuthority(message.SchoolId, actor, ct);
            await using var transaction = await unitOfWork.BeginTransactionAsync(message.SchoolId, true, ct);
            if (await inboxJournal.ReceivedAsync(message, ct))
            {
                return;
            }

            var state = await schoolStateRepository.FindSchoolStateAsync(message.SchoolId, ct);
            if (state is null)
            {
                schoolStateRepository.Add(
                    new SchoolSourceState
                    {
                        Id = message.SchoolId,
                        SchoolId = message.SchoolId,
                        Revision = authority.SchoolRevision,
                        LastVerifiedAt = Now,
                    }
                );
            }
            else
            {
                state.Observe(authority.SchoolRevision, Now);
            }
            inboxJournal.Accept(message);
            await transaction.CommitAsync(ct);
        }
        else
        {
            var authority = await owners.AuthorityAsync(
                message.SchoolId,
                Guid.Empty,
                message.AggregateId,
                null,
                null,
                ct
            );
            if (authority.EnrollmentRevision < message.AggregateVersion)
            {
                throw new ServiceUnavailableException(FailureReasons.OwnerRevisionNotVisible);
            }

            await ReconcileEnrollment(message.SchoolId, message.AggregateId, authority, actor, ct, message);
        }
    }

    /// <summary>
    /// A School authority change (membership, permission, group, branch or school status) carries no addressee, and most
    /// such changes concern nobody's training. Instead of withdrawing every approval of the school, each enrollment that
    /// still holds an approval is re-checked against School's current state: its own enrollment facts, then the authority
    /// of whoever approved it. Comparing state rather than counting revisions makes missed revisions and redelivery harmless.
    /// </summary>
    private async Task RevalidateSchoolAuthority(Guid school, LearningActor actor, CancellationToken ct)
    {
        Guid[] approved;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            approved = (await readinessRepository.ListStandingApprovalsAsync(ct))
                .Select(x => x.EnrollmentId)
                .Distinct()
                .Order()
                .ToArray();
        }

        foreach (var enrollment in approved)
        {
            try
            {
                var current = await owners.AuthorityAsync(school, Guid.Empty, enrollment, null, null, ct);
                await ReconcileEnrollment(school, enrollment, current, actor, ct);
            }
            catch (VairasBaseException e) when (e is ForbiddenException or NotFoundException)
            {
                // School no longer vouches for this enrollment (ended access, inactive school or branch): only its approvals go.
                await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    [enrollment],
                    actor,
                    "SCHOOL_AUTHORITY_CHANGED",
                    ct,
                    InvalidationScope.ProspectiveOnly
                );
                await transaction.CommitAsync(ct);
                continue;
            }
            await approverRevalidation.RevalidateAsync(school, enrollment, actor, ct);
        }
    }

    private async Task ReconcileEnrollment(
        Guid school,
        Guid enrollment,
        LearningAuthority authority,
        LearningActor actor,
        CancellationToken ct,
        IntegrationMessage? message = null
    )
    {
        if (
            authority.SchoolId != school
            || authority.EnrollmentId != enrollment
            || authority.StudentId is null
            || authority.ValidUntil <= Now
            || authority.EnrollmentRevision < 1
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidEnrollmentEvidence);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        if (message is not null && await inboxJournal.ReceivedAsync(message, ct))
        {
            return;
        }

        var source = await schoolStateRepository.FindEnrollmentStateAsync(enrollment, ct);
        if (source is null)
        {
            source = new EnrollmentSourceState { Id = enrollment, SchoolId = school };
            schoolStateRepository.Add(source);
        }
        if (authority.EnrollmentRevision >= source.Revision)
        {
            var changed =
                source.Revision > 0
                && (source.Revision != authority.EnrollmentRevision || source.Status != authority.EnrollmentStatus);
            source.Observe(authority.EnrollmentRevision, authority.EnrollmentStatus, Now);
            if (await trainingRepository.FindAsync(enrollment, ct) is null)
            {
                trainingRepository.Add(
                    new StudentTraining
                    {
                        Id = enrollment,
                        SchoolId = school,
                        StudentId = authority.StudentId.Value,
                        CategoryCode = authority.Category,
                        CreatedAt = Now,
                        DependencyRevision = 1,
                    }
                );
            }

            if (changed)
            {
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    [enrollment],
                    actor,
                    "ENROLLMENT_SOURCE_CHANGED",
                    ct,
                    InvalidationScope.ProspectiveOnly
                );
            }
        }
        if (message is not null)
        {
            inboxJournal.Accept(message);
        }

        await transaction.CommitAsync(ct);
    }

    public async Task ReconcileEnrollmentAsync(Guid school, Guid enrollment, CancellationToken ct)
    {
        var actor = LearningActor.System(Guid.NewGuid().ToString("D"));
        var authority = await owners.AuthorityAsync(school, Guid.Empty, enrollment, null, null, ct);
        await ReconcileEnrollment(school, enrollment, authority, actor, ct);
        // An event is given up after a few deliveries, so an outage of School can outlast it. The approver is checked
        // here as well.
        await approverRevalidation.RevalidateAsync(school, enrollment, actor, ct);
    }

    public async Task ReconcileLessonAsync(Guid school, Guid lesson, CancellationToken ct)
    {
        await lessonSources.FetchAsync(school, lesson, LearningActor.System(Guid.NewGuid().ToString("D")), ct);
    }
}
