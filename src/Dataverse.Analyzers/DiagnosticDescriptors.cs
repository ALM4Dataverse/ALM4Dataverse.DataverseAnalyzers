using Microsoft.CodeAnalysis;

namespace Dataverse.Analyzers;

internal static class DiagnosticDescriptors
{
    private const string HelpBase = "https://alm4dataverse.github.io/dataverse-analyzers/stable/rules/";

    public static readonly DiagnosticDescriptor ColumnSetAllColumns = Create(
        "DV0001",
        "Avoid retrieving all columns",
        "Avoid {0}; request only the columns you need",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Using ColumnSet(true), AllColumns = true or FetchXML <all-attributes/> retrieves every column, which increases payload size and can expose columns the code does not need.");

    public static readonly DiagnosticDescriptor PreferServiceClient = Create(
        "DV0002",
        "Prefer ServiceClient over legacy clients",
        "Use Microsoft.PowerPlatform.Dataverse.Client.ServiceClient instead of legacy {0}",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "CrmServiceClient is the legacy ADAL-based .NET Framework client and OrganizationServiceProxy uses deprecated WS-Trust authentication. New and cross-platform Dataverse clients should use Microsoft.PowerPlatform.Dataverse.Client.ServiceClient.");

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
        "Update plugin registrations need effective filtering attributes",
        "Plugin registration for '{0}' has ineffective filtering attributes: {1}",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Without filtering attributes, an Update plugin step runs on every update to the table. Filtering attributes limit execution to updates whose payload includes the selected columns. Do not use missing/empty attributes, '*', or the table primary key, which is always included in updates.");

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

    public static readonly DiagnosticDescriptor QueryInsideLoop = Create(
        "DV0008",
        "Avoid Dataverse queries inside loops",
        "Avoid '{0}' inside a loop; fetch related records in a single query instead",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Calling Retrieve, RetrieveMultiple or Execute for each iteration causes N+1 round trips. Fetch the records in one query and look them up in memory.");

    public static readonly DiagnosticDescriptor LeadingWildcardFilter = Create(
        "DV0009",
        "Avoid leading wildcard filters",
        "Avoid leading wildcard filter '{0}'; it prevents index use and is throttled by Dataverse",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Filter values beginning with a wildcard, and suffix-only operators such as ends-with, force Dataverse to scan the table. Dataverse heavily throttles these queries and returns timeout errors.");

    public static readonly DiagnosticDescriptor DynamicQueryString = Create(
        "DV0010",
        "Avoid dynamic FetchXML or OData queries",
        "Avoid building {0} from dynamic string values; use constant queries, safe builders or escaping helpers",
        "Dataverse.Security",
        DiagnosticSeverity.Warning,
        "Interpolating or concatenating unescaped values into FetchXML or OData changes query syntax and can allow query injection. Build XML with XElement/XDocument, use fixed queries with typed filters, or pass values through recognised escaping helpers.");

    public static readonly DiagnosticDescriptor NullableAttributeDereference = Create(
        "DV0011",
        "Check nullable attribute values before dereference",
        "Check the result of GetAttributeValue<{0}> for null before dereferencing '{1}'",
        "Dataverse.Reliability",
        DiagnosticSeverity.Warning,
        "Entity.GetAttributeValue<T> returns the default value when an attribute is missing, which is null for reference types such as EntityReference, OptionSetValue and string. Dereferencing the result without a null check causes NullReferenceException.");

    public static readonly DiagnosticDescriptor HardCodedGuid = Create(
        "DV0012",
        "Avoid hard-coded GUIDs",
        "Avoid hard-coded GUID '{0}'; load environment-specific IDs from configuration or use an alternate key",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "Record, user, team, queue and other environment-specific GUIDs differ between Dataverse environments. Hard-coded GUIDs work in one environment and break after solution deployment.");

    public static readonly DiagnosticDescriptor DeprecatedUpdateMessage = Create(
        "DV0013",
        "Avoid deprecated update message requests",
        "Avoid deprecated '{0}'; use Update or UpdateRequest instead",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "Microsoft deprecated specialized update messages such as AssignRequest and SetStateRequest. Perform those updates through IOrganizationService.Update or UpdateRequest.");

    public static readonly DiagnosticDescriptor UpdateRetrievedEntity = Create(
        "DV0014",
        "Only update changed attributes",
        "Only include changed attributes when calling Update; do not pass an entity returned from Retrieve or RetrieveMultiple",
        "Dataverse.Design",
        DiagnosticSeverity.Warning,
        "Passing a retrieved entity back to Update marks every retrieved column as changed, triggering unwanted business logic and auditing. Create a new Entity with only the changed attributes.");

    public static readonly DiagnosticDescriptor InconsistentPaging = Create(
        "DV0015",
        "Configure paging and Distinct consistently",
        "Query paging or Distinct configuration is inconsistent: {0}",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Distinct queries require an explicit order for deterministic paging, TopCount/top must not be combined with paging, and ReturnTotalRecordCount cannot be requested together with TopCount.");

    public static readonly DiagnosticDescriptor AppDomainEventSubscription = Create(
        "DV0113",
        "Avoid AppDomain event subscriptions in plugins",
        "Avoid subscribing to AppDomain.{0} inside a plugin or workflow",
        "Dataverse.Reliability",
        DiagnosticSeverity.Error,
        "Microsoft states that plugin logic should not rely on AppDomain events or properties. Registering for AppDomain events can fail and leak plugin instances cached by Dataverse.");

    public static readonly DiagnosticDescriptor PluginImageAllColumns = Create(
        "DV0114",
        "Plugin entity images must select explicit columns",
        "Plugin entity image '{0}' does not declare explicit attributes; select only the columns the logic needs",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Selecting all columns for a pre- or post-image retrieves and serializes every column on every plugin execution. Register only the columns the plugin reads.");

    public static readonly DiagnosticDescriptor SwallowedPluginException = Create(
        "DV0115",
        "Do not swallow exceptions in plugins",
        "Catch block swallows exceptions; trace the failure and rethrow or throw InvalidPluginExecutionException",
        "Dataverse.Reliability",
        DiagnosticSeverity.Warning,
        "Dataverse cannot safely swallow a failed data operation inside a plugin transaction. Trace the failure and rethrow or throw InvalidPluginExecutionException.");

    public static readonly DiagnosticDescriptor PluginUsesTracing = Create(
        "DV0116",
        "Use ITracingService in plugins",
        "Plugin class '{0}' does not use ITracingService.Trace; add diagnostic tracing for failures",
        "Dataverse.Usage",
        DiagnosticSeverity.Info,
        "ITracingService writes to the Plugin Trace Log and is the supported way to diagnose sandboxed plugin failures. Continue to use it even when Application Insights ILogger is configured.");

    public static readonly DiagnosticDescriptor SystemServiceContext = Create(
        "DV0117",
        "Avoid SYSTEM service context by default",
        "CreateOrganizationService(null) runs as the SYSTEM user; pass context.UserId unless elevation is deliberate",
        "Dataverse.Security",
        DiagnosticSeverity.Warning,
        "Passing null to IOrganizationServiceFactory.CreateOrganizationService creates a service that runs as the Dataverse SYSTEM user and bypasses caller privileges. Use context.UserId unless elevation is explicitly reviewed.");

    public static readonly DiagnosticDescriptor PluginSelfUpdate = Create(
        "DV0118",
        "Avoid updating the triggering record in plugins",
        "Avoid calling Update on the triggering record inside a plugin; mutate Target in PreOperation or use images and guarded logic",
        "Dataverse.Performance",
        DiagnosticSeverity.Warning,
        "Calling Update on the record that triggered the plugin adds a second write, fires Update steps again and can cause recursion. Mutate Target in PreOperation where possible.");

    public static readonly DiagnosticDescriptor RetrieveTriggeringRecord = Create(
        "DV0119",
        "Avoid retrieving the triggering record instead of using images",
        "Avoid retrieving the triggering record inside a plugin; use Target or an entity image when it contains the values you need",
        "Dataverse.Performance",
        DiagnosticSeverity.Info,
        "A Retrieve call inside a plugin adds a round trip. Target contains submitted values and registered pre-/post-images contain snapshots without an extra database read.");

    public static readonly DiagnosticDescriptor DataverseWebApiInPlugin = Create(
        "DV0120",
        "Avoid calling Dataverse Web API from plugins",
        "Avoid '{0}' inside a plugin or workflow; use IOrganizationServiceFactory and the organization service",
        "Dataverse.Reliability",
        DiagnosticSeverity.Warning,
        "Plugins must use the organization service obtained from IOrganizationServiceFactory. Microsoft states that the Web API and self-authentication are not supported inside plugins.");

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
