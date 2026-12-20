---
title: "Roslyn rules"
description: "Browse every C# and .NET Roslyn rule in ALM4Dataverse.DataverseAnalyzers by ID, default severity and scope, with links to detailed explanations and community sources."
---

# Roslyn rules

Every diagnostic in the C# and .NET package has a dedicated page with examples, fix guidance, configuration notes, related rules and external sources. Help links on diagnostics open the matching page on the versioned documentation site.

For the JavaScript and TypeScript preset rules, see [JavaScript rules and options](../javascript-rules.md).

## Client and query rules

| Rule | Title | Default severity | Category | Applies to |
| --- | --- | --- | --- | --- |
| [DV0001](dv0001.md) | Avoid retrieving all columns | Warning | Performance | Plug-ins, workflows and .NET clients |
| [DV0002](dv0002.md) | Prefer ServiceClient over CrmServiceClient | Warning | Design | .NET clients |
| [DV0003](dv0003.md) | Avoid secrets in connection strings | Error | Security | Plug-ins, workflows and .NET clients |
| [DV0004](dv0004.md) | Avoid hard-coded Dataverse URLs | Warning | Design | Plug-ins, workflows and .NET clients |
| [DV0005](dv0005.md) | Dispose ServiceClient instances | Warning | Reliability | .NET clients |
| [DV0006](dv0006.md) | Avoid RetrieveAsIfPublished | Info | Performance | Plug-ins, workflows and .NET clients |
| [DV0007](dv0007.md) | Use generated column names in QueryExpression | Warning | Design | Plug-ins, workflows and .NET clients |

## Plug-in and workflow rules

| Rule | Title | Default severity | Category | Applies to |
| --- | --- | --- | --- | --- |
| [DV0101](dv0101.md) | IPlugin implementations must be stateless | Error | Design | Plug-in classes |
| [DV0102](dv0102.md) | Avoid parallel execution in plugins and workflows | Error | Reliability | Plug-ins and workflows |
| [DV0103](dv0103.md) | Avoid batch requests in plugins and workflows | Warning | Performance | Plug-ins and workflows |
| [DV0104](dv0104.md) | Avoid file I/O in plugins and workflows | Error | Reliability | Plug-ins and workflows |
| [DV0105](dv0105.md) | Avoid console output in plugins and workflows | Warning | Usage | Plug-ins and workflows |
| [DV0106](dv0106.md) | Use InvalidPluginExecutionException | Warning | Usage | Plug-ins and workflows |
| [DV0107](dv0107.md) | Check IPluginExecutionContext.Depth | Warning | Performance | Plug-in classes |
| [DV0108](dv0108.md) | Set HttpClient timeout in plugins and workflows | Warning | Performance | Plug-ins and workflows |
| [DV0109](dv0109.md) | Disable HTTP keep-alive in plugins and workflows | Warning | Performance | Plug-ins and workflows |
| [DV0110](dv0110.md) | Update plugin registrations need filtering attributes | Warning | Performance | `CrmPluginRegistration` attributes |
| [DV0111](dv0111.md) | Avoid plugin registration on Retrieve and RetrieveMultiple | Warning | Performance | `CrmPluginRegistration` attributes |
| [DV0112](dv0112.md) | Avoid blocking async calls in plugins and workflows | Warning | Reliability | Plug-ins and workflows |

## Rule scopes

The client and query rules run on any C# code where the relevant Dataverse SDK types are used. The plug-in and workflow rules activate only inside classes that implement `Microsoft.Xrm.Sdk.IPlugin` or derive from `System.Activities.Activity`, `System.Activities.CodeActivity` or `System.Activities.NativeActivity`. Registration attribute rules analyze attributes whose names contain `CrmPluginRegistration`.

See [Configuration](../configuration.md) for `.editorconfig` examples, category-wide settings and suppression guidance.
