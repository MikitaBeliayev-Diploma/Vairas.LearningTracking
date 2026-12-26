using System.Text.Json;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Business;

public sealed partial class LearningService
{
    private static readonly string[] SchedulingEvents = ["LessonCompleted", "LessonParticipantsChanged"];
    private static readonly string[] SchoolEvents =
    [
        "StudentEnrollmentStarted",
        "StudentEnrollmentCompleted",
        "StudentEnrollmentEnded",
        "SchoolLearningAuthorityChanged",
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
                message.Producer == "scheduling" && SchedulingEvents.Contains(message.EventType)
                || message.Producer == "school" && SchoolEvents.Contains(message.EventType)
            )
        )
        {
            throw new BadRequestException(FailureReasons.InvalidIntegrationMessage);
        }
    }

    private static string MessageFingerprint(IntegrationMessage m) => Hash(Wire.Save(m with { CorrelationId = "" }));

    private static async Task<bool> Received(ILearningSession s, IntegrationMessage m, CancellationToken ct)
    {
        var prior = await s.FindAsync<InboxMessage>(x => x.Id == m.EventId, ct);
        if (prior is null)
        {
            return false;
        }

        if (prior.Fingerprint != MessageFingerprint(m))
        {
            throw new ConflictException(FailureReasons.EventIdReused);
        }

        return true;
    }

    private void Inbox(ILearningSession s, IntegrationMessage m) =>
        s.Add(
            new InboxMessage
            {
                Id = m.EventId,
                SchoolId = m.SchoolId,
                Producer = m.Producer,
                EventType = m.EventType,
                AggregateId = m.AggregateId,
                AggregateVersion = m.AggregateVersion,
                Fingerprint = MessageFingerprint(m),
                ProcessedAt = Now,
            }
        );

    public async Task ConsumeAsync(IntegrationMessage message, CancellationToken ct)
    {
        ValidateMessage(message);
        await using (var read = await store.OpenAsync(message.SchoolId, false, ct))
        {
            if (await Received(read, message, ct))
            {
                return;
            }
        }
        var actor = SystemActor(message.CorrelationId);
        if (message.Producer == "scheduling")
        {
            var source = await owners.SourceAsync(message.SchoolId, message.AggregateId, ct);
            if (source.LessonRevision < message.AggregateVersion)
            {
                throw new ServiceUnavailableException(FailureReasons.OwnerRevisionNotVisible);
            }

            await Reconcile(message.SchoolId, message.AggregateId, source, actor, ct, message.EventId, message);
        }
        else if (message.EventType == "SchoolLearningAuthorityChanged")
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
            await using var s = await store.OpenAsync(message.SchoolId, true, ct);
            if (await Received(s, message, ct))
            {
                return;
            }

            var state = await s.FindAsync<SchoolSourceState>(x => x.Id == message.SchoolId, ct);
            if (state is null)
            {
                s.Add(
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
                state.Revision = Math.Max(state.Revision, authority.SchoolRevision);
                state.LastVerifiedAt = Now;
            }
            Inbox(s, message);
            await s.CommitAsync(ct);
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
        await using (var read = await store.OpenAsync(school, false, ct))
        {
            approved = (
                await read.ListAsync<ReadinessDecision>(
                    x => x.Decision == Decision.Approved && x.InvalidatedAt == null,
                    ct
                )
            )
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
                await using var s = await store.OpenAsync(school, true, ct);
                await Touch(
                    s,
                    school,
                    [enrollment],
                    actor,
                    "SCHOOL_AUTHORITY_CHANGED",
                    ct,
                    InvalidationScope.ProspectiveOnly
                );
                await s.CommitAsync(ct);
                continue;
            }
            await RevalidateApprovers(school, enrollment, actor, ct);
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

        await using var s = await store.OpenAsync(school, true, ct);
        if (message is not null && await Received(s, message, ct))
        {
            return;
        }

        var source = await s.FindAsync<EnrollmentSourceState>(x => x.Id == enrollment, ct);
        if (source is null)
        {
            source = new EnrollmentSourceState { Id = enrollment, SchoolId = school };
            s.Add(source);
        }
        if (authority.EnrollmentRevision >= source.Revision)
        {
            var changed =
                source.Revision > 0
                && (source.Revision != authority.EnrollmentRevision || source.Status != authority.EnrollmentStatus);
            source.Revision = authority.EnrollmentRevision;
            source.Status = authority.EnrollmentStatus;
            source.VerifiedAt = Now;
            if (await s.FindAsync<StudentTraining>(x => x.Id == enrollment, ct) is null)
            {
                s.Add(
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
                await Touch(
                    s,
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
            Inbox(s, message);
        }

        await s.CommitAsync(ct);
    }

    public async Task ReconcileEnrollmentAsync(Guid school, Guid enrollment, CancellationToken ct)
    {
        var actor = SystemActor(Guid.NewGuid().ToString("D"));
        var authority = await owners.AuthorityAsync(school, Guid.Empty, enrollment, null, null, ct);
        await ReconcileEnrollment(school, enrollment, authority, actor, ct);
    }

    public async Task ReconcileLessonAsync(Guid school, Guid lesson, CancellationToken ct) =>
        await FetchSource(school, lesson, SystemActor(Guid.NewGuid().ToString("D")), ct);
}
