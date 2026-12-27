namespace Vairas.LearningTracking.Business.Services;

/// <summary>What each admission requirement of an assessment says about the training credited so far.</summary>
public static class ReadinessRules
{
    public static RequirementCheckDto[] Evaluate(CreditState c, IReadOnlyList<AdmissionRequirement> requirements)
    {
        return requirements
            .OrderBy(x => x.Code)
            .Select(r =>
            {
                int? minutes = null,
                    mark = null;
                bool satisfied;
                if (r.Kind is RequirementKind.MinimumTheoryMinutes or RequirementKind.MinimumPracticalMinutes)
                {
                    minutes = r.Kind == RequirementKind.MinimumTheoryMinutes ? c.TheoryMinutes : c.PracticalMinutes;
                    satisfied = minutes >= r.MinimumMinutes;
                }
                else
                {
                    var results = c
                        .Results.Where(x =>
                            x.Attempt.DefinitionVersionId == r.PrerequisiteDefinitionVersionId
                            && x.Status == ResultStatus.Recorded
                        )
                        .ToArray();
                    mark = results.Length == 0 ? null : results.Max(x => x.Version.Mark);
                    satisfied =
                        r.Kind == RequirementKind.AssessmentPassed
                            ? results.Any(x => x.Version.Outcome == Outcome.Passed)
                            : mark >= r.MinimumMark;
                }
                var status =
                    !c.SourcesVerified ? FormalStatus.Unverified
                    : satisfied ? FormalStatus.Satisfied
                    : FormalStatus.Incomplete;
                // AC-062: an outstanding prerequisite is named, with what is required and what is currently confirmed.
                var named = r.Kind switch
                {
                    RequirementKind.MinimumTheoryMinutes =>
                        $"{r.Code}: at least {r.MinimumMinutes} confirmed theory minutes are required; {minutes ?? 0} are confirmed.",
                    RequirementKind.MinimumPracticalMinutes =>
                        $"{r.Code}: at least {r.MinimumMinutes} confirmed practical minutes are required; {minutes ?? 0} are confirmed.",
                    RequirementKind.AssessmentPassed =>
                        $"{r.Code}: the prerequisite assessment must be passed; {(mark is null ? "no result is recorded" : "the recorded result is not a pass")}.",
                    _ =>
                        $"{r.Code}: a mark of at least {r.MinimumMark} is required in the prerequisite assessment; {(mark is null ? "no result is recorded" : $"the best recorded mark is {mark}")}.",
                };
                return new RequirementCheckDto(
                    r.Id,
                    status,
                    minutes,
                    mark,
                    status == FormalStatus.Satisfied ? "Requirement satisfied by current eligible evidence."
                        : status == FormalStatus.Unverified ? "Authoritative basis is unverified."
                        : named
                );
            })
            .ToArray();
    }
}
