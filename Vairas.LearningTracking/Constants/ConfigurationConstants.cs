namespace Vairas.LearningTracking.Constants;

/// <summary>Names of configuration sections, keys and environments read by the host.</summary>
public static class ConfigurationConstants
{
    public const string ConnectionStringsSection = "ConnectionStrings";
    public const string AuthenticationSection = "Authentication";
    public const string DependenciesSection = "Dependencies";
    public const string ServiceBusSection = "ServiceBus";
    public const string ReconciliationSection = "Reconciliation";

    /// <summary>The path of the file with the checklist policies, supplied from outside the service.</summary>
    public const string ChecklistFileKey = "ChecklistFile";
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>The environment of the automated tests; like Development, it serves the OpenAPI document.</summary>
    public const string TestingEnvironment = "Testing";
}
