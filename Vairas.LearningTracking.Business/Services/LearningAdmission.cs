namespace Vairas.LearningTracking.Business.Services;

public sealed class LearningAdmission(
    IUnitOfWork unitOfWork,
    ILessonSourceRepository sourceRepository,
    ILearningOwners owners,
    TimeProvider clock
) : ILearningAdmission
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<LearningAuthority> AuthorizeDocumentAsync(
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

    public void Admit(LearningActor actor)
    {
        InputRules.RequireId(actor.UserId);
        if (actor.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AdmissionExpired);
        }
    }

    public async Task<LearningAuthority> AuthorizeAsync(
        Guid school,
        LearningActor actor,
        Guid? enrollment,
        CancellationToken ct,
        Guid? teacher = null,
        Guid? group = null,
        bool instructsLesson = false
    )
    {
        InputRules.RequireId(school);
        Admit(actor);
        // AC-028/059/075: the instructor of one of this learner's lessons is connected to the enrollment by that lesson.
        var instructs = instructsLesson;
        if (
            !instructs
            && enrollment is Guid learner
            && actor.TeacherId is Guid own
            && (teacher is null || teacher == own)
        )
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
            // Only the latest valid state of each lesson counts: an instructor replaced on the lesson, or a lesson whose
            // source is no longer valid, does not keep the connection (AC-061).
            instructs = (await sourceRepository.ListSnapshotsOfEnrollmentAsync(learner, ct))
                .GroupBy(x => x.LessonId)
                .Select(g => g.OrderByDescending(x => x.LessonRevision).ThenByDescending(x => x.CapturedAt).First())
                .Any(x => x.InstructorId == own && x.SourceValid);
        }
        var a = await owners.AuthorityAsync(
            school,
            actor.UserId,
            enrollment,
            teacher ?? actor.TeacherId,
            group,
            ct,
            instructs
        );
        if (
            a.SchoolId != school
            || a.ActorUserId != actor.UserId
            || a.EnrollmentId != enrollment
            || a.SchoolRevision < 1
            || a.ValidUntil <= Now
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSchoolEvidence);
        }

        if (!a.Allowed)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        Admit(actor);
        return a;
    }

    public async Task<LearningAuthority> AuthorizeInternalAsync(Guid school, Guid enrollment, CancellationToken ct)
    {
        var authority = await owners.AuthorityAsync(school, Guid.Empty, enrollment, null, null, ct);
        if (
            !authority.Allowed
            || authority.SchoolId != school
            || authority.EnrollmentId != enrollment
            || authority.ValidUntil <= Now
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidEnrollmentEvidence);
        }

        return authority;
    }
}
