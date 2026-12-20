---
title: "C# and .NET configuration"
description: "Configure ALM4Dataverse.DataverseAnalyzers rule severities, categories and suppressions in .editorconfig, project files and source code."
---

# C# and .NET configuration

ALM4Dataverse.DataverseAnalyzers uses standard Roslyn analyzer configuration. You can set severities per rule or per category in `.editorconfig`, suppress individual findings in source, and choose which rules are active for different projects. For ESLint rule configuration, see [JavaScript rules and options](javascript-rules.md).

## Set rule severity in `.editorconfig`

Place an `.editorconfig` file at the repository root or next to the project:

```ini
root = true

[*.cs]
dotnet_diagnostic.DV0001.severity = warning
dotnet_diagnostic.DV0003.severity = error
dotnet_diagnostic.DV0107.severity = suggestion
dotnet_diagnostic.DV0112.severity = none
```

Valid severities are `error`, `warning`, `suggestion` (equivalent to info), `silent` and `none`. Use `none` to turn a rule off, for example when a project has reviewed the pattern and accepted the trade-off.

The default severity for each rule is listed in the [rule reference](rules/index.md). Default severities are also exposed on each rule page.

## Configure a whole category

Rules use one of five categories:

| Category | Focus |
| --- | --- |
| `Dataverse.Performance` | Query cost, unnecessary plugin execution and call latency |
| `Dataverse.Design` | API choice, generated metadata constants and stateless plugin design |
| `Dataverse.Security` | Credentials and secrets in source |
| `Dataverse.Reliability` | Disposal, unsupported concurrency, sandbox restrictions and deadlock risk |
| `Dataverse.Usage` | Diagnostics and error surfacing in plug-ins and workflows |

Configure every rule in a category with the Roslyn category setting:

```ini
[*.cs]
dotnet_analyzer_diagnostic.category-Dataverse.Performance.severity = warning
dotnet_analyzer_diagnostic.category-Dataverse.Security.severity = error
```

An individual `dotnet_diagnostic.<ID>.severity` entry takes precedence over a category entry.

## Suppress a finding in source

Prefer fixing the underlying issue. When a finding is intentional, suppress the smallest scope and add a justification.

Using a preprocessor directive:

```csharp
#pragma warning disable DV0107 // Guarded by the shared plugin base class.
public sealed class AccountPostUpdate : PluginBase
{
}
#pragma warning restore DV0107
```

Using an attribute on a type or member:

```csharp
using System.Diagnostics.CodeAnalysis;

[SuppressMessage(
    "Dataverse.Performance",
    "DV0107",
    Justification = "The base workflow guards recursion before this Execute method runs.")]
public sealed class AccountPostUpdate : IPlugin
{
    public void Execute(IServiceProvider serviceProvider) { }
}
```

Using `NoWarn` in a project file:

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);DV0112</NoWarn>
</PropertyGroup>
```

Use project-wide suppression only after reviewing every affected site. If you need a finding to remain visible but not break a build, keep it as a warning and use `WarningsNotAsErrors` instead:

```xml
<PropertyGroup>
  <WarningsNotAsErrors>$(WarningsNotAsErrors);DV0107</WarningsNotAsErrors>
</PropertyGroup>
```

## Suppression guidance for heuristic rules

Some source-only rules cannot see the whole application and are intentionally conservative:

- [DV0107](rules/dv0107.md) checks whether a concrete `IPlugin` class mentions `Depth`. Suppress it on classes that cannot recurse, or where recursion is handled by a shared base class or helper.
- [DV0108](rules/dv0108.md) and [DV0109](rules/dv0109.md) inspect direct `HttpClient` creation and local configuration. If a factory or helper configures timeout and keep-alive, suppress them around the factory call or disable them for that project with a documented reason.
- [DV0008](rules/dv0008.md) flags direct Dataverse service calls inside loops. It excludes recognised paging loops and does not perform interprocedural analysis; suppress it when a loop intentionally processes records one at a time.
- [DV0012](rules/dv0012.md) flags GUID literals outside test-looking paths. Use `dotnet_diagnostic.DV0012.allowed_guids` in `.editorconfig` for reviewed fixed platform IDs instead of repeating suppressions.
- [DV0014](rules/dv0014.md) follows local initialisers from `Retrieve`/`RetrieveMultiple` to `Update`. Suppress it where a synchronisation job intentionally refreshes every mapped column.
- [DV0015](rules/dv0015.md) checks explicit `QueryExpression` and FetchXML paging/`Distinct` combinations. Suppress it when a shared query builder adds ordering after the creation site.
- [DV0110](rules/dv0110.md), [DV0111](rules/dv0111.md) and [DV0114](rules/dv0114.md) analyze `CrmPluginRegistration` attributes in source. Registration configured elsewhere is not checked; see the rule pages for details.
- [DV0112](rules/dv0112.md) warns on blocking task calls in plug-ins and workflows. Microsoft's synchronous plug-in sample uses `GetAwaiter().GetResult()` for external HTTP calls. If you follow that pattern with a short timeout and disabled keep-alive, suppress the rule locally with a justification, or move the asynchronous work out of the pipeline.
- [DV0115](rules/dv0115.md) flags catch blocks with no rethrow in their own body. A catch that calls a helper which throws is still reported; suppress after review if that helper guarantees failure propagation.
- [DV0116](rules/dv0116.md) is an informational check for direct plug-in classes that never reference `ITracingService.Trace`. Suppress it when tracing is handled by a shared base class or helper.
- [DV0119](rules/dv0119.md) is informational and suggests `Target` or images instead of retrieving the primary record. Suppress it when fresh state or values not present in an image are required.
- [DV0120](rules/dv0120.md) checks Dataverse Web API URL literals and authenticated client construction inside plug-ins. Suppress it only if the URL is clearly not the Dataverse Web API.

## Generated code

Analyzers configure `GeneratedCodeAnalysisFlags.None`, so rules do not report diagnostics inside generated files such as early-bound entity classes produced by `pac modelbuilder` or `CrmSvcUtil`. Diagnostics in your own partial classes and plugin classes are still reported.

Generated early-bound field constants are intended to be used with [DV0007](rules/dv0007.md); suppressing analysis in generated code does not prevent those constants from resolving in your source.

## Legacy projects

In `packages.config` projects, `tools/install.ps1` adds the analyzer to the project. After installation, all standard `.editorconfig`, `#pragma` and `SuppressMessage` options work the same way. Make sure the build uses Visual Studio 2022 17.8 or newer, or the .NET SDK 8 or newer, so the compiler can load the analyzer built against Roslyn 4.8.

For .NET Framework projects, NuGet can encrypt connection string sections in `app.config` or `web.config`. Prefer environment variables, configuration providers, Key Vault or managed identity over secrets in source; see [DV0003](rules/dv0003.md).

## Severity changes and rule IDs

Rule IDs are stable. A future release that changes a rule's default category or severity will document the change and require updating the release tracking metadata. Inspect the versioned rule page for the package version you use; the help link on each diagnostic points to that version's documentation. Use the project’s version selector on the documentation site to move between versions.
