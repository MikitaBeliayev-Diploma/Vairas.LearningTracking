namespace Vairas.LearningTracking.Business.Tests.Services;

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
        Assert.ThrowsAsync<NotFoundException>(async () =>
            await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)
        );
        var record = await w.Practical(true);
        Assert.That(record.CreditEligible, Is.True);
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)).PracticalMinutes,
            Is.EqualTo(60)
        );
        Assert.That(
            (await w.Enrollments.EnrollmentTopicsAsync(w.School, w.Enrollment, w.Instructor, default)).Select(x =>
                x.TopicId
            ),
            Does.Contain(w.Topic)
        );
        // Another teacher of the school, who gave this learner no lesson, stays outside.
        var other = w.Instructor with { TeacherId = Guid.NewGuid() };
        Assert.ThrowsAsync<NotFoundException>(async () =>
            await w.Readiness.ProgressAsync(w.School, w.Enrollment, other, default)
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
        Assert.ThrowsAsync<NotFoundException>(async () =>
            await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Instructor, default)
        );
    }
}
