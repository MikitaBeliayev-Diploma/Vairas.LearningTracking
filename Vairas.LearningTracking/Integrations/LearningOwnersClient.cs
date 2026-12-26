namespace Vairas.LearningTracking.Integrations;

/// <summary>What School Management and Scheduling own and this service asks them for.</summary>
public sealed class LearningOwnersClient(
    HttpClient http,
    IWorkloadTokenProvider tokens,
    IOptions<DependencyOptions> options
) : DependencyClient(http, tokens), ILearningOwners
{
    public Task<LearningAuthority> AuthorityAsync(
        Guid school,
        Guid actor,
        Guid? enrollment,
        Guid? teacher,
        Guid? group,
        CancellationToken ct,
        bool lessonInstructor = false
    )
    {
        return PostAsync<LearningAuthority>(
            options.Value.SchoolBaseUrl,
            IntegrationConstants.LearningAuthorityPath,
            new
            {
                schoolId = school,
                actorUserId = actor,
                enrollmentId = enrollment,
                teacherId = teacher,
                groupId = group,
                lessonInstructor,
            },
            ct
        );
    }

    public Task<LearningAuthority> ApproverAuthorityAsync(
        Guid school,
        Guid actor,
        Guid enrollment,
        CancellationToken ct
    )
    {
        return PostAsync<LearningAuthority>(
            options.Value.SchoolBaseUrl,
            IntegrationConstants.LearningAuthorityPath,
            new
            {
                schoolId = school,
                actorUserId = actor,
                enrollmentId = enrollment,
                evidenceRevalidation = true,
            },
            ct
        );
    }

    public Task<TrainingSource> SourceAsync(Guid school, Guid lesson, CancellationToken ct)
    {
        return GetAsync<TrainingSource>(
            SchedulingBaseUrl(),
            Route(IntegrationConstants.TrainingSourcePathFormat, lesson, school),
            ct
        );
    }

    public Task<GroupRoster> RosterAsync(
        Guid school,
        Guid group,
        long revision,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct
    )
    {
        return GetAsync<GroupRoster>(
            options.Value.SchoolBaseUrl,
            Route(
                IntegrationConstants.GroupParticipantsPathFormat,
                group,
                school,
                revision,
                Uri.EscapeDataString(from.ToString("O")),
                Uri.EscapeDataString(to.ToString("O"))
            ),
            ct
        );
    }

    public Task<PlanningResources> ResourcesAsync(
        Guid school,
        Guid actor,
        Guid? enrollment,
        Guid? group,
        Guid teacher,
        CancellationToken ct
    )
    {
        return PostAsync<PlanningResources>(
            options.Value.SchoolBaseUrl,
            IntegrationConstants.PlanningResourcesPath,
            new
            {
                schoolId = school,
                actorUserId = actor,
                enrollmentId = enrollment,
                groupId = group,
                teacherId = teacher,
            },
            ct
        );
    }

    public Task<Allocations> AllocationsAsync(Guid school, Guid[] enrollments, Guid[] groups, CancellationToken ct)
    {
        return PostAsync<Allocations>(
            SchedulingBaseUrl(),
            IntegrationConstants.AllocationsPath,
            new
            {
                schoolId = school,
                enrollmentIds = enrollments,
                groupIds = groups,
            },
            ct
        );
    }

    public Task<AssessmentAppointment> AppointmentAsync(Guid school, Guid appointment, CancellationToken ct)
    {
        return GetAsync<AssessmentAppointment>(
            SchedulingBaseUrl(),
            Route(IntegrationConstants.AssessmentAppointmentPathFormat, appointment, school),
            ct
        );
    }

    /// <summary>The address of Scheduling is optional in the configuration; without it the service does not guess.</summary>
    private string SchedulingBaseUrl()
    {
        var value = options.Value.SchedulingBaseUrl;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? value
            : throw new ServiceUnavailableException(FailureReasons.ProviderNotConfigured);
    }
}
