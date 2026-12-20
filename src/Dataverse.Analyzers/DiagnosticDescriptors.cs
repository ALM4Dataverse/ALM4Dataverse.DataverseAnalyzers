using Microsoft.CodeAnalysis;

namespace Dataverse.Analyzers;

internal static class DiagnosticDescriptors
{
    private const string HelpBase = "https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/";

    public static readonly DiagnosticDescriptor ColumnSetAllColumns = Create(
        "DV0001",
        "Avoid retrieving all columns",
        "Avoid {0}; request only the columns you need",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Using ColumnSet(true), AllColumns = true or FetchXML <all-attributes/> retrieves every column, which increases payload size and can expose columns the code does not need.");

    public static readonly DiagnosticDescriptor PreferServiceClient = Create(
        "DV0002",
        "Prefer ServiceClient over CrmServiceClient",
        "Use Microsoft.PowerPlatform.Dataverse.Client.ServiceClient instead of legacy CrmServiceClient",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "CrmServiceClient is the legacy ADAL-based .NET Framework client. New and cross-platform Dataverse clients should use Microsoft.PowerPlatform.Dataverse.Client.ServiceClient.");

    public static readonly DiagnosticDescriptor HardCodedConnectionSecret = Create(
        "DV0003",
        "Avoid secrets in connection strings",
        "Connection-string literal contains a secret value for '{0}'; load it from configuration or a secret store",
        "Dataverse.Security",
        DiagnosticSeverity.Error,
        "Hard-coded connection-string secrets (ClientSecret, Password, SharedAccessSignature or AccessToken) leak into source control and build outputs.");

    public static readonly DiagnosticDescriptor HardCodedEnvironmentUrl = Create(
        "DV0004",
        "Avoid hard-coded Dataverse URLs",
        "Connection-string literal contains a hard-coded environment URL; resolve the URL per environment",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "A connection-string literal containing Url=https://... couples the application to one Dataverse environment.");

    public static readonly DiagnosticDescriptor ServiceClientShouldBeDisposed = Create(
        "DV0005",
        "Dispose ServiceClient instances",
        "ServiceClient created in this method is not disposed; use using/await using or a managed client lifetime",
        "Dataverse.Reliability",
        DiagnosticSeverity.Warning,
        "Microsoft.PowerPlatform.Dataverse.Client.ServiceClient implements IDisposable and owns an HttpClient and authentication resources.");

    public static readonly DiagnosticDescriptor AvoidRetrieveAsIfPublished = Create(
        "DV0006",
        "Avoid RetrieveAsIfPublished",
        "Avoid setting RetrieveAsIfPublished to true unless editing unpublished metadata",
        "Dataverse.Performance",
        DiagnosticSeverity.Info,
        "Retrieving unpublished metadata adds overhead and returns metadata users may not expect.");

    public static readonly DiagnosticDescriptor QueryExpressionHardCodedColumn = Create(
        "DV0007",
        "Use generated column names in QueryExpression",
        "Use a generated early-bound column constant instead of the hard-coded column name '{0}'",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "Hard-coded column names in QueryExpression, ColumnSet, FilterExpression, OrderExpression and LinkEntity do not stay in sync with metadata and generated early-bound classes.");

    public static readonly DiagnosticDescriptor PluginStateless = Create(
        "DV0101",
        "IPlugin implementations must be stateless",
        "Avoid assigning to plugin member '{0}' during plugin execution",
        "Dataverse.Design",
        DiagnosticSeverity.Error,
        "Dataverse caches and reuses plugin class instances. Storing invocation state in fields or properties can leak data between requests and cause concurrency bugs.");

    public static readonly DiagnosticDescriptor ParallelExecutionInPlugin = Create(
        "DV0102",
        "Avoid parallel execution in plugins and workflows",
        "Avoid {0} inside a plugin or workflow activity",
        "Dataverse.Reliability",
        DiagnosticSeverity.Error,
        "Dataverse plugin and workflow sandboxes do not support spawning threads or parallel execution.");

    public static readonly DiagnosticDescriptor BatchRequestInPlugin = Create(
        "DV0103",
        "Avoid batch requests in plugins and workflows",
        "Avoid '{0}' inside a plugin or workflow activity",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "ExecuteMultipleRequest, ExecuteTransactionRequest and *MultipleRequest batch operations add latency and pipeline complexity inside plugins and workflow activities.");

    public static readonly DiagnosticDescriptor FileIoInPlugin = Create(
        "DV0104",
        "Avoid file I/O in plugins and workflows",
        "Avoid file-system operation '{0}' inside a plugin or workflow activity",
        "Dataverse.Reliability",
        DiagnosticSeverity.Error,
        "File-system operations are blocked by the Dataverse plugin sandbox.");

    public static readonly DiagnosticDescriptor ConsoleOutputInPlugin = Create(
        "DV0105",
        "Avoid console output in plugins and workflows",
        "Avoid '{0}' inside a plugin or workflow activity; use ITracingService instead",
        "Dataverse.Usage",
        DiagnosticSeverity.Warning,
        "Console output has no effect in the Dataverse sandbox. Use ITracingService to write plugin trace logs.");

    public static readonly DiagnosticDescriptor UseInvalidPluginExecutionException = Create(
        "DV0106",
        "Use InvalidPluginExecutionException",
        "Use InvalidPluginExecutionException instead of '{0}' for errors surfaced from a plugin or workflow activity",
        "Dataverse.Usage",
        DiagnosticSeverity.Warning,
        "Only InvalidPluginExecutionException is handled by Dataverse as a user-facing business error with a controlled message.");

    public static readonly DiagnosticDescriptor PluginDepthCheck = Create(
        "DV0107",
        "Check IPluginExecutionContext.Depth",
        "Plugin class '{0}' does not inspect IPluginExecutionContext.Depth; guard against recursive execution",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Plugins that update the same record/message can trigger themselves recursively. Check context.Depth and return early for nested executions.");

    public static readonly DiagnosticDescriptor PluginHttpClientTimeout = Create(
        "DV0108",
        "Set HttpClient timeout in plugins and workflows",
        "Set an explicit Timeout on HttpClient '{0}' used inside a plugin or workflow activity",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "The default HttpClient timeout (100 seconds) exceeds the Dataverse plugin execution budget. Set a short explicit timeout.");

    public static readonly DiagnosticDescriptor PluginHttpClientKeepAlive = Create(
        "DV0109",
        "Disable HTTP keep-alive in plugins and workflows",
        "Disable connection reuse (DefaultRequestHeaders.ConnectionClose = true) for HttpClient '{0}' used inside a plugin or workflow activity",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Long-lived HTTP connection pooling inside the Dataverse plugin sandbox can hold connection slots open and degrade throughput.");

    public static readonly DiagnosticDescriptor PluginRegistrationFilteringAttributes = Create(
        "DV0110",
        "Update plugin registrations need filtering attributes",
        "Plugin registration for '{0}' must declare explicit filtering attributes instead of missing/empty attributes or '*'",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Without filtering attributes, an Update plugin step runs on every update to the table. Filtering attributes limit execution to updates whose payload includes the selected columns.");

    public static readonly DiagnosticDescriptor PluginRegistrationRetrieve = Create(
        "DV0111",
        "Avoid plugin registration on Retrieve and RetrieveMultiple",
        "Consider avoiding plugin registration on the high-frequency '{0}' message",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Retrieve and RetrieveMultiple run for almost every record read; synchronous plugins on these messages can significantly affect throughput.");

    public static readonly DiagnosticDescriptor BlockingAsyncInPlugin = Create(
        "DV0112",
        "Avoid blocking async calls in plugins and workflows",
        "Avoid '{0}' inside a plugin or workflow activity; move asynchronous work out of the pipeline or use the supported synchronous pattern",
        "Dataverse.Reliability",
        DiagnosticSeverity.Warning,
        "The Dataverse plug-in and workflow pipeline is synchronous. Blocking on Task.Result, Task.Wait or GetAwaiter().GetResult() on pipeline threads ties up worker threads and can deadlock. Prefer keeping asynchronous work outside the pipeline; when a synchronous external call is required, follow Microsoft's synchronous pattern with an explicit timeout and disabled keep-alive.");

    private static DiagnosticDescriptor Create(
        string id,
        string title,
        string messageFormat,
        string category,
        DiagnosticSeverity severity,
        string description)
    {
        return new DiagnosticDescriptor(
            id,
            title,
            messageFormat,
            category,
            severity,
            isEnabledByDefault: true,
            description: description,
            helpLinkUri: $"{HelpBase}{id.ToLowerInvariant()}/");
    }
}
