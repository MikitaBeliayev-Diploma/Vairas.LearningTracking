namespace Vairas.LearningTracking.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<ITrainingProgramService, TrainingProgramService>();
        services.AddScoped<IPracticalJournalService, PracticalJournalService>();
        services.AddScoped<ITheoryJournalService, TheoryJournalService>();
        services.AddScoped<IReadinessService, ReadinessService>();
        services.AddScoped<IAssessmentService, AssessmentService>();
        services.AddScoped<ITrainingEvidenceService, TrainingEvidenceService>();
        services.AddScoped<IDocumentEvidenceService, DocumentEvidenceService>();
        services.AddScoped<IPlanningService, PlanningService>();
        services.AddScoped<IIntegrationEventService, IntegrationEventService>();
        services.AddScoped<ILessonSourceService, LessonSourceService>();
        services.AddScoped<ITrainingCreditCalculator, TrainingCreditCalculator>();
        services.AddScoped<IReadinessWithdrawal, ReadinessWithdrawal>();
        services.AddScoped<IProgrammeReader, ProgrammeReader>();
        services.AddScoped<IOperationJournal, OperationJournal>();
        services.AddScoped<ITrainingEvidenceReader, TrainingEvidenceReader>();
        services.AddScoped<IInboxJournal, InboxJournal>();
        services.AddScoped<ILearningAdmission, LearningAdmission>();
        services.AddScoped<INotificationSourceService, NotificationSourceService>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IProgramVersionService, ProgramVersionService>();
        services.AddScoped<ITrainingEnrollmentService, TrainingEnrollmentService>();
        services.AddScoped<IPracticalConfirmationService, PracticalConfirmationService>();
        services.AddScoped<ITheoryConfirmationService, TheoryConfirmationService>();
        services.AddScoped<IPlanningEvidenceService, PlanningEvidenceService>();
        services.AddScoped<IAssessmentCorrectionService, AssessmentCorrectionService>();
        services.AddScoped<IReadinessDecisionService, ReadinessDecisionService>();
        services.AddScoped<IDocumentReleaseService, DocumentReleaseService>();
        services.AddScoped<IProgramVersionReader, ProgramVersionReader>();
        services.AddScoped<IPracticalRecordReader, PracticalRecordReader>();
        services.AddScoped<ITheoryRecordReader, TheoryRecordReader>();
        services.AddScoped<IReadinessReader, ReadinessReader>();
        services.AddScoped<IAssessmentTopicMarks, AssessmentTopicMarks>();
        services.AddScoped<IApproverRevalidation, ApproverRevalidation>();
        return services;
    }
}
