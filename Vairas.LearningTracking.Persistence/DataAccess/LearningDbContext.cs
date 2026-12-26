namespace Vairas.LearningTracking.Persistence.DataAccess;

public sealed class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options)
{
    /// <summary>The school of the open transaction; empty outside a transaction.</summary>
    public Guid SchoolId { get; set; }

    public DbSet<TrainingProgram> TrainingPrograms => Set<TrainingProgram>();
    public DbSet<TrainingProgramVersion> TrainingProgramVersions => Set<TrainingProgramVersion>();
    public DbSet<TrainingTopic> TrainingTopics => Set<TrainingTopic>();
    public DbSet<ProgramRuleSource> ProgramRuleSources => Set<ProgramRuleSource>();
    public DbSet<AssessmentDefinition> AssessmentDefinitions => Set<AssessmentDefinition>();
    public DbSet<AssessmentDefinitionVersion> AssessmentDefinitionVersions => Set<AssessmentDefinitionVersion>();
    public DbSet<AssessmentTopic> AssessmentTopics => Set<AssessmentTopic>();
    public DbSet<AdmissionRequirement> AdmissionRequirements => Set<AdmissionRequirement>();
    public DbSet<LessonPlanningPolicy> LessonPlanningPolicies => Set<LessonPlanningPolicy>();
    public DbSet<PolicyAttestation> PolicyAttestations => Set<PolicyAttestation>();
    public DbSet<StudentTraining> StudentTrainings => Set<StudentTraining>();
    public DbSet<EnrollmentSourceState> EnrollmentSourceStates => Set<EnrollmentSourceState>();
    public DbSet<SchoolSourceState> SchoolSourceStates => Set<SchoolSourceState>();
    public DbSet<LessonSourceSnapshot> LessonSourceSnapshots => Set<LessonSourceSnapshot>();
    public DbSet<LessonSourceState> LessonSourceStates => Set<LessonSourceState>();
    public DbSet<PracticalTrainingRecord> PracticalTrainingRecords => Set<PracticalTrainingRecord>();
    public DbSet<PracticalRecordVersion> PracticalRecordVersions => Set<PracticalRecordVersion>();
    public DbSet<PracticalRecordTopic> PracticalRecordTopics => Set<PracticalRecordTopic>();
    public DbSet<PracticalRecordResponse> PracticalRecordResponses => Set<PracticalRecordResponse>();
    public DbSet<TheoryTrainingRecord> TheoryTrainingRecords => Set<TheoryTrainingRecord>();
    public DbSet<TheoryRecordVersion> TheoryRecordVersions => Set<TheoryRecordVersion>();
    public DbSet<TheoryAttendance> TheoryAttendances => Set<TheoryAttendance>();
    public DbSet<AssessmentReadiness> AssessmentReadinesses => Set<AssessmentReadiness>();
    public DbSet<ReadinessEvaluation> ReadinessEvaluations => Set<ReadinessEvaluation>();
    public DbSet<ReadinessRequirementResult> ReadinessRequirementResults => Set<ReadinessRequirementResult>();
    public DbSet<ReadinessEvidenceBasis> ReadinessEvidenceBases => Set<ReadinessEvidenceBasis>();
    public DbSet<ReadinessDecision> ReadinessDecisions => Set<ReadinessDecision>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentResultVersion> AssessmentResultVersions => Set<AssessmentResultVersion>();
    public DbSet<AssessmentTopicResult> AssessmentTopicResults => Set<AssessmentTopicResult>();
    public DbSet<TrainingEvidenceSnapshot> TrainingEvidenceSnapshots => Set<TrainingEvidenceSnapshot>();
    public DbSet<TrainingEvidenceItem> TrainingEvidenceItems => Set<TrainingEvidenceItem>();
    public DbSet<TrainingEvidenceCheck> TrainingEvidenceChecks => Set<TrainingEvidenceCheck>();
    public DbSet<ReportingDeclaration> ReportingDeclarations => Set<ReportingDeclaration>();
    public DbSet<DocumentReleaseDecision> DocumentReleaseDecisions => Set<DocumentReleaseDecision>();
    public DbSet<LearningOperation> LearningOperations => Set<LearningOperation>();
    public DbSet<LearningAuditEvent> LearningAuditEvents => Set<LearningAuditEvent>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LearningDbContext).Assembly);
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(Snake(property.Name));
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (type.IsEnum)
                {
                    property.SetColumnType(EnumName(type));
                }
            }
        }
    }

    /// <summary>
    /// The rows of the school of the open transaction. The repositories read through this, so a query is limited to
    /// the school by the service as well as by the row-level security of the database.
    /// </summary>
    public IQueryable<TEntity> OfSchool<TEntity>()
        where TEntity : class, ISchoolRow
    {
        return Set<TEntity>().Where(x => x.SchoolId == SchoolId);
    }

    public static string Snake(string value)
    {
        return Regex.Replace(value, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
    }

    public static string EnumName(Type type)
    {
        return "lt_" + Snake(type.Name);
    }
}
