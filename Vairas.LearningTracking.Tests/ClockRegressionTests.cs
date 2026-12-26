using NUnit.Framework;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Tests;

/// <summary>
/// The system clock can step back (time synchronisation). The database requires retired_at >= published_at,
/// so a later fact must never carry a time earlier than the fact it follows.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class ClockRegressionTests
{
    [Test]
    public async Task A_retirement_after_the_clock_stepped_back_is_not_recorded_before_publication()
    {
        var w = new TestWorld();
        await w.Published();
        var v = await w.Service.VersionAsync(w.School, w.ProgramVersion, w.Admin, default);
        w.Clock.Now = w.Clock.Now.AddSeconds(-2);
        await w.Service.LifecycleAsync(
            w.School,
            w.ProgramVersion,
            "retire",
            new(v.Revision, "Replaced for future enrollments"),
            Guid.NewGuid(),
            w.Admin,
            default
        );
        var row = w.Memory.Rows.OfType<TrainingProgramVersion>().Single(x => x.Id == w.ProgramVersion);
        Assert.That(row.RetiredAt, Is.GreaterThanOrEqualTo(row.PublishedAt!.Value));
    }
}
