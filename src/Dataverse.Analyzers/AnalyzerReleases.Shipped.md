; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 0.2.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DV0001 | Dataverse.Performance | Warning | Avoid retrieving all columns
DV0002 | Dataverse.Design | Warning | Prefer ServiceClient over legacy clients
DV0003 | Dataverse.Security | Error | Avoid secrets in connection strings
DV0004 | Dataverse.Design | Warning | Avoid hard-coded Dataverse URLs
DV0005 | Dataverse.Reliability | Warning | Dispose ServiceClient instances
DV0006 | Dataverse.Performance | Info | Avoid RetrieveAsIfPublished
DV0007 | Dataverse.Design | Warning | Use generated column names in QueryExpression
DV0008 | Dataverse.Performance | Warning | Avoid Dataverse queries inside loops
DV0009 | Dataverse.Performance | Warning | Avoid leading wildcard filters
DV0010 | Dataverse.Security | Warning | Avoid dynamic FetchXML or OData queries
DV0011 | Dataverse.Reliability | Warning | Check nullable attribute values before dereference
DV0012 | Dataverse.Design | Warning | Avoid hard-coded GUIDs
DV0013 | Dataverse.Design | Warning | Avoid deprecated update message requests
DV0014 | Dataverse.Design | Warning | Only update changed attributes
DV0015 | Dataverse.Performance | Warning | Configure paging and Distinct consistently
DV0101 | Dataverse.Design | Error | IPlugin implementations must be stateless
DV0102 | Dataverse.Reliability | Error | Avoid parallel execution in plugins and workflows
DV0103 | Dataverse.Performance | Warning | Avoid batch requests in plugins and workflows
DV0104 | Dataverse.Reliability | Error | Avoid file I/O in plugins and workflows
DV0105 | Dataverse.Usage | Warning | Avoid console output in plugins and workflows
DV0106 | Dataverse.Usage | Warning | Use InvalidPluginExecutionException
DV0107 | Dataverse.Performance | Warning | Check IPluginExecutionContext.Depth
DV0108 | Dataverse.Performance | Warning | Set HttpClient timeout in plugins and workflows
DV0109 | Dataverse.Performance | Warning | Disable HTTP keep-alive in plugins and workflows
DV0110 | Dataverse.Performance | Warning | Update plugin registrations need effective filtering attributes
DV0111 | Dataverse.Performance | Warning | Avoid plugin registration on Retrieve and RetrieveMultiple
DV0112 | Dataverse.Reliability | Warning | Avoid blocking async calls in plugins and workflows
DV0113 | Dataverse.Reliability | Error | Avoid AppDomain event subscriptions in plugins
DV0114 | Dataverse.Performance | Warning | Plugin entity images must select explicit columns
DV0115 | Dataverse.Reliability | Warning | Do not swallow exceptions in plugins
DV0116 | Dataverse.Usage | Info | Use ITracingService in plugins
DV0117 | Dataverse.Security | Warning | Avoid SYSTEM service context by default
DV0118 | Dataverse.Performance | Warning | Avoid updating the triggering record in plugins
DV0119 | Dataverse.Performance | Info | Avoid retrieving the triggering record instead of using images
DV0120 | Dataverse.Reliability | Warning | Avoid calling Dataverse Web API from plugins
