<img src="https://raw.githubusercontent.com/ALM4Dataverse/ALM4Dataverse.DataverseAnalyzers/main/logo.svg" alt="ALM4Dataverse.DataverseAnalyzers" width="420">

# ALM4Dataverse.DataverseAnalyzers

Recommended static analysis for Microsoft Dataverse projects, with a separate package for each ecosystem:

| Ecosystem | Package | Registry | Use for |
| --- | --- | --- | --- |
| C# and .NET | [`ALM4Dataverse.DataverseAnalyzers`](https://alm4dataverse.github.io/dataverse-analyzers/stable/getting-started/) | NuGet | Plug-ins, custom workflow activities and .NET client applications that use the Dataverse SDK or `ServiceClient` |
| JavaScript, TypeScript and React | [`@alm4dataverse/dataverse-analyzers`](https://alm4dataverse.github.io/dataverse-analyzers/stable/javascript/) | npm | Web resources, PCF components, Power Apps code and other Dataverse JavaScript or TypeScript projects |

Both packages focus on practical performance, reliability, security and maintainability problems. Neither package modifies project configuration or injects files into your repository.

> [!NOTE]
> The packages are standalone and can be used in any Dataverse project without ALM4Dataverse. When `staticAnalysis.enforce = $true` is enabled, the ALM4Dataverse project automatically enforces that the recommended analyzers and ESLint preset are configured for each detected project. See [Recommended Static Analysis](https://alm4dataverse.github.io/stable/setup/static-analysis/).

## Documentation

Full documentation is published on the ALM4Dataverse documentation site:

- [Documentation home](https://alm4dataverse.github.io/dataverse-analyzers/stable/)
- [C# and .NET analyzers](https://alm4dataverse.github.io/dataverse-analyzers/stable/getting-started/)
- [Roslyn rule reference](https://alm4dataverse.github.io/dataverse-analyzers/stable/rules/)
- [C# and .NET configuration](https://alm4dataverse.github.io/dataverse-analyzers/stable/configuration/)
- [JavaScript and TypeScript ESLint preset](https://alm4dataverse.github.io/dataverse-analyzers/stable/javascript/)
- [JavaScript rule reference](https://alm4dataverse.github.io/dataverse-analyzers/stable/javascript-rules/)

## C# and .NET analyzers (Roslyn)

The NuGet package `ALM4Dataverse.DataverseAnalyzers` contains Roslyn analyzers for Dataverse plug-ins, workflow activities and .NET clients using `Microsoft.Xrm.Sdk` or `Microsoft.PowerPlatform.Dataverse.Client` (`ServiceClient`).

### Install in SDK-style projects

```xml
<ItemGroup>
  <PackageReference Include="ALM4Dataverse.DataverseAnalyzers" Version="0.1.0" PrivateAssets="all" />
</ItemGroup>
```

Or add it from the command line:

```powershell
dotnet add package ALM4Dataverse.DataverseAnalyzers
```

Use `PrivateAssets="all"` so the analyzer package is not exposed as a transitive dependency to consumers of your project.

### Install in legacy .NET Framework projects

Install `ALM4Dataverse.DataverseAnalyzers` with the NuGet Package Manager. The package includes `tools/install.ps1`, which adds the analyzer from `analyzers/dotnet/cs` to the project's analyzer references. Uninstalling the package removes it through `tools/uninstall.ps1`.

For compiling legacy projects, use Visual Studio 2022 17.8 or newer, or the .NET SDK 8 or newer. The analyzer targets `netstandard2.0` and references `Microsoft.CodeAnalysis.CSharp` 4.8.0.

### Roslyn rules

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

Each rule page contains examples, fixes, related rules and links to Microsoft documentation plus community blogs and videos.

### Roslyn configuration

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

### Roslyn scope and compatibility

- Supports C# projects using the Dataverse SDK (`Microsoft.Xrm.Sdk`) and `Microsoft.PowerPlatform.Dataverse.Client`.
- Works with SDK-style projects and legacy .NET Framework projects using `packages.config`.
- Does not download or inspect Dataverse metadata; rules operate on source and semantic symbols only.
- Plug-in and workflow rules activate only for classes implementing `Microsoft.Xrm.Sdk.IPlugin` or workflow activity classes derived from `System.Activities.Activity`, `CodeActivity` or `NativeActivity`.

## JavaScript and TypeScript (ESLint)

The npm package `@alm4dataverse/dataverse-analyzers` is a thin ESLint flat-config preset that composes existing configurations and plugins rather than reimplementing them:

- `@eslint/js` recommended rules
- `typescript-eslint` recommended rules
- `eslint-plugin-react-hooks` recommended rules
- `@microsoft/eslint-plugin-power-apps` Power Apps checker rules
- ALM4Dataverse `@alm4dataverse/no-unsafe-fetchxml` and `@alm4dataverse/no-unsafe-odata-query` rules

### Install

Requires Node.js 20.19 or newer, ESLint 10 and TypeScript 5.9 or newer.

```powershell
npm install --save-dev eslint typescript @alm4dataverse/dataverse-analyzers
```

Add a lint script to `package.json`:

```json
{
  "scripts": {
    "lint": "eslint ."
  }
}
```

### Configure ESLint

```javascript
// eslint.config.mjs
import dataverse from '@alm4dataverse/dataverse-analyzers'

export default [
    ...dataverse,
    {
        rules: {
            // Optional project-specific overrides go after the recommended preset.
        },
    },
]
```

### JavaScript rules

The preset includes two custom Dataverse rules alongside the composed rules:

- `@alm4dataverse/no-unsafe-fetchxml` - flags unescaped dynamic values in FetchXML strings.
- `@alm4dataverse/no-unsafe-odata-query` - flags unescaped dynamic values in OData queries and API URLs.

Default FetchXML sanitizers are `escapeFetchXml`, `escapeFetchXmlValue`, `escapeXml` and `encodeXml`. Default OData sanitizers are `escapeOData`, `escapeODataString`, `escapeODataValue` and `encodeOData`. Numeric and boolean coercions are accepted as safe. An explicit `sanitizers` list replaces the defaults for that rule, so include any default names your project still uses. Configure project-specific helper names after spreading the preset; see the [JavaScript rule reference](https://alm4dataverse.github.io/dataverse-analyzers/stable/javascript-rules/).

## Repository layout

| Path | Contents |
| --- | --- |
| `src/Dataverse.Analyzers` | C# Roslyn analyzer project |
| `tests/Dataverse.Analyzers.Tests` | Roslyn analyzer and documentation tests |
| `js` | `@alm4dataverse/dataverse-analyzers` ESLint preset package |
| `docs` | Source for the published C# and JavaScript documentation |

## Building and testing

Run the .NET checks from the repository root with the .NET SDK installed:

```powershell
dotnet build Dataverse.Analyzers.sln
dotnet test Dataverse.Analyzers.sln
dotnet pack src/Dataverse.Analyzers/Dataverse.Analyzers.csproj -c Release -o artifacts
```

Run the JavaScript preset checks with Node.js 20.19 or newer:

```powershell
npm --prefix js ci
npm --prefix js test
npm --prefix js pack --dry-run
```

## Contributing

Roslyn rule pages must explain what the analyzer detects, why it matters, how to fix it, related rules and verified sources. Include at least one Microsoft Learn reference and at least one community blog, video or project for each rule. Use reserved example values and never include real tenant, environment or user identifiers.

## License

MIT. See [LICENSE](LICENSE).
