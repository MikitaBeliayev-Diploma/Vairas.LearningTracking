namespace Vairas.LearningTracking.Business.Mappings;

public static class ProgressMappings
{
    public static ProgressResponse ToResponse(CreditState c)
    {
        var theoryDeficit = Math.Max(0, c.Version.RequiredTheoryMinutes - c.TheoryMinutes);
        var practicalDeficit = Math.Max(0, c.Version.RequiredPracticalMinutes - c.PracticalMinutes);
        var outstanding = new List<string>();
        if (!c.SourcesVerified)
        {
            outstanding.Add("Source or applicable policy verification is unavailable.");
        }

        if (theoryDeficit > 0)
        {
            outstanding.Add($"{theoryDeficit} theory minutes remain.");
        }

        if (practicalDeficit > 0)
        {
            outstanding.Add($"{practicalDeficit} practical minutes remain.");
        }

        var disputes = c.Practical.Count(x => x.Responses.Any(r => r.Response == ResponseKind.Dispute));
        var pending =
            c.Practical.Count(x => !x.Eligible && !x.Responses.Any(r => r.Response == ResponseKind.Dispute))
            + c.Theory.Count(x => !x.Eligible && x.Attendance.Attendance == Attendance.Present);
        return new(
            c.Training.Id,
            c.TheoryMinutes,
            c.PracticalMinutes,
            LearningRules.Percent(
                c.TheoryMinutes,
                c.PracticalMinutes,
                c.Version.RequiredTheoryMinutes,
                c.Version.RequiredPracticalMinutes
            ),
            outstanding.ToArray(),
            pending,
            disputes,
            theoryDeficit,
            practicalDeficit,
            c.Training.DependencyRevision,
            c.SourcesVerified,
            ProgramVersionId: c.Version.Id,
            ProgramVersion: c.Version.Version
        );
    }
}
