using NUnit.Framework;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Tests;

/// <summary>
/// AC-064/AC-066: only an authorized assessor changes readiness. A repeated evaluation of unchanged evidence must not
/// discard a standing decision; changed evidence must still force a new evaluation (AC-067).
/// </summary>
[TestFixture, Category("Unit")]
public sealed class ReadinessStandingDecisionTests
{
    [TestCase("learner")]
    [TestCase("instructor")]
    [TestCase("administrator")]
    public async Task A_repeated_evaluation_of_unchanged_evidence_keeps_the_approval(string who)
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        var actor =
            who == "learner" ? w.Learner
            : who == "instructor" ? w.Instructor
            : w.Admin;
        var again = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                actor,
                default
            )
        ).Value;
        Assert.That(again.DecisionId, Is.EqualTo(approval.DecisionId));
        Assert.That(again.Decision, Is.EqualTo(Decision.Approved));
        Assert.That(again.Revision, Is.EqualTo(approval.Revision), "nothing was written");
        Assert.That(
            w.Memory.Rows.OfType<ReadinessEvaluation>().Count(x => x.EnrollmentId == w.Enrollment),
            Is.EqualTo(1)
        );
    }

    [Test]
    public async Task After_its_assessment_is_recorded_the_approval_is_spent_and_the_result_keeps_its_link()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        var result = (
            await w.Service.AssessAsync(
                new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        // The recorded result changed the evidence: a new evaluation is allowed and a further assessment needs a new decision.
        var again = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        Assert.That(again.DecisionId, Is.Null);
        // The decision itself was not invalidated, so the recorded result still rests on a valid approval.
        Assert.That(
            w.Memory.Rows.OfType<ReadinessDecision>().Single(x => x.Id == approval.DecisionId).InvalidatedAt,
            Is.Null
        );
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Recorded));
    }

    [Test]
    public async Task A_decline_is_reopened_by_staff_but_not_by_the_learner()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var evaluation = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        var declined = (
            await w.Service.DecideAsync(
                w.School,
                w.Enrollment,
                new(evaluation.EvaluationId, Decision.NotApproved, "Needs more practice", evaluation.Revision),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        var byLearner = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        Assert.That(
            byLearner.DecisionId,
            Is.EqualTo(declined.DecisionId),
            "the learner cannot clear the assessor's decline"
        );
        var byStaff = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(byStaff.DecisionId, Is.Null);
        Assert.That(byStaff.Status, Is.EqualTo("AwaitingAssessor"));
    }
}

/// <summary>AC-034/056/059 and AC-062: progress names its requirement version; an outstanding prerequisite is named.</summary>
[TestFixture, Category("Unit")]
public sealed class ProgressExplanationTests
{
    [Test]
    public async Task Progress_names_the_requirement_version_it_was_calculated_against()
    {
        var w = new TestWorld();
        await w.Published();
        var progress = await w.Service.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.ProgramVersionId, Is.EqualTo(w.ProgramVersion));
        Assert.That(progress.ProgramVersion, Is.GreaterThan(0));
    }

    [Test]
    public async Task An_outstanding_prerequisite_is_named_with_what_is_required_and_what_is_confirmed()
    {
        var w = new TestWorld();
        await w.Published();
        var readiness = (
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        var outstanding = readiness.Requirements.Where(x => x.Status == FormalStatus.Incomplete).ToArray();
        Assert.That(outstanding, Is.Not.Empty);
        Assert.That(
            outstanding.All(x => x.Explanation != "Requirement is outstanding." && x.Explanation.Contains(':')),
            Is.True
        );
        Assert.That(outstanding.Any(x => x.Explanation.Contains("required")), Is.True);
    }
}

/// <summary>AC-061: the Assessor grant admits a teacher to the readiness decision, not to the learner's journal.</summary>
[TestFixture, Category("Unit")]
public sealed class AssessorScopeTests
{
    [Test]
    public async Task An_assessor_who_is_not_assigned_to_the_learner_cannot_read_the_journal()
    {
        var w = new TestWorld();
        await w.Published();
        Assert.DoesNotThrowAsync(async () =>
            await w.Service.PracticalRecordsAsync(w.School, w.Enrollment, w.Instructor, default)
        );
        w.AssignedToGroup = false;
        // The instructor of the lesson still reads the record of that lesson; another assessor sees no record at all.
        var record = await w.Practical(true);
        Assert.That(
            (await w.Service.PracticalRecordsAsync(w.School, w.Enrollment, w.Instructor, default)).Select(x =>
                x.RecordId
            ),
            Is.EqualTo(new[] { record.RecordId })
        );
        var other = w.Instructor with { TeacherId = Guid.NewGuid() };
        Assert.That(await w.Service.PracticalRecordsAsync(w.School, w.Enrollment, other, default), Is.Empty);
        Assert.ThrowsAsync<Vairas.LearningTracking.Business.NotFoundException>(async () =>
            await w.Service.PracticalReadAsync(w.School, record.RecordId, other, default)
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.Service.PracticalReadAsync(w.School, record.RecordId, w.Instructor, default)
        );
        // The decision the grant exists for stays available.
        Assert.DoesNotThrowAsync(async () =>
            await w.Service.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.Service.PracticalRecordsAsync(w.School, w.Enrollment, w.Admin, default)
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.Service.PracticalRecordsAsync(w.School, w.Enrollment, w.Learner, default)
        );
    }
}

