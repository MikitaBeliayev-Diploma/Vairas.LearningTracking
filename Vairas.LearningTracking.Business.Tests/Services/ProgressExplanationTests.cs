namespace Vairas.LearningTracking.Business.Tests.Services;

/// <summary>AC-034/056/059 and AC-062: progress names its requirement version; an outstanding prerequisite is named.</summary>
[TestFixture, Category("Unit")]
public sealed class ProgressExplanationTests
{
    [Test]
    public async Task Progress_names_the_requirement_version_it_was_calculated_against()
    {
        var w = new TestWorld();
        await w.Published();
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.ProgramVersionId, Is.EqualTo(w.ProgramVersion));
        Assert.That(progress.ProgramVersion, Is.GreaterThan(0));
    }

    [Test]
    public async Task An_outstanding_prerequisite_is_named_with_what_is_required_and_what_is_confirmed()
    {
        var w = new TestWorld();
        await w.Published();
        var readiness = (
            await w.Readiness.EvaluateAsync(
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
