# @alm4dataverse/dataverse-analyzers

Recommended ESLint flat config preset for Microsoft Dataverse JavaScript, TypeScript and React projects.

The preset composes existing community and Microsoft configurations rather than reimplementing them:

- [`@eslint/js`](https://www.npmjs.com/package/@eslint/js) recommended rules
- [`typescript-eslint`](https://www.npmjs.com/package/typescript-eslint) recommended rules
- [`eslint-plugin-react-hooks`](https://www.npmjs.com/package/eslint-plugin-react-hooks) recommended rules
- [`@microsoft/eslint-plugin-power-apps`](https://www.npmjs.com/package/@microsoft/eslint-plugin-power-apps) Power Apps checker rules
- ALM4Dataverse FetchXML and OData query construction rules:
  - `@alm4dataverse/no-unsafe-fetchxml`
  - `@alm4dataverse/no-unsafe-odata-query`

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

## FetchXML and OData rules

The two Dataverse rules flag dynamic values interpolated into FetchXML or OData query strings without escaping. They inspect template literals, string concatenation and `.concat(...)` calls.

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

## Related package

For .NET and C# Dataverse projects, use the companion Roslyn analyzer package [ALM4Dataverse.DataverseAnalyzers](https://www.nuget.org/packages/ALM4Dataverse.DataverseAnalyzers) and its [documentation](https://alm4dataverse.github.io/dataverse-analyzers/stable/).
