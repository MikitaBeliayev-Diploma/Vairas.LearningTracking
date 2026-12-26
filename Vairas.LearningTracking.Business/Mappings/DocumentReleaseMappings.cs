namespace Vairas.LearningTracking.Business.Mappings;

public static class DocumentReleaseMappings
{
    public static DocumentReleaseDto ToDto(this DocumentReleaseDecision decision)
    {
        return new(decision.Id, decision.Status, decision.EvaluatedRevision, decision.DecidedAt, decision.Reason);
    }
}
