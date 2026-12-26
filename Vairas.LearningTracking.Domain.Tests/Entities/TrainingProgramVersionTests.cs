namespace Vairas.LearningTracking.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class TrainingProgramVersionTests
{
    private static readonly DateTimeOffset Created = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void A_new_version_is_a_draft()
    {
        Assert.That(Draft().Status, Is.EqualTo(ProgramStatus.Draft));
    }

    [Test]
    public void Describing_a_draft_replaces_every_descriptive_field()
    {
        var version = Draft();
        var checklist = Guid.NewGuid();

        version.Describe("B-standard", 1200, 1800, 45, 60, new(2027, 1, 1), new(2027, 12, 31), checklist, true);

        Assert.Multiple(() =>
        {
            Assert.That(version.PathwayCode, Is.EqualTo("B-standard"));
            Assert.That(version.RequiredTheoryMinutes, Is.EqualTo(1200));
            Assert.That(version.RequiredPracticalMinutes, Is.EqualTo(1800));
            Assert.That(version.TheoryMinutesPerUnit, Is.EqualTo(45));
            Assert.That(version.PracticalMinutesPerUnit, Is.EqualTo(60));
            Assert.That(version.EffectiveFrom, Is.EqualTo(new DateOnly(2027, 1, 1)));
            Assert.That(version.EffectiveTo, Is.EqualTo(new DateOnly(2027, 12, 31)));
            Assert.That(version.JournalChecklistVersionId, Is.EqualTo(checklist));
            Assert.That(version.LegalBasisVerified, Is.True);
            Assert.That(version.Status, Is.EqualTo(ProgramStatus.Draft));
        });
    }

    [Test]
    public void Describing_a_draft_again_clears_what_the_new_description_leaves_out()
    {
        var version = Draft();
        version.Describe("B-standard", 1200, 1800, 45, 60, new(2027, 1, 1), new(2027, 12, 31), Guid.NewGuid(), true);

        version.Describe("B-standard", 1200, 1800, 45, 60, new(2027, 1, 1), null, null, false);

        Assert.Multiple(() =>
        {
            Assert.That(version.EffectiveTo, Is.Null);
            Assert.That(version.JournalChecklistVersionId, Is.Null);
            Assert.That(version.LegalBasisVerified, Is.False);
        });
    }

    [Test]
    public void Publishing_records_who_published_the_version_and_when()
    {
        var version = Draft();
        var publisher = Guid.NewGuid();

        version.Publish(publisher, Created.AddDays(1));

        Assert.Multiple(() =>
        {
            Assert.That(version.Status, Is.EqualTo(ProgramStatus.Published));
            Assert.That(version.PublishedBy, Is.EqualTo(publisher));
            Assert.That(version.PublishedAt, Is.EqualTo(Created.AddDays(1)));
            Assert.That(version.RetiredAt, Is.Null);
        });
    }

    [Test]
    public void Retiring_keeps_the_record_of_the_publication()
    {
        var version = Draft();
        var publisher = Guid.NewGuid();
        version.Publish(publisher, Created.AddDays(1));

        version.Retire(Created.AddDays(30));

        Assert.Multiple(() =>
        {
            Assert.That(version.Status, Is.EqualTo(ProgramStatus.Retired));
            Assert.That(version.RetiredAt, Is.EqualTo(Created.AddDays(30)));
            Assert.That(version.PublishedBy, Is.EqualTo(publisher));
            Assert.That(version.PublishedAt, Is.EqualTo(Created.AddDays(1)));
        });
    }

    [Test]
    public void A_change_of_the_curriculum_moves_the_programme_to_its_next_revision()
    {
        var programme = new TrainingProgram
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            Revision = 4,
        };

        programme.MarkChanged();

        Assert.That(programme.Revision, Is.EqualTo(5));
    }

    private static TrainingProgramVersion Draft()
    {
        return new TrainingProgramVersion
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            ProgramId = Guid.NewGuid(),
            CreatedBy = Guid.NewGuid(),
            CreatedAt = Created,
            Version = 1,
        };
    }
}
