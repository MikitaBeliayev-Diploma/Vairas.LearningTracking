namespace Vairas.LearningTracking.Business.Models;

/// <summary>One learner (practical lessons) or one group (theory lessons) a plan is built for, as School Management describes them.</summary>
public sealed record PlanningSubject(Guid? Enrollment, Guid? Group, PlanningResources Resource);
