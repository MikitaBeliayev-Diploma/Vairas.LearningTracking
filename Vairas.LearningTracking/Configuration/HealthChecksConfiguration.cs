namespace Vairas.LearningTracking.Configuration;

public static class HealthChecksConfiguration
{
    private const string DatabaseCheckName = "database";
    private const string ReadyTag = "ready";

    public static IServiceCollection AddServiceHealthChecks(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddDbContextCheck<LearningDbContext>(
                DatabaseCheckName,
                tags: [ReadyTag],
                customTestQuery: CanReadEveryTableAsync
            );
        return services;
    }

    /// <summary>
    /// Ready means the migrations are applied and the service may read its tables, not only that a connection
    /// opens. The results are not used: a missing table or a lost grant makes a query throw. No school is selected
    /// here, so row-level security shows these queries no rows.
    /// </summary>
    private static async Task<bool> CanReadEveryTableAsync(LearningDbContext db, CancellationToken ct)
    {
        await db.TrainingPrograms.AnyAsync(ct);
        await db.TrainingProgramVersions.AnyAsync(ct);
        await db.TrainingTopics.AnyAsync(ct);
        await db.ProgramRuleSources.AnyAsync(ct);
        await db.AssessmentDefinitions.AnyAsync(ct);
        await db.AssessmentDefinitionVersions.AnyAsync(ct);
        await db.AssessmentTopics.AnyAsync(ct);
        await db.AdmissionRequirements.AnyAsync(ct);
        await db.LessonPlanningPolicies.AnyAsync(ct);
        await db.PolicyAttestations.AnyAsync(ct);
        await db.StudentTrainings.AnyAsync(ct);
        await db.EnrollmentSourceStates.AnyAsync(ct);
        await db.SchoolSourceStates.AnyAsync(ct);
        await db.LessonSourceSnapshots.AnyAsync(ct);
        await db.LessonSourceStates.AnyAsync(ct);
        await db.PracticalTrainingRecords.AnyAsync(ct);
        await db.PracticalRecordVersions.AnyAsync(ct);
        await db.PracticalRecordTopics.AnyAsync(ct);
        await db.PracticalRecordResponses.AnyAsync(ct);
        await db.TheoryTrainingRecords.AnyAsync(ct);
        await db.TheoryRecordVersions.AnyAsync(ct);
        await db.TheoryAttendances.AnyAsync(ct);
        await db.AssessmentReadinesses.AnyAsync(ct);
        await db.ReadinessEvaluations.AnyAsync(ct);
        await db.ReadinessRequirementResults.AnyAsync(ct);
        await db.ReadinessEvidenceBases.AnyAsync(ct);
        await db.ReadinessDecisions.AnyAsync(ct);
        await db.Assessments.AnyAsync(ct);
        await db.AssessmentResultVersions.AnyAsync(ct);
        await db.AssessmentTopicResults.AnyAsync(ct);
        await db.TrainingEvidenceSnapshots.AnyAsync(ct);
        await db.TrainingEvidenceItems.AnyAsync(ct);
        await db.TrainingEvidenceChecks.AnyAsync(ct);
        await db.ReportingDeclarations.AnyAsync(ct);
        await db.DocumentReleaseDecisions.AnyAsync(ct);
        await db.LearningOperations.AnyAsync(ct);
        await db.LearningAuditEvents.AnyAsync(ct);
        await db.InboxMessages.AnyAsync(ct);
        await db.OutboxMessages.AnyAsync(ct);
        return true;
    }

    public static WebApplication MapServiceHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks($"{ApiConstants.HealthPathPrefix}/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks(
            $"{ApiConstants.HealthPathPrefix}/ready",
            new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) }
        );
        return app;
    }
}
