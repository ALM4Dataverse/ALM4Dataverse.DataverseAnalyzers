import assert from 'node:assert/strict'
import { ESLint } from 'eslint'
import test from 'node:test'
import dataverse, { recommended } from '../recommended.mjs'

test('exports the same config as default and named export', () => {
    assert.equal(dataverse, recommended)
    assert.ok(Array.isArray(dataverse))
    assert.ok(dataverse.length >= 4)
})

test('includes the expected external plugins and custom rules', () => {
    const configured = dataverse.find((entry) => entry?.rules?.['@alm4dataverse/no-unsafe-fetchxml'])
    assert.ok(configured, 'expected a config block with the Dataverse rules')
    assert.ok(configured.plugins['@microsoft/power-apps'])
    assert.ok(configured.plugins['@alm4dataverse'])
    assert.ok(configured.plugins['react-hooks'])
    assert.equal(configured.rules['@alm4dataverse/no-unsafe-fetchxml'], 'error')
    assert.equal(configured.rules['@alm4dataverse/no-unsafe-odata-query'], 'error')
    assert.equal(configured.rules['@alm4dataverse/no-query-in-loop'], 'warn')
    assert.equal(configured.rules['@alm4dataverse/no-leading-wildcard-filter'], 'warn')
    assert.equal(configured.rules['@alm4dataverse/require-query-select'], 'warn')
    assert.equal(configured.rules['@alm4dataverse/require-form-context-guard'], 'warn')
    assert.equal(configured.rules['@alm4dataverse/no-hardcoded-guid'], 'warn')
    assert.equal(configured.rules['no-eval'], 'error')
    assert.equal(configured.rules['no-with'], 'error')
})

test('ESLint reports unsafe FetchXML and OData interpolation', async () => {
    const eslint = new ESLint({
        overrideConfigFile: true,
        overrideConfig: dataverse,
        ignore: false,
    })
    const source = `
        export function fetchXml(name) {
            return \`<fetch><entity name="account"><filter><condition attribute="name" operator="eq" value="\${name}" /></filter></entity></fetch>\`
        }
        export function odata(name) {
            return \`?$filter=name eq '\${name}'\`
        }
    `
    const [result] = await eslint.lintText(source, { filePath: 'src/query.js' })
    const ruleIds = result.messages.map((message) => message.ruleId)
    assert.ok(ruleIds.includes('@alm4dataverse/no-unsafe-fetchxml'))
    assert.ok(ruleIds.includes('@alm4dataverse/no-unsafe-odata-query'))
})

test('ESLint accepts escaped values and static queries', async () => {
    const eslint = new ESLint({
        overrideConfigFile: true,
        overrideConfig: dataverse,
        ignore: false,
    })
    const source = `
        export function fetchXml(name) {
            return \`<fetch><entity name="account"><filter><condition attribute="name" operator="eq" value="\${escapeFetchXml(name)}" /></filter></entity></fetch>\`
        }
        export function odata(name) {
            return \`?$filter=name eq '\${escapeOData(name)}'\`
        }
        export function staticQuery() {
            return '<fetch><entity name="account" /></fetch>'
        }
    `
    const [result] = await eslint.lintText(source, { filePath: 'src/query.js' })
    const ruleIds = result.messages.map((message) => message.ruleId)
    assert.ok(!ruleIds.includes('@alm4dataverse/no-unsafe-fetchxml'))
    assert.ok(!ruleIds.includes('@alm4dataverse/no-unsafe-odata-query'))
})

test('ESLint parses TypeScript files with the composed preset', async () => {
    const eslint = new ESLint({
        overrideConfigFile: true,
        overrideConfig: dataverse,
        ignore: false,
    })
    const source = `
        interface AccountQuery { filter: string }
        const query: AccountQuery = { filter: 'name eq test' }
        export default query
    `
    const [result] = await eslint.lintText(source, { filePath: 'src/query.ts' })
    assert.equal(result.fatalErrorCount, 0)
})
