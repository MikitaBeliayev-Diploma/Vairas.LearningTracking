namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The audit trail of the school. Rows are only ever added.</summary>
public interface IAuditEventRepository
{
    void Add(LearningAuditEvent auditEvent);
}
