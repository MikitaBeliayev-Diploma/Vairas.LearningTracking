namespace Vairas.LearningTracking.Tests.Configuration;

[TestFixture, Category("Unit")]
public sealed class ChecklistRegistryTests
{
    [Test]
    public void Synthetic_checklist_requires_explicit_mode_and_exact_scope()
    {
        var w = new TestWorld();
        var registry = new ChecklistRegistry(new() { Policies = [w.Policy] }, w.Clock);
        Assert.That(registry.Find(w.ChecklistId, w.School, "B", "synthetic", new(2026, 11, 24)), Is.Null);
        registry = new(new() { Policies = [w.Policy], SyntheticMode = true }, w.Clock);
        Assert.That(registry.Find(w.ChecklistId, w.School, "B", "synthetic", new(2026, 11, 24)), Is.Not.Null);
        Assert.That(registry.Find(w.ChecklistId, Guid.NewGuid(), "B", "synthetic", new(2026, 11, 24)), Is.Null);
        Assert.Throws<InvalidOperationException>(() =>
            new ChecklistRegistry(new() { Policies = [w.Policy, w.Policy] }, w.Clock)
        );
    }
}
