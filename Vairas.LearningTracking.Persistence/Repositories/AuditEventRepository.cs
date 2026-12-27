namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class AuditEventRepository(LearningDbContext db) : IAuditEventRepository
{
    public void Add(LearningAuditEvent auditEvent)
    {
        db.LearningAuditEvents.Add(auditEvent);
    }
}
