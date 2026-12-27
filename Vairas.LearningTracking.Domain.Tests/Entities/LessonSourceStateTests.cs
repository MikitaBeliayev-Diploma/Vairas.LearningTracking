namespace Vairas.LearningTracking.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class LessonSourceStateTests
{
    private static readonly DateTimeOffset Verified = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void Following_a_newer_snapshot_makes_it_current_and_clears_the_reason_of_an_earlier_hold()
    {
        var state = State();
        state.Hold("SOURCE_REVISION_CONFLICT");
        var newer = Guid.NewGuid();

        state.Follow(newer, Verified.AddMinutes(5));

        Assert.Multiple(() =>
        {
            Assert.That(state.CurrentSnapshotId, Is.EqualTo(newer));
            Assert.That(state.Freshness, Is.EqualTo(Freshness.Current));
            Assert.That(state.LastVerifiedAt, Is.EqualTo(Verified.AddMinutes(5)));
            Assert.That(state.Reason, Is.Null);
        });
    }

    [Test]
    public void Confirming_keeps_the_snapshot_and_notes_the_time_of_the_check()
    {
        var state = State();
        var snapshot = state.CurrentSnapshotId;
        state.MarkUnavailable("SOURCE_UNAVAILABLE");

        state.Confirm(Verified.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(state.CurrentSnapshotId, Is.EqualTo(snapshot));
            Assert.That(state.Freshness, Is.EqualTo(Freshness.Current));
            Assert.That(state.LastVerifiedAt, Is.EqualTo(Verified.AddHours(1)));
            Assert.That(state.Reason, Is.Null);
        });
    }

    [Test]
    public void A_held_source_waits_for_reconciliation_and_keeps_the_time_it_was_last_verified()
    {
        var state = State();

        state.Hold("SOURCE_REVISION_CONFLICT");

        Assert.Multiple(() =>
        {
            Assert.That(state.Freshness, Is.EqualTo(Freshness.ReconciliationPending));
            Assert.That(state.Reason, Is.EqualTo("SOURCE_REVISION_CONFLICT"));
            Assert.That(state.LastVerifiedAt, Is.EqualTo(Verified));
        });
    }

    [Test]
    public void An_unavailable_source_names_why_and_keeps_its_last_snapshot()
    {
        var state = State();
        var snapshot = state.CurrentSnapshotId;

        state.MarkUnavailable("SOURCE_UNAVAILABLE");

        Assert.Multiple(() =>
        {
            Assert.That(state.Freshness, Is.EqualTo(Freshness.Unavailable));
            Assert.That(state.Reason, Is.EqualTo("SOURCE_UNAVAILABLE"));
            Assert.That(state.CurrentSnapshotId, Is.EqualTo(snapshot));
        });
    }

    private static LessonSourceState State()
    {
        return new LessonSourceState
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            LessonId = Guid.NewGuid(),
            CurrentSnapshotId = Guid.NewGuid(),
            Freshness = Freshness.Current,
            LastVerifiedAt = Verified,
        };
    }
}
