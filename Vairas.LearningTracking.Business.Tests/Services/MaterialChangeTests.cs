namespace Vairas.LearningTracking.Business.Tests.Services;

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
        var source = await w.LessonSources.VerifySourceAsync(w.School, lesson, w.Instructor, default);
        var record = (
            await w.PracticalJournal.PracticalAsync(
                null,
                new(w.School, w.Enrollment, lesson, w.ProgramVersion, source.SourceSnapshotId, 60, 12, [w.Topic]),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        record = (
            await w.PracticalConfirmations.RespondAsync(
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
        var standing = (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single(x =>
            x.DecisionId == approval.DecisionId
        );
        Assert.That(standing.Status, Is.EqualTo("Approved"), "the approval is not reported as stale");
        Assert.That(
            w.Memory.Rows.OfType<LearningAuditEvent>().Count(x => x.Action == "ReadinessCarriedForward"),
            Is.GreaterThan(0)
        );
        // The second confirmation credits sixty minutes: a material change.
        await w.PracticalConfirmations.RespondAsync(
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
