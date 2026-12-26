namespace Vairas.LearningTracking.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<ILearningAdmission, LearningAdmission>();
        services.AddScoped<IProgrammeReader, ProgrammeReader>();
        services.AddScoped<ITrainingCreditCalculator, TrainingCreditCalculator>();
        services.AddScoped<IReadinessWithdrawal, ReadinessWithdrawal>();
        services.AddScoped<IOperationJournal, OperationJournal>();
        services.AddScoped<IInboxJournal, InboxJournal>();
        services.AddScoped<ITrainingEvidenceReader, TrainingEvidenceReader>();
        services.AddScoped<ILessonSourceService, LessonSourceService>();
        services.AddScoped<ITrainingProgramService, TrainingProgramService>();
        services.AddScoped<IPracticalJournalService, PracticalJournalService>();
        services.AddScoped<ITheoryJournalService, TheoryJournalService>();
        services.AddScoped<IReadinessService, ReadinessService>();
        services.AddScoped<IAssessmentService, AssessmentService>();
        services.AddScoped<ITrainingEvidenceService, TrainingEvidenceService>();
        services.AddScoped<IDocumentEvidenceService, DocumentEvidenceService>();
        services.AddScoped<IPlanningService, PlanningService>();
        services.AddScoped<IIntegrationEventService, IntegrationEventService>();
        services.AddScoped<INotificationSourceService, NotificationSourceService>();
        return services;
    }
}
