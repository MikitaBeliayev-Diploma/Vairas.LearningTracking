namespace Vairas.LearningTracking.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class JournalRecordTests
{
    private static readonly DateTimeOffset Written = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void A_revised_practical_record_points_at_its_newest_version()
    {
        var record = new PracticalTrainingRecord
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            LessonId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
        };
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        record.Revise(first);
        record.Revise(second);

        Assert.Multiple(() =>
        {
            Assert.That(record.CurrentVersionId, Is.EqualTo(second));
            Assert.That(record.Revision, Is.EqualTo(2));
        });
    }

    [Test]
    public void A_response_to_a_practical_record_raises_its_revision_and_keeps_its_version()
    {
        var record = new PracticalTrainingRecord
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            LessonId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
        };
        var version = Guid.NewGuid();
        record.Revise(version);

        record.MarkChanged();

        Assert.Multiple(() =>
        {
            Assert.That(record.CurrentVersionId, Is.EqualTo(version));
            Assert.That(record.Revision, Is.EqualTo(2));
        });
    }

    [Test]
    public void A_revised_theory_record_points_at_its_newest_version()
    {
        var record = TheoryRecord();
        var version = Guid.NewGuid();

        record.Revise(version);

        Assert.Multiple(() =>
        {
            Assert.That(record.CurrentVersionId, Is.EqualTo(version));
            Assert.That(record.Revision, Is.EqualTo(1));
        });
    }

    [Test]
    public void Confirming_a_theory_version_records_the_teacher_and_raises_the_revision_of_the_record()
    {
        var record = TheoryRecord();
        var version = new TheoryRecordVersion
        {
            Id = Guid.NewGuid(),
            SchoolId = record.SchoolId,
            RecordId = record.Id,
            LessonId = record.LessonId,
            SourceSnapshotId = Guid.NewGuid(),
            CreatedBy = Guid.NewGuid(),
            CreatedAt = Written,
        };
        record.Revise(version.Id);
        var teacher = Guid.NewGuid();

        version.Confirm(teacher, Written.AddMinutes(10));
        record.MarkChanged();

        Assert.Multiple(() =>
        {
            Assert.That(version.ConfirmedBy, Is.EqualTo(teacher));
            Assert.That(version.ConfirmedAt, Is.EqualTo(Written.AddMinutes(10)));
            Assert.That(record.CurrentVersionId, Is.EqualTo(version.Id));
            Assert.That(record.Revision, Is.EqualTo(2));
        });
    }

    private static TheoryTrainingRecord TheoryRecord()
    {
        return new TheoryTrainingRecord
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            LessonId = Guid.NewGuid(),
        };
    }
}
