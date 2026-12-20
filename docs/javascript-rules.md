---
title: "JavaScript rules and options"
description: "Reference for the FetchXML and OData query construction rules in the @alm4dataverse/dataverse-analyzers ESLint preset."
---

# JavaScript rules and options

The `@alm4dataverse/dataverse-analyzers` preset composes rules from existing packages and adds two Dataverse-specific rules for safe query construction.

## Composed rules

The preset enables the recommended configurations from:

- `@eslint/js`
- `typescript-eslint`
- `eslint-plugin-react-hooks`
- `@microsoft/eslint-plugin-power-apps`

It also enables `no-eval` and `no-with` as errors. See the package README for the exact dependency baseline and [JavaScript and TypeScript](javascript.md) for installation and ESLint configuration.

## Dataverse query rules

| Rule | Default | Purpose |
| --- | --- | --- |
| `@alm4dataverse/no-unsafe-fetchxml` | Error | Flags unescaped dynamic values in FetchXML strings |
| `@alm4dataverse/no-unsafe-odata-query` | Error | Flags unescaped dynamic values in OData query strings and API URLs |

Both rules inspect template literals, `+` concatenation and `.concat(...)` chains. They report the risky expression once rather than each nested expression.

### no-unsafe-fetchxml {#no-unsafe-fetchxml}

Flags dynamic values inserted into FetchXML markup without an approved escaping helper or numeric coercion.

```javascript
// Reported: user input is interpolated into the FetchXML value.
const query = `<fetch><entity name="account"><filter><condition attribute="name" operator="eq" value="${name}" /></filter></entity></fetch>`

// Accepted: the value is escaped before interpolation.
const safeQuery = `<fetch><entity name="account"><filter><condition attribute="name" operator="eq" value="${escapeFetchXml(name)}" /></filter></entity></fetch>`
```

Safe by default:

- `escapeFetchXml`
- `escapeFetchXmlValue`
- `escapeXml`
- `encodeXml`
- `Number`, `parseInt`, `parseFloat` and `Boolean` coercions

### no-unsafe-odata-query {#no-unsafe-odata-query}

Flags dynamic values inserted into OData query options or Dataverse Web API URLs without an approved escaping helper or numeric coercion.

```javascript
// Reported: user input can change the query structure.
const filter = `?$filter=name eq '${name}'`

// Accepted: the value is escaped for OData.
const safeFilter = `?$filter=name eq '${escapeOData(name)}'`
```

Safe by default:

- `escapeOData`
- `escapeODataString`
- `escapeODataValue`
- `encodeOData`
- `Number`, `parseInt`, `parseFloat` and `Boolean` coercions

`encodeURIComponent` alone is not accepted as a sanitizer. It does not escape single quotes for OData string literals or XML attribute values.

## Configure custom sanitizers

Add project-specific helper names after spreading the preset. An explicit `sanitizers` list replaces the default list for that rule, so include any default names your project still uses.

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

Use `warn` instead of `error`, or set either rule to `off`, when a project has reviewed the trade-off.
