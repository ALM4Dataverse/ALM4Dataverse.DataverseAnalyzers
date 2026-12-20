# Real-world validation

Before releasing the 0.2.0 rules we ran the analyzer package and ESLint preset against public GitHub repositories. Third-party source was downloaded only into a temporary directory and was not added to this repository.

## C# validation set

The Roslyn analyzers were run in batches over public C# source with real Dataverse SDK reference assemblies (`Microsoft.CrmSdk.CoreAssemblies`, `Microsoft.CrmSdk.XrmTooling.CoreAssembly` and `Microsoft.PowerPlatform.Dataverse.Client`).

| Repository | Revision | Files | Result highlights |
| --- | --- | --- | --- |
| `microsoft/PowerApps-Samples` (`dataverse/orgsvc`, `dataverse/webapi`, `component-framework`, `portals`, `model-driven-apps`) | `81d1364` | 1,121 `.cs` files | New rule hits: `DV0008` 48, `DV0009` 6, `DV0010` 30, `DV0011` 12, `DV0012` 64, `DV0013` 26, `DV0014` 9, `DV0015` 2, `DV0116` 2 |
| `softchief/Sample-Plugin-Codes` | `32c29ee` | 1 `.cs` file | `DV0107` and `DV0116` on a simple plugin sample |
| `Rajarajan-S/Csharp_Plugins_D365` | `cac3f0f` | 4 `.cs` files | `DV0107` on plugin classes |
| `OfficeDev/Project-Dataverse-Plugin-Sample` | `3c61e08` | 2 `.cs` files | `DV0107` on a plugin class |

The PowerApps samples contain deliberate anti-pattern demonstrations and older sample patterns, so findings are expected there. They exercised the new query, GUID, deprecated-message, update, paging and tracing rules against real Dataverse SDK usage.

### Tuning from the C# run

- `DV0012` initially reported `[assembly: Guid("...")]` values from `AssemblyInfo.cs` as hard-coded Dataverse IDs. The analyzer now ignores GUID attributes such as `GuidAttribute`, reducing findings on the samples from 193 to 64 while retaining real hard-coded data IDs.
- `DV0010` initially flagged `baseUrl + "?$select=..."` expressions where the dynamic value was only the URL prefix. The analyzer now treats dynamic segments before the first FetchXML/OData marker as prefix text rather than an embedded query value, reducing sample findings from 38 to 30.

## JavaScript validation set

The published ESLint preset was run over public JavaScript and TypeScript repositories with the local `@alm4dataverse/dataverse-analyzers` preset.

| Repository | Revision | Files | Result highlights |
| --- | --- | --- | --- |
| `microsoft/PowerApps-Samples` | `81d1364` | 138 `.js/.ts` files | `no-hardcoded-guid` 6, `no-leading-wildcard-filter` 5, `no-unsafe-fetchxml` 11, `no-unsafe-odata-query` 48 |
| `AleksandrRogov/DynamicsWebApi` | `2f41311` | 104 `.js/.ts` files | `no-unsafe-fetchxml` 10, `no-unsafe-odata-query` 123 |
| `JimDaly/CRMJSWebAPIServiceUtil` | `bbf0277` | 22 `.js/.ts` files | `no-leading-wildcard-filter` 6, `no-unsafe-fetchxml` 6, `no-unsafe-odata-query` 64 |
| `Rajarajan-S/Web-resources-using-JavaScript-for-Dynamics-365` | `0264878` | 9 `.js/.ts` files | `require-form-context-guard` 17 across real form scripts |
| `XRM-OSS/Xrm-WebApi-Client` | `82afb21` | 18 `.js/.ts` files | `no-leading-wildcard-filter` 3, `no-unsafe-fetchxml` 6, `no-unsafe-odata-query` 52 |
| `joenewstrom/simpleXrm` | `9aebc12` | 8 `.js/.ts` files | `no-unsafe-fetchxml` 10, `no-unsafe-odata-query` 17 |
| `scottdurow/dataverse-ify` | `0c8321d` | 304 `.js/.ts` files | `no-hardcoded-guid` 1, `no-unsafe-fetchxml` 5, `no-unsafe-odata-query` 10 |

The scanned sample and library repositories did not contain direct `Xrm.WebApi` query loops or retrieve calls without `$select`, so the positive paths for `no-query-in-loop` and `require-query-select` are covered by the package unit tests; a real `Xrm.WebApi.retrieveRecord` call with `$select` in the Rajarajan-S repository produced no false positive.

## Regression expectations

When changing an analyzer or ESLint rule, rerun unit tests and repeat a scan over at least one large official sample repository and one community repository. Review false positives from framework attributes, generated files, base URLs and helper wrappers before updating the rule or documenting a suppression.
