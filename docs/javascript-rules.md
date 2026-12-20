---
title: "JavaScript rules and options"
description: "Reference for the Dataverse client scripting, query, form guard and GUID rules in the @alm4dataverse/dataverse-analyzers ESLint preset."
---

# JavaScript rules and options

The `@alm4dataverse/dataverse-analyzers` preset composes existing packages and adds Dataverse-specific rules for query safety, N+1 calls, selecting columns, form context null guards and hard-coded GUIDs.

## Composed rules

The preset enables the recommended configurations from:

- `@eslint/js`
- `typescript-eslint`
- `eslint-plugin-react-hooks`
- `@microsoft/eslint-plugin-power-apps`

It also enables `no-eval` and `no-with` as errors. See the package README for the exact dependency baseline and [JavaScript and TypeScript](javascript.md) for installation and ESLint configuration.

## Dataverse rules

| Rule | Default | Purpose |
| --- | --- | --- |
| `@alm4dataverse/no-unsafe-fetchxml` | Error | Flags unescaped dynamic values in FetchXML strings |
| `@alm4dataverse/no-unsafe-odata-query` | Error | Flags unescaped dynamic values in OData query strings and API URLs |
| `@alm4dataverse/no-query-in-loop` | Warn | Flags `Xrm.WebApi` calls inside loops or iteration callbacks |
| `@alm4dataverse/no-leading-wildcard-filter` | Warn | Flags leading wildcard filters in FetchXML and OData strings |
| `@alm4dataverse/require-query-select` | Warn | Requires `$select` or explicit FetchXML attributes in retrieve calls |
| `@alm4dataverse/require-form-context-guard` | Warn | Requires null guards for `getAttribute` and `getControl` results |
| `@alm4dataverse/no-hardcoded-guid` | Warn | Flags hard-coded GUID literals outside test files |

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

### no-query-in-loop {#no-query-in-loop}

Flags `Xrm.WebApi` / `Xrm.WebApi.online` / `Xrm.WebApi.offline` calls inside `for`, `for...of`, `for...in`, `while` and `do...while` loops, and inside array iteration callbacks such as `forEach` and `map`.

```javascript
// Reported: one request per account ID.
for (const id of accountIds) {
    await Xrm.WebApi.retrieveRecord('account', id, '?$select=name')
}

// Preferred: one query for the set.
const result = await Xrm.WebApi.retrieveMultipleRecords(
    'account',
    "?$select=name&$filter=statecode eq 0",
)
```

`while` pagination loops that reference `nextLink`, `pagingCookie` or `fetchXmlPagingCookie` are excluded for `retrieveMultipleRecords` so normal paging is not reported. Calls inside helper functions called from a loop are not detected because the rule does not perform interprocedural analysis.

### no-leading-wildcard-filter {#no-leading-wildcard-filter}

Flags leading wildcard values in FetchXML condition tags and OData filter strings: `like`/`not-like` with a value starting with `%`, `_`, `[^` or `[!`, FetchXML `ends-with`/`not-end-with`, OData `endswith` with a suffix value, and leading wildcard values in `startswith`, `contains` and `substringof`.

```javascript
// Reported: table scan / throttled query shape.
const xml = "<fetch><entity name='account'><filter><condition attribute='name' operator='like' value='%Contoso%' /></filter></entity></fetch>"
const filter = "?$select=name&$filter=startswith(name,'%Contoso')"

// Accepted: prefix filter.
const prefix = "?$select=name&$filter=startswith(name,'Contoso')"
```

The rule checks string literals and template literal static text. Values assembled entirely at runtime are not evaluated.

### require-query-select {#require-query-select}

Requires `$select` in `Xrm.WebApi.retrieveRecord` and `Xrm.WebApi.retrieveMultipleRecords` options, and explicit `<attribute>` elements when a FetchXML query is passed. It flags missing options, missing `$select`, `$select=*`, FetchXML `<all-attributes/>` and FetchXML entities without an `<attribute>` element.

```javascript
// Reported: no $select returns every column.
await Xrm.WebApi.retrieveRecord('account', id)

// Preferred:
await Xrm.WebApi.retrieveRecord('account', id, '?$select=name,telephone1')
```

Unknown dynamic variables passed as the options argument are skipped to avoid false positives. Static strings, template literals and concatenations are checked.

### require-form-context-guard {#require-form-context-guard}

Flags direct member access on `formContext.getAttribute(...)` and `formContext.getControl(...)` results without optional chaining or a null check. Both APIs return `null` when the column or control is not present on that form. It also reports a local variable assigned from those calls when the variable is dereferenced without any truthiness/null guard in the function.

```javascript
// Reported: null when the column or control is not on this form.
const value = formContext.getAttribute('name').getValue()
formContext.getControl('name').setVisible(false)

// Preferred:
const value = formContext.getAttribute('name')?.getValue()
const control = formContext.getControl('name')
if (control) {
    control.setVisible(false)
}
```

Calls without arguments, such as `formContext.getAttribute()`, return collections and are ignored. DOM `element.getAttribute(...)` calls are not treated as Dataverse form context calls.

### no-hardcoded-guid {#no-hardcoded-guid}

Flags canonical hyphenated GUID string literals and expression-free template literals. The all-zero empty GUID is ignored. Files under `tests`/`test` folders and files named `*.test.*` or `*.spec.*` are skipped.

```javascript
// Reported: environment-specific record ID.
const accountId = '11111111-2222-3333-4444-555555555555'

// Preferred: read the ID from environment variable configuration or an alternate key query.
```

Allow reviewed fixed GUIDs with the `allowed` option:

```javascript
'@alm4dataverse/no-hardcoded-guid': ['warn', { allowed: ['11111111-2222-3333-4444-555555555555'] }]
```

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

Use `warn` instead of `error`, or set a rule to `off`, when a project has reviewed the trade-off.
