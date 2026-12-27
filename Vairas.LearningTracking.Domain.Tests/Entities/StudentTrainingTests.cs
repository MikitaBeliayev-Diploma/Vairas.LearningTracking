namespace Vairas.LearningTracking.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class StudentTrainingTests
{
    private static readonly DateTimeOffset Observed = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void Assigning_a_programme_records_the_version_who_assigned_it_and_when()
    {
        var training = Training();
        var version = Guid.NewGuid();
        var administrator = Guid.NewGuid();

        training.AssignProgramme(version, administrator, Observed);

        Assert.Multiple(() =>
        {
            Assert.That(training.ProgramVersionId, Is.EqualTo(version));
            Assert.That(training.ProgramAssignedBy, Is.EqualTo(administrator));
            Assert.That(training.ProgramAssignedAt, Is.EqualTo(Observed));
            Assert.That(training.DependencyRevision, Is.Zero);
        });
    }

    [Test]
    public void A_change_readiness_depends_on_raises_the_dependency_revision()
    {
        var training = Training();

        training.MarkDependencyChanged();
        training.MarkDependencyChanged();

        Assert.That(training.DependencyRevision, Is.EqualTo(2));
    }

    [Test]
    public void An_older_report_of_the_school_never_moves_its_revision_back()
    {
        var state = new SchoolSourceState
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            Revision = 5,
        };

        state.Observe(3, Observed);

        Assert.Multiple(() =>
        {
            Assert.That(state.Revision, Is.EqualTo(5));
            Assert.That(state.LastVerifiedAt, Is.EqualTo(Observed));
        });
    }

    [Test]
    public void A_newer_report_of_the_school_raises_its_revision()
    {
        var state = new SchoolSourceState
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            Revision = 5,
        };

        state.Observe(8, Observed);

        Assert.That(state.Revision, Is.EqualTo(8));
    }

    [Test]
    public void An_observed_enrollment_keeps_the_revision_and_status_the_school_reported()
    {
        var state = new EnrollmentSourceState { Id = Guid.NewGuid(), SchoolId = Guid.NewGuid() };

        state.Observe(4, "Suspended", Observed);

        Assert.Multiple(() =>
        {
            Assert.That(state.Revision, Is.EqualTo(4));
            Assert.That(state.Status, Is.EqualTo("Suspended"));
            Assert.That(state.VerifiedAt, Is.EqualTo(Observed));
        });
    }

    private static StudentTraining Training()
    {
        return new StudentTraining
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            StudentId = Guid.NewGuid(),
        };
    }
}
