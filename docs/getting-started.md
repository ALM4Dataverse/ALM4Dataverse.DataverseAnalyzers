---
title: "C# and .NET analyzers"
description: "Install ALM4Dataverse.DataverseAnalyzers in SDK-style and legacy .NET projects, verify rules run in your build and find the right rule reference."
---

<img src="images/logo.svg" alt="ALM4Dataverse.DataverseAnalyzers" width="420">

# C# and .NET analyzers

ALM4Dataverse.DataverseAnalyzers is a Roslyn analyzer package for C# projects that extend or integrate with Microsoft Dataverse. It combines rules for plug-ins and custom workflow activities with rules for .NET applications that use the Dataverse SDK and `Microsoft.PowerPlatform.Dataverse.Client` (`ServiceClient`). For JavaScript, TypeScript and React projects, use the companion [ESLint preset](javascript.md).

The NuGet package ID is `ALM4Dataverse.DataverseAnalyzers`.

> [!NOTE]
> These analyzers are standalone and can be used in any .NET Dataverse project without ALM4Dataverse. When `staticAnalysis.enforce = $true` is enabled, the ALM4Dataverse project automatically enforces that the recommended analyzers are used by detected projects. See [Recommended Static Analysis](https://alm4dataverse.github.io/stable/setup/static-analysis/).

The package runs during compilation and in the IDE. It does not inject or edit project files, `.editorconfig` files or generated code.

## Requirements

- Visual Studio 2022 17.8 or newer, or the .NET SDK 8 or newer, so the compiler host supports the Roslyn 4.8 API used by the analyzer.
- A C# project that references Dataverse SDK types when using Dataverse-specific rules.
- For plug-in and workflow rules, classes implementing `Microsoft.Xrm.Sdk.IPlugin` or deriving from `System.Activities.Activity`, `CodeActivity` or `NativeActivity`.

The analyzer assembly targets `netstandard2.0`, so it can be consumed by both modern .NET projects and legacy .NET Framework projects.

## Install with `PackageReference`

Add the package to the project that contains your plug-in, workflow or client code:

```xml
<ItemGroup>
  <PackageReference Include="ALM4Dataverse.DataverseAnalyzers" Version="0.2.0" PrivateAssets="all" />
</ItemGroup>
```

Or run:

```powershell
dotnet add package ALM4Dataverse.DataverseAnalyzers
```

`PrivateAssets="all"` keeps the analyzer package from flowing to projects that reference your library. The package delivers its analyzer under `analyzers/dotnet/cs`.

## Install in a legacy `packages.config` project

Install `ALM4Dataverse.DataverseAnalyzers` from the NuGet Package Manager in Visual Studio. The package contains `tools/install.ps1`, which registers the analyzer under `analyzers/dotnet/cs` with the project. The matching `tools/uninstall.ps1` removes the analyzer reference when the package is uninstalled.

No other package installation step is needed for the analyzer to start reporting rules.

## Check that the analyzer is running

Build the project. Diagnostics appear in the Error List or build output with IDs in the `DV` series, for example:

```text
warning DV0001: Avoid ColumnSet(true); request only the columns you need
error DV0101: Avoid assigning to plugin member 'state' during plugin execution
```

To make a rule fail the build in CI, raise its severity in [Configuration](configuration.md):

```ini
[*.cs]
dotnet_diagnostic.DV0003.severity = error
```

If the project uses `TreatWarningsAsErrors`, warnings already fail the build. If you want only specific rules to fail, keep warnings enabled generally and promote individual rule IDs in `.editorconfig`.

## Find the right rule

The [rule reference](rules/index.md) lists every rule with its default severity and scope. Each rule page contains:

- the code patterns the analyzer detects and representative examples;
- why the pattern matters for Dataverse performance, reliability, security or maintainability;
- preferred fixes and acceptable exceptions;
- related rules and configuration guidance; and
- links to Microsoft documentation and community blogs and videos.

Start with the plug-in and workflow rules if your project is a Dataverse plug-in assembly:

- [DV0101: IPlugin implementations must be stateless](rules/dv0101.md)
- [DV0102: Avoid parallel execution in plugins and workflows](rules/dv0102.md)
- [DV0103: Avoid batch requests in plugins and workflows](rules/dv0103.md)
- [DV0110: Update plugin registrations need effective filtering attributes](rules/dv0110.md)
- [DV0113: Avoid AppDomain event subscriptions in plugins](rules/dv0113.md)
- [DV0115: Do not swallow exceptions in plugins](rules/dv0115.md)
- [DV0118: Avoid updating the triggering record in plugins](rules/dv0118.md)

Start with the client and query rules if your project is a .NET application or plugin that queries Dataverse:

- [DV0001: Avoid retrieving all columns](rules/dv0001.md)
- [DV0002: Prefer ServiceClient over legacy clients](rules/dv0002.md)
- [DV0003: Avoid secrets in connection strings](rules/dv0003.md)
- [DV0005: Dispose ServiceClient instances](rules/dv0005.md)
- [DV0008: Avoid Dataverse queries inside loops](rules/dv0008.md)
- [DV0010: Avoid dynamic FetchXML or OData queries](rules/dv0010.md)

## What the analyzer does not do

- It does not inspect your Dataverse environment, solution metadata or plugin registration records stored outside source code. Registration rules analyze `CrmPluginRegistration` attributes in source.
- It does not change project files, add package references or generate configuration.
- It is not a replacement for Microsoft's Dataverse best-practice reviews, solution checker, code review or runtime testing.
- Rules are heuristic where source analysis cannot know the full runtime picture. Each rule page explains known limits and how to suppress a finding with a justification.
