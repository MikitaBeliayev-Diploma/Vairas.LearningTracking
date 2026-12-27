namespace Vairas.LearningTracking.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class ReadinessTests
{
    private static readonly DateTimeOffset Decided = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void A_decision_is_recorded_on_the_current_evaluation()
    {
        var readiness = Readiness();
        var evaluation = Guid.NewGuid();
        var decision = Guid.NewGuid();
        readiness.Evaluate(evaluation);

        readiness.Decide(decision);

        Assert.Multiple(() =>
        {
            Assert.That(readiness.CurrentEvaluationId, Is.EqualTo(evaluation));
            Assert.That(readiness.CurrentDecisionId, Is.EqualTo(decision));
            Assert.That(readiness.Revision, Is.EqualTo(2));
        });
    }

    [Test]
    public void A_new_evaluation_drops_the_decision_made_on_the_earlier_one()
    {
        var readiness = Readiness();
        readiness.Evaluate(Guid.NewGuid());
        readiness.Decide(Guid.NewGuid());
        var again = Guid.NewGuid();

        readiness.Evaluate(again);

        Assert.Multiple(() =>
        {
            Assert.That(readiness.CurrentEvaluationId, Is.EqualTo(again));
            Assert.That(readiness.CurrentDecisionId, Is.Null);
            Assert.That(readiness.Revision, Is.EqualTo(3));
        });
    }

    [Test]
    public void An_evaluation_carried_forward_names_the_new_revision_of_the_training()
    {
        var evaluation = new ReadinessEvaluation
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            ReadinessId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
            DefinitionVersionId = Guid.NewGuid(),
            EvaluatedBy = Guid.NewGuid(),
            DependencyRevision = 6,
        };

        evaluation.CarryForward(7);

        Assert.That(evaluation.DependencyRevision, Is.EqualTo(7));
    }

    [Test]
    public void A_withdrawn_approval_records_who_withdrew_it_why_and_from_when()
    {
        var decision = new ReadinessDecision
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            ReadinessId = Guid.NewGuid(),
            EvaluationId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
            ActorId = Guid.NewGuid(),
            CommandId = Guid.NewGuid(),
            Decision = Decision.Approved,
            DecidedAt = Decided,
        };
        var actor = Guid.NewGuid();

        decision.Invalidate(
            actor,
            Decided.AddDays(2),
            "SCHEDULING_SOURCE_CHANGED",
            9,
            InvalidationScope.ProspectiveOnly,
            Decided.AddDays(1)
        );

        Assert.Multiple(() =>
        {
            Assert.That(decision.Decision, Is.EqualTo(Decision.Approved));
            Assert.That(decision.InvalidatedBy, Is.EqualTo(actor));
            Assert.That(decision.InvalidatedAt, Is.EqualTo(Decided.AddDays(2)));
            Assert.That(decision.InvalidationReason, Is.EqualTo("SCHEDULING_SOURCE_CHANGED"));
            Assert.That(decision.InvalidationDependencyRevision, Is.EqualTo(9));
            Assert.That(decision.InvalidationScope, Is.EqualTo(InvalidationScope.ProspectiveOnly));
            Assert.That(decision.InvalidationEffectiveAt, Is.EqualTo(Decided.AddDays(1)));
        });
    }

    [Test]
    public void A_corrected_result_moves_the_assessment_to_its_next_revision()
    {
        var assessment = new Assessment
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
            ProgramVersionId = Guid.NewGuid(),
            DefinitionVersionId = Guid.NewGuid(),
            Revision = 1,
        };

        assessment.MarkChanged();

        Assert.That(assessment.Revision, Is.EqualTo(2));
    }

    private static AssessmentReadiness Readiness()
    {
        return new AssessmentReadiness
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
            ProgramVersionId = Guid.NewGuid(),
            DefinitionVersionId = Guid.NewGuid(),
        };
    }
}
