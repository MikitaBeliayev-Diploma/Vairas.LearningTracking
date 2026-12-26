namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Writes one row of the audit trail in the transaction of the change it describes.</summary>
public interface IAuditTrail
{
    void Record(
        Guid school,
        LearningActor actor,
        string action,
        Guid target,
        Guid? operation = null,
        string? reason = null,
        Guid? source = null,
        long? dependency = null
    );
}
