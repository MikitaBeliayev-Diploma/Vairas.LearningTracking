using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.LearningTracking.Business;

/// <summary>Exact School authority including programme association; never a permanent permission cache.</summary>
public sealed record LearningAuthority(
    Guid SchoolId,
    Guid ActorUserId,
    Guid? EnrollmentId,
    Guid? StudentId,
    string Category,
    string EnrollmentStatus,
    long SchoolRevision,
    long EnrollmentRevision,
    bool Allowed,
    bool Administrator,
    bool Teacher,
    bool Assessor,
    bool Self,
    bool AssignedTeacher,
    Guid? GroupId,
    Guid? ProgramVersionId,
    Guid? BranchId,
    DateTimeOffset ValidUntil,
    string AuthorityBasis,
    DateTimeOffset? RevisionEffectiveAt = null,
    string? RevisionEffectScope = null
)
{
    /// <summary>The administrator, the learner and the teacher assigned to the learner's group read every record.</summary>
    public bool ReadsWholeJournal()
    {
        return Administrator || Self || AssignedTeacher;
    }

    /// <summary>
    /// AC-061: the Assessor grant admits a teacher to an enrollment for the readiness decision and the assessment result.
    /// It does not open the learner's journal: individual records are read by the administrator, the learner and the
    /// teacher assigned to the learner's group. Anyone else is answered as if the enrollment did not exist.
    /// </summary>
    public void RequireJournalReader()
    {
        if (!ReadsWholeJournal() && !Teacher)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }
    }

    public void RequireAdministrator()
    {
        if (!Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }

    public void RequireActiveEnrollment()
    {
        if (EnrollmentId is not null && EnrollmentStatus != "Active")
        {
            throw new UnprocessableEntityException(FailureReasons.EnrollmentNotActive);
        }
    }

    public void RequireAssessor()
    {
        if (!Teacher || !Assessor)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        RequireActiveEnrollment();
    }

    /// <summary>Only the teacher who gave the lesson writes its record.</summary>
    public void RequireInstructorOf(LearningActor actor, LessonSourceSnapshot source)
    {
        if (!Teacher || actor.TeacherId != source.InstructorId)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        RequireActiveEnrollment();
    }
}
