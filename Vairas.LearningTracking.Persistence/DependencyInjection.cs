namespace Vairas.LearningTracking.Persistence;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database context, the repositories and the unit of work. The delivery of outgoing events and the
    /// reconciliation queue read the rows of every school, so they get a connection of their own database role. Both connection strings are
    /// asked for when they are first needed, so a host built for a test can still replace the configuration.
    /// </summary>
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        Func<IServiceProvider, string> connectionString,
        Func<IServiceProvider, string> deliveryConnectionString
    )
    {
        services.AddDbContext<LearningDbContext>(
            (provider, options) => options.UseLearning(connectionString(provider))
        );
        services.AddScoped<ITrainingProgramRepository, TrainingProgramRepository>();
        services.AddScoped<IStudentTrainingRepository, StudentTrainingRepository>();
        services.AddScoped<ISchoolStateRepository, SchoolStateRepository>();
        services.AddScoped<ILessonSourceRepository, LessonSourceRepository>();
        services.AddScoped<IPracticalRecordRepository, PracticalRecordRepository>();
        services.AddScoped<ITheoryRecordRepository, TheoryRecordRepository>();
        services.AddScoped<IReadinessRepository, ReadinessRepository>();
        services.AddScoped<IAssessmentRepository, AssessmentRepository>();
        services.AddScoped<ITrainingEvidenceRepository, TrainingEvidenceRepository>();
        services.AddScoped<ILearningOperationRepository, LearningOperationRepository>();
        services.AddScoped<IAuditEventRepository, AuditEventRepository>();
        services.AddScoped<IInboxRepository, InboxRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IOutboxDeliveryRepository>(provider => new OutboxDeliveryRepository(
            deliveryConnectionString(provider)
        ));
        services.AddScoped<IReconciliationQueueRepository>(provider => new ReconciliationQueueRepository(
            deliveryConnectionString(provider)
        ));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
