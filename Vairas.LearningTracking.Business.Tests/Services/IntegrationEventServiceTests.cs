namespace Vairas.LearningTracking.Business.Tests.Services;

[TestFixture, Category("Unit")]
public sealed class IntegrationEventServiceTests
{
    [Test]
    public async Task Delayed_School_revision_does_not_withdraw_a_newer_verified_decision()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        w.SchoolRevision = 2;
        await w.Readiness.EvaluateAsync(
            w.School,
            w.Enrollment,
            new(w.FinalDefinition),
            Guid.NewGuid(),
            w.Admin,
            default
        );
        var approved = await w.Approved();
        var dependency = w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision;
        await w.Events.ConsumeAsync(
            new(
                Guid.NewGuid(),
                "SchoolLearningAuthorityChanged",
                1,
                "school",
                w.School,
                w.School,
                1,
                w.Clock.Now.AddSeconds(-1),
                "delayed",
                "{}"
            ),
            default
        );
        Assert.That(w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision, Is.EqualTo(dependency));
        Assert.That(
            w.Memory.Rows.OfType<ReadinessDecision>().Single(x => x.Id == approved.DecisionId).InvalidatedAt,
            Is.Null
        );
    }
}
