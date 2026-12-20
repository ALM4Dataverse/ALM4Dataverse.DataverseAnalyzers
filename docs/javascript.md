---
title: "JavaScript and TypeScript"
description: "Use the @alm4dataverse/dataverse-analyzers ESLint preset for Dataverse JavaScript, TypeScript and React projects."
---

<img src="images/logo.svg" alt="ALM4Dataverse.DataverseAnalyzers" width="420">

# JavaScript and TypeScript

`@alm4dataverse/dataverse-analyzers` is the JavaScript/TypeScript counterpart to the .NET Roslyn analyzers. It is a thin ESLint flat-config preset that composes existing configs and plugins instead of reimplementing their rules.

The package includes:

- `@eslint/js` recommended rules
- `typescript-eslint` recommended rules
- `eslint-plugin-react-hooks` recommended rules
- `@microsoft/eslint-plugin-power-apps` Power Apps checker rules
- Dataverse query safety, N+1, column selection, form guard and hard-coded GUID rules

It does not modify project files or inject configuration.

> [!NOTE]
> This preset is standalone and can be used in any JavaScript or TypeScript Dataverse project without ALM4Dataverse. When `staticAnalysis.enforce = $true` is enabled, the ALM4Dataverse project automatically enforces that the recommended ESLint preset is configured for detected npm projects. See [Recommended Static Analysis](https://alm4dataverse.github.io/stable/setup/static-analysis/).

## Requirements

- Node.js 20.19 or newer
- ESLint 10
- TypeScript 5.9 or newer and below 6.1
- npm project using ESLint flat config

## Install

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

## Configure ESLint

Create `eslint.config.mjs` beside `package.json`:

```javascript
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

Run `npm run lint` locally and in any project-specific workflow.

The preset ignores `node_modules`, `dist`, `build`, `out`, `bin`, `obj` and `generated` folders and `*.min.js` files by default. It applies to `.js`, `.mjs`, `.cjs`, `.jsx`, `.ts` and `.tsx` files and recognizes the `Xrm` and `ComponentFramework` globals used by Dataverse client scripts.

## Rules and options

The preset adds these Dataverse-specific rules:

| Rule | Default | Purpose |
| --- | --- | --- |
| `@alm4dataverse/no-unsafe-fetchxml` | Error | Flags unescaped dynamic values in FetchXML strings |
| `@alm4dataverse/no-unsafe-odata-query` | Error | Flags unescaped dynamic values in OData query strings and API URLs |
| `@alm4dataverse/no-query-in-loop` | Warn | Flags `Xrm.WebApi` calls inside loops or iteration callbacks |
| `@alm4dataverse/no-leading-wildcard-filter` | Warn | Flags leading wildcard filters in FetchXML and OData strings |
| `@alm4dataverse/require-query-select` | Warn | Requires `$select` or explicit FetchXML attributes in retrieve calls |
| `@alm4dataverse/require-form-context-guard` | Warn | Requires null guards for `getAttribute` and `getControl` results |
| `@alm4dataverse/no-hardcoded-guid` | Warn | Flags hard-coded GUID literals outside tests |

See the [JavaScript and TypeScript rules](javascript-rules.md) page for their defaults, safe helper names, configuration options, examples and override syntax.

## Relationship to ALM4Dataverse

Projects can consume the preset directly from npm or copy the reviewed preset files into `static-analysis/eslint/` when they need a repository-owned copy. The preset uses the same rule names and defaults as the ALM4Dataverse npm/JavaScript static-analysis recommendation, so existing overrides and copied configurations can migrate without changing rule IDs.

## Relationship to the .NET analyzers

The npm preset covers JavaScript, TypeScript and React client code. Use the [C# and .NET analyzers](getting-started.md) for C# plug-ins, workflow activities and .NET applications that use the Dataverse SDK or `ServiceClient`.
