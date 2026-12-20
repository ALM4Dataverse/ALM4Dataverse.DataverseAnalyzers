<img src="https://raw.githubusercontent.com/ALM4Dataverse/ALM4Dataverse.DataverseAnalyzers/main/logo.svg" alt="ALM4Dataverse.DataverseAnalyzers" width="420">

# ALM4Dataverse.DataverseAnalyzers

Roslyn analyzers for Microsoft Dataverse plug-ins, custom workflow activities and .NET applications that use the Dataverse SDK, including the modern `Microsoft.PowerPlatform.Dataverse.Client` (`ServiceClient`) package.

The package focuses on practical rules that catch performance, reliability, security and maintainability problems in Dataverse code. It does not modify project configuration or inject files into your repository.

The NuGet package ID is `ALM4Dataverse.DataverseAnalyzers`.

## Documentation

Full documentation is published on the ALM4Dataverse documentation site:

- [ALM4Dataverse.DataverseAnalyzers documentation](https://alm4dataverse.github.io/dataverse-analyzers/stable/)
- [All rules](https://alm4dataverse.github.io/dataverse-analyzers/stable/rules/)
- [Getting started](https://alm4dataverse.github.io/dataverse-analyzers/stable/getting-started/)
- [Configuration](https://alm4dataverse.github.io/dataverse-analyzers/stable/configuration/)

Every rule has its own page with examples, fix guidance, related rules and links to Microsoft documentation and community blogs and videos.

## Installation

### SDK-style projects (`PackageReference`)

```xml
<ItemGroup>
  <PackageReference Include="ALM4Dataverse.DataverseAnalyzers" Version="0.1.0" PrivateAssets="all" />
</ItemGroup>
```

Or add it from the command line:

```powershell
dotnet add package ALM4Dataverse.DataverseAnalyzers
```

Use `PrivateAssets="all"` so the analyzer package is not exposed as a transitive dependency to consumers of your project. The package places the analyzer under `analyzers/dotnet/cs`.

### Legacy .NET Framework projects (`packages.config`)

Install `ALM4Dataverse.DataverseAnalyzers` with the NuGet Package Manager. The package includes `tools/install.ps1`, which adds the analyzer from `analyzers/dotnet/cs` to the project's analyzer references. Uninstalling the package removes it through `tools/uninstall.ps1`.

For compiling legacy projects, use Visual Studio 2022 17.8 or newer, or the .NET SDK 8 or newer. The analyzer targets `netstandard2.0` and references `Microsoft.CodeAnalysis.CSharp` 4.8.0.

## Rules

| Rule | Title | Default severity | Applies to |
| --- | --- | --- | --- |
| [DV0001](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0001/) | Avoid retrieving all columns | Warning | Plug-ins, workflows and .NET clients |
| [DV0002](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0002/) | Prefer ServiceClient over CrmServiceClient | Warning | .NET clients |
| [DV0003](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0003/) | Avoid secrets in connection strings | Error | Plug-ins, workflows and .NET clients |
| [DV0004](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0004/) | Avoid hard-coded Dataverse URLs | Warning | Plug-ins, workflows and .NET clients |
| [DV0005](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0005/) | Dispose ServiceClient instances | Warning | .NET clients |
| [DV0006](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0006/) | Avoid RetrieveAsIfPublished | Info | Plug-ins, workflows and .NET clients |
| [DV0007](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0007/) | Use generated column names in QueryExpression | Warning | Plug-ins, workflows and .NET clients |
| [DV0101](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0101/) | IPlugin implementations must be stateless | Error | Plug-ins |
| [DV0102](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0102/) | Avoid parallel execution in plugins and workflows | Error | Plug-ins and workflows |
| [DV0103](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0103/) | Avoid batch requests in plugins and workflows | Warning | Plug-ins and workflows |
| [DV0104](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0104/) | Avoid file I/O in plugins and workflows | Error | Plug-ins and workflows |
| [DV0105](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0105/) | Avoid console output in plugins and workflows | Warning | Plug-ins and workflows |
| [DV0106](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0106/) | Use InvalidPluginExecutionException | Warning | Plug-ins and workflows |
| [DV0107](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0107/) | Check IPluginExecutionContext.Depth | Warning | Plug-ins |
| [DV0108](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0108/) | Set HttpClient timeout in plugins and workflows | Warning | Plug-ins and workflows |
| [DV0109](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0109/) | Disable HTTP keep-alive in plugins and workflows | Warning | Plug-ins and workflows |
| [DV0110](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0110/) | Update plugin registrations need filtering attributes | Warning | Plug-in registration attributes |
| [DV0111](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0111/) | Avoid plugin registration on Retrieve and RetrieveMultiple | Warning | Plug-in registration attributes |
| [DV0112](https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/dv0112/) | Avoid blocking async calls in plugins and workflows | Warning | Plug-ins and workflows |

## Configuration

Each rule can be configured in `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.DV0001.severity = warning
dotnet_diagnostic.DV0003.severity = error
dotnet_diagnostic.DV0107.severity = none
```

Category-level configuration is also available for `Dataverse.Performance`, `Dataverse.Design`, `Dataverse.Security`, `Dataverse.Reliability` and `Dataverse.Usage`:

```ini
[*.cs]
dotnet_analyzer_diagnostic.category-Dataverse.Performance.severity = warning
```

See the [configuration guide](https://alm4dataverse.github.io/dataverse-analyzers/stable/configuration/) for suppression examples and guidance.

## Scope and compatibility

- Supports C# projects using the Dataverse SDK (`Microsoft.Xrm.Sdk`) and `Microsoft.PowerPlatform.Dataverse.Client`.
- Works with SDK-style projects and legacy .NET Framework projects using `packages.config`.
- Does not download or inspect Dataverse metadata; rules operate on source and semantic symbols only.
- Does not add, change or generate repository configuration files.
- Plug-in and workflow rules activate only for classes implementing `Microsoft.Xrm.Sdk.IPlugin` or workflow activity classes derived from `System.Activities.Activity`, `CodeActivity` or `NativeActivity`.

## Building and testing

Run these commands from the repository root with the .NET SDK installed:

```powershell
dotnet build Dataverse.Analyzers.sln
dotnet test Dataverse.Analyzers.sln
dotnet pack src/Dataverse.Analyzers/Dataverse.Analyzers.csproj -c Release -o artifacts
```

The documentation pages live under `docs/`. The test suite verifies that every diagnostic has a documentation page, that every help link points to the versioned documentation site, and that every rule page links to both Microsoft documentation and community resources.

## Contributing

Rule pages must explain what the analyzer detects, why it matters, how to fix it, related rules and verified sources. Include at least one Microsoft Learn reference and at least one community blog, video or project for each rule. Use reserved example values and never include real tenant, environment or user identifiers.

## License

MIT. See [LICENSE](LICENSE).
