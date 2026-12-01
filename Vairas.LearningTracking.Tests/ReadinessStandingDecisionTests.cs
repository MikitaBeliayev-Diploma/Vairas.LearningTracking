using NUnit.Framework;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Tests;

/// <summary>
/// AC-064/AC-066: only an authorized assessor changes readiness. A repeated evaluation of unchanged evidence must not
/// discard a standing decision; changed evidence must still force a new evaluation (AC-067).
/// </summary>
[TestFixture,Category("Unit")]
public sealed class ReadinessStandingDecisionTests
{
    [TestCase("learner")]
    [TestCase("instructor")]
    [TestCase("administrator")]
    public async Task A_repeated_evaluation_of_unchanged_evidence_keeps_the_approval(string who)
    {
        var w=new TestWorld();await w.Published();await w.Practical(true);await w.Theory(true);var approval=await w.Approved();
        var actor=who=="learner"?w.Learner:who=="instructor"?w.Instructor:w.Admin;
        var again=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),actor,default)).Value;
        Assert.That(again.DecisionId,Is.EqualTo(approval.DecisionId));
        Assert.That(again.Decision,Is.EqualTo(Decision.Approved));
        Assert.That(again.Revision,Is.EqualTo(approval.Revision),"nothing was written");
        Assert.That(w.Memory.Rows.OfType<ReadinessEvaluation>().Count(x=>x.EnrollmentId==w.Enrollment),Is.EqualTo(1));
    }
    [Test]
    public async Task After_its_assessment_is_recorded_the_approval_is_spent_and_the_result_keeps_its_link()
    {
        var w=new TestWorld();await w.Published();await w.Practical(true);await w.Theory(true);var approval=await w.Approved();
        w.Clock.Now=w.Clock.Now.AddSeconds(1);
        var result=(await w.Service.AssessAsync(new(w.School,w.Enrollment,w.FinalDefinition,8,w.Clock.Now,approval.DecisionId),Guid.NewGuid(),w.Instructor,default)).Value;
        // The recorded result changed the evidence: a new evaluation is allowed and a further assessment needs a new decision.
        var again=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),w.Learner,default)).Value;
        Assert.That(again.DecisionId,Is.Null);
        // The decision itself was not invalidated, so the recorded result still rests on a valid approval.
        Assert.That(w.Memory.Rows.OfType<ReadinessDecision>().Single(x=>x.Id==approval.DecisionId).InvalidatedAt,Is.Null);
        Assert.That(result.Status,Is.EqualTo(ResultStatus.Recorded));
    }
    [Test]
    public async Task A_decline_is_reopened_by_staff_but_not_by_the_learner()
    {
        var w=new TestWorld();await w.Published();await w.Practical(true);await w.Theory(true);
        var evaluation=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),w.Learner,default)).Value;
        var declined=(await w.Service.DecideAsync(w.School,w.Enrollment,new(evaluation.EvaluationId,Decision.NotApproved,"Needs more practice",evaluation.Revision),Guid.NewGuid(),w.Instructor,default)).Value;
        var byLearner=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),w.Learner,default)).Value;
        Assert.That(byLearner.DecisionId,Is.EqualTo(declined.DecisionId),"the learner cannot clear the assessor's decline");
        var byStaff=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),w.Instructor,default)).Value;
        Assert.That(byStaff.DecisionId,Is.Null);
        Assert.That(byStaff.Status,Is.EqualTo("AwaitingAssessor"));
    }
}

/// <summary>AC-034/056/059 and AC-062: progress names its requirement version; an outstanding prerequisite is named.</summary>
[TestFixture,Category("Unit")]
public sealed class ProgressExplanationTests
{
    [Test]
    public async Task Progress_names_the_requirement_version_it_was_calculated_against()
    {
        var w=new TestWorld();await w.Published();
        var progress=await w.Service.ProgressAsync(w.School,w.Enrollment,w.Learner,default);
        Assert.That(progress.ProgramVersionId,Is.EqualTo(w.ProgramVersion));
        Assert.That(progress.ProgramVersion,Is.GreaterThan(0));
    }
    [Test]
    public async Task An_outstanding_prerequisite_is_named_with_what_is_required_and_what_is_confirmed()
    {
        var w=new TestWorld();await w.Published();
        var readiness=(await w.Service.EvaluateAsync(w.School,w.Enrollment,new(w.FinalDefinition),Guid.NewGuid(),w.Learner,default)).Value;
        var outstanding=readiness.Requirements.Where(x=>x.Status==FormalStatus.Incomplete).ToArray();
        Assert.That(outstanding,Is.Not.Empty);
        Assert.That(outstanding.All(x=>x.Explanation!="Requirement is outstanding." && x.Explanation.Contains(':')),Is.True);
        Assert.That(outstanding.Any(x=>x.Explanation.Contains("required")),Is.True);
    }
}
