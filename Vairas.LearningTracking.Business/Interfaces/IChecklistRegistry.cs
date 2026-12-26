namespace Vairas.LearningTracking.Business.Interfaces;

public interface IChecklistRegistry
{
    ChecklistPolicy? Find(Guid version, Guid school, string category, string pathway, DateOnly date);
}
