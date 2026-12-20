---
title: "JavaScript and TypeScript"
description: "Use the @alm4dataverse/dataverse-analyzers ESLint preset for Dataverse JavaScript, TypeScript and React projects."
---

<img src="images/logo.svg" alt="ALM4Dataverse.DataverseAnalyzers" width="420">

# JavaScript and TypeScript

`@alm4dataverse/dataverse-analyzers` is the JavaScript/TypeScript counterpart to the .NET Roslyn analyzers. It is a thin ESLint flat-config preset that composes existing configs and plugins instead of reimplementing their rules.

It combines:

- `@eslint/js` recommended rules
- `typescript-eslint` recommended rules
- `eslint-plugin-react-hooks` recommended rules
- `@microsoft/eslint-plugin-power-apps` Power Apps checker rules
- ALM4Dataverse rules for safe FetchXML and OData query construction

It does not modify project files or inject configuration.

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

## FetchXML and OData query rules

The package includes two custom Dataverse rules:

| Rule | Purpose |
| --- | --- |
| `@alm4dataverse/no-unsafe-fetchxml` | Flags dynamic values interpolated into FetchXML strings without escaping |
| `@alm4dataverse/no-unsafe-odata-query` | Flags dynamic values interpolated into OData query strings or API URLs without escaping |

The rules inspect template literals, `+` concatenation and `.concat(...)` chains. They flag the risky expression once rather than every nested expression.

Default escaping helpers are considered safe:

- FetchXML: `escapeFetchXml`, `escapeFetchXmlValue`, `escapeXml`, `encodeXml`
- OData: `escapeOData`, `escapeODataString`, `escapeODataValue`, `encodeOData`

`Number`, `parseInt`, `parseFloat` and `Boolean` coercions are also treated as safe. `encodeURIComponent` alone is not accepted because it does not escape single quotes for OData string literals or XML attribute values.

Configure additional helper names after spreading the preset:

```javascript
import dataverse from '@alm4dataverse/dataverse-analyzers'

export default [
    ...dataverse,
    {
        rules: {
            '@alm4dataverse/no-unsafe-fetchxml': [
                'error',
                { sanitizers: ['escapeFetchXmlValue', 'myXmlEscaper'] },
            ],
            '@alm4dataverse/no-unsafe-odata-query': [
                'error',
                { sanitizers: ['escapeODataValue', 'myODataEscaper'] },
            ],
        },
    },
]
```

Only the names listed for that rule are trusted; default helpers are replaced when you provide an explicit `sanitizers` list. Include the default names in that list if your project still uses them.

## Relationship to ALM4Dataverse

Projects can consume the preset directly from npm or copy the reviewed preset files into `static-analysis/eslint/` when they need a repository-owned copy. The preset uses the same rule names and defaults as the ALM4Dataverse npm/JavaScript static-analysis recommendation, so existing overrides and copied configurations can migrate without changing rule IDs.

## Relationship to the .NET analyzers

The npm preset covers JavaScript, TypeScript and React client code. Use the [Roslyn analyzers](getting-started.md) for C# plug-ins, workflow activities and .NET applications that use the Dataverse SDK or `ServiceClient`.
