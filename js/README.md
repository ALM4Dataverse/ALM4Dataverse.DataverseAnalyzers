# @alm4dataverse/dataverse-analyzers

Recommended ESLint flat config preset for Microsoft Dataverse JavaScript, TypeScript and React projects.

The preset composes existing community and Microsoft configurations rather than reimplementing them:

- [`@eslint/js`](https://www.npmjs.com/package/@eslint/js) recommended rules
- [`typescript-eslint`](https://www.npmjs.com/package/typescript-eslint) recommended rules
- [`eslint-plugin-react-hooks`](https://www.npmjs.com/package/eslint-plugin-react-hooks) recommended rules
- [`@microsoft/eslint-plugin-power-apps`](https://www.npmjs.com/package/@microsoft/eslint-plugin-power-apps) Power Apps checker rules
- Dataverse-specific rules:
  - `@alm4dataverse/no-unsafe-fetchxml`
  - `@alm4dataverse/no-unsafe-odata-query`
  - `@alm4dataverse/no-query-in-loop`
  - `@alm4dataverse/no-leading-wildcard-filter`
  - `@alm4dataverse/require-query-select`
  - `@alm4dataverse/require-form-context-guard`
  - `@alm4dataverse/no-hardcoded-guid`

> [!NOTE]
> This preset is standalone and works in any Dataverse JavaScript or TypeScript project without ALM4Dataverse. When `staticAnalysis.enforce = $true` is enabled in an ALM4Dataverse-managed repository, the ALM4Dataverse project automatically enforces that the recommended ESLint preset is configured for detected npm projects. See [Recommended Static Analysis](https://alm4dataverse.github.io/stable/setup/static-analysis/).

## Install

Requires Node.js 20.19 or newer and ESLint 10.

```powershell
npm install --save-dev eslint typescript @alm4dataverse/dataverse-analyzers
```

Then add a lint script to `package.json`:

```json
{
  "scripts": {
    "lint": "eslint ."
  }
}
```

## Use

Create `eslint.config.mjs` in your project:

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

## Dataverse rules

The preset includes Dataverse-specific rules for:

- unescaped dynamic values in FetchXML or OData strings (`no-unsafe-fetchxml`, `no-unsafe-odata-query`);
- `Xrm.WebApi` calls inside loops or iteration callbacks (`no-query-in-loop`);
- leading wildcard filters in FetchXML or OData strings (`no-leading-wildcard-filter`);
- retrieve calls without `$select` or explicit FetchXML attributes (`require-query-select`);
- unguarded `formContext.getAttribute`/`getControl` results (`require-form-context-guard`);
- hard-coded GUID literals outside test files (`no-hardcoded-guid`).

The query construction rules inspect template literals, string concatenation and `.concat(...)` calls.

Default escaping helper names:

- FetchXML: `escapeFetchXml`, `escapeFetchXmlValue`, `escapeXml`, `encodeXml`
- OData: `escapeOData`, `escapeODataString`, `escapeODataValue`, `encodeOData`

`Number`, `parseInt`, `parseFloat` and `Boolean` coercions are accepted as safe values. `encodeURIComponent` alone is not accepted because it does not escape single quotes for OData string literals or XML attribute values.

If your project uses different helper names, configure the options after spreading the preset:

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

The `no-hardcoded-guid` rule accepts an `allowed` option for reviewed fixed GUIDs:

```javascript
'@alm4dataverse/no-hardcoded-guid': ['warn', { allowed: ['11111111-2222-3333-4444-555555555555'] }]
```

See the [JavaScript rules reference](https://alm4dataverse.github.io/dataverse-analyzers/stable/javascript-rules/) for examples, limitations and every configurable option.

## Related package

For .NET and C# Dataverse projects, use the companion Roslyn analyzer package [ALM4Dataverse.DataverseAnalyzers](https://www.nuget.org/packages/ALM4Dataverse.DataverseAnalyzers) and its [documentation](https://alm4dataverse.github.io/dataverse-analyzers/stable/).
