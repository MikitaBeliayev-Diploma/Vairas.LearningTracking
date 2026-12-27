namespace Vairas.LearningTracking.Business.Tests.Services;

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
            await w.PracticalJournal.PracticalRecordsAsync(w.School, w.Enrollment, w.Instructor, default)
        );
        w.AssignedToGroup = false;
        // The instructor of the lesson still reads the record of that lesson; another assessor sees no record at all.
        var record = await w.Practical(true);
        Assert.That(
            (await w.PracticalJournal.PracticalRecordsAsync(w.School, w.Enrollment, w.Instructor, default)).Select(x =>
                x.RecordId
            ),
            Is.EqualTo(new[] { record.RecordId })
        );
        var other = w.Instructor with { TeacherId = Guid.NewGuid() };
        Assert.That(await w.PracticalJournal.PracticalRecordsAsync(w.School, w.Enrollment, other, default), Is.Empty);
        Assert.ThrowsAsync<NotFoundException>(async () =>
            await w.PracticalJournal.PracticalReadAsync(w.School, record.RecordId, other, default)
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.PracticalJournal.PracticalReadAsync(w.School, record.RecordId, w.Instructor, default)
        );
        // The decision the grant exists for stays available.
        Assert.DoesNotThrowAsync(async () =>
            await w.Readiness.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.PracticalJournal.PracticalRecordsAsync(w.School, w.Enrollment, w.Admin, default)
        );
        Assert.DoesNotThrowAsync(async () =>
            await w.PracticalJournal.PracticalRecordsAsync(w.School, w.Enrollment, w.Learner, default)
        );
    }
}