/// <summary>AC-067: only a material change of a confirmed prerequisite fact withdraws an approval.</summary>
[TestFixture, Category("Unit")]
public sealed class MaterialChangeTests
{
    [Test]
    public async Task A_record_awaiting_confirmation_keeps_the_approval_and_its_confirmation_withdraws_it()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        var lesson = Guid.NewGuid();
        w.Sources[lesson] = new(
            lesson,
            w.School,
            1,
            TrainingKind.Practical,
            true,
            true,
            w.Clock.Now.AddHours(-9),
            w.Clock.Now.AddHours(-8),
            null,
            w.Teacher,
            w.Enrollment,
            w.Student,
            w.Vehicle,
            null
        );
        var source = await w.Service.VerifySourceAsync(w.School, lesson, w.Instructor, default);
        var record = (
            await w.Service.PracticalAsync(
                null,
                new(w.School, w.Enrollment, lesson, w.ProgramVersion, source.SourceSnapshotId, 60, 12, [w.Topic]),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        record = (
            await w.Service.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        // A new record and the first of two confirmations change no confirmed fact.
        var decision = w.Memory.Rows.OfType<ReadinessDecision>().Single(x => x.Id == approval.DecisionId);
        Assert.That(decision.InvalidatedAt, Is.Null);
        var standing = (await w.Service.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single(x =>
            x.DecisionId == approval.DecisionId
        );
        Assert.That(standing.Status, Is.EqualTo("Approved"), "the approval is not reported as stale");
        Assert.That(
            w.Memory.Rows.OfType<LearningAuditEvent>().Count(x => x.Action == "ReadinessCarriedForward"),
            Is.GreaterThan(0)
        );
        // The second confirmation credits sixty minutes: a material change.
        await w.Service.RespondAsync(
            w.School,
            record.RecordId,
            record.Revision,
            ResponseKind.Confirm,
            null,
            Guid.NewGuid(),
            w.Learner,
            default
        );
        decision = w.Memory.Rows.OfType<ReadinessDecision>().Single(x => x.Id == approval.DecisionId);
        Assert.That(decision.InvalidatedAt, Is.Not.Null);
        Assert.That(decision.InvalidationReason, Is.EqualTo("PRACTICAL_CONFIRMATION_CHANGED"));
    }
}

/// <summary>AC-028 / AC-059 / AC-075: the instructor of a lesson acts on that learner's record without a group assignment.</summary>
[TestFixture, Category("Unit")]
public sealed class LessonInstructorTests
{
    [Test]
    public async Task The_instructor_of_the_lesson_records_confirms_and_reads_without_a_group_assignment_or_assessor_grant()
    {
        var w = new TestWorld();
        await w.Published();
        w.GrantAssessor = false;
        w.AssignedToGroup = false;
        // No lesson source yet: the teacher has no connection to the enrollment.
        Assert.ThrowsAsync<Vairas.LearningTracking.Business.NotFoundException>(async () =>
            await w.Service.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)
        );
        var record = await w.Practical(true);
        Assert.That(record.CreditEligible, Is.True);
        Assert.That(
            (await w.Service.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)).PracticalMinutes,
            Is.EqualTo(60)
        );
        Assert.That(
            (await w.Service.EnrollmentTopicsAsync(w.School, w.Enrollment, w.Instructor, default)).Select(x =>
                x.TopicId
            ),
            Does.Contain(w.Topic)
        );
        // Another teacher of the school, who gave this learner no lesson, stays outside.
        var other = w.Instructor with { TeacherId = Guid.NewGuid() };
        Assert.ThrowsAsync<Vairas.LearningTracking.Business.NotFoundException>(async () =>
            await w.Service.ProgressAsync(w.School, w.Enrollment, other, default)
        );
    }

    [Test]
    public async Task An_instructor_replaced_on_the_lesson_loses_the_connection()
    {
        // AC-061: only the latest state of the lesson connects its instructor to the learner.
        var w = new TestWorld();
        await w.Published();
        w.GrantAssessor = false;
        w.AssignedToGroup = false;
        await w.Practical(true);
        var snapshot = w.Memory.Rows.OfType<LessonSourceSnapshot>().Single(x => x.LessonId == w.PracticalLesson);
        w.Memory.Rows.Add(
            new LessonSourceSnapshot
            {
                Id = Guid.NewGuid(),
                SchoolId = snapshot.SchoolId,
                LessonId = snapshot.LessonId,
                LessonRevision = snapshot.LessonRevision + 1,
                Kind = snapshot.Kind,
                InstructorId = Guid.NewGuid(),
                EnrollmentId = snapshot.EnrollmentId,
                StudentId = snapshot.StudentId,
                VehicleId = snapshot.VehicleId,
                SourceValid = true,
                CapturedAt = snapshot.CapturedAt.AddMinutes(1),
            }
        );
        Assert.ThrowsAsync<Vairas.LearningTracking.Business.NotFoundException>(async () =>
            await w.Service.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)
        );
    }
}
