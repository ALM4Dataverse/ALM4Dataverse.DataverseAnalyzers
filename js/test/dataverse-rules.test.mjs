import assert from 'node:assert/strict'
import { ESLint } from 'eslint'
import test from 'node:test'
import dataverse from '../recommended.mjs'

async function lint(source, filename = 'src/webresource.js') {
    const eslint = new ESLint({
        overrideConfigFile: true,
        overrideConfig: dataverse,
        ignore: false,
    })
    const [result] = await eslint.lintText(source, { filePath: filename })
    return result
}

function ruleIds(result) {
    return result.messages.map((message) => message.ruleId).filter(Boolean)
}

test('flags Xrm.WebApi calls inside loops and iteration callbacks', async () => {
    const result = await lint(`
        export async function loadAccounts(ids) {
            for (const id of ids) {
                await Xrm.WebApi.retrieveRecord('account', id, '?$select=name')
            }
            ids.forEach((id) => {
                Xrm.WebApi.retrieveRecord('account', id, '?$select=name')
            })
        }
    `)
    const messages = result.messages.filter((message) => message.ruleId === '@alm4dataverse/no-query-in-loop')
    assert.equal(messages.length, 2)
})

test('allows queries outside loops and nextLink pagination loops', async () => {
    const result = await lint(`
        export async function loadAccounts(ids) {
            const accounts = await Xrm.WebApi.retrieveMultipleRecords('account', '?$select=name')
            let next = accounts
            while (next && next.nextLink) {
                next = await Xrm.WebApi.retrieveMultipleRecords('account', next.nextLink)
            }
            return ids.length
        }
    `)
    assert.ok(!ruleIds(result).includes('@alm4dataverse/no-query-in-loop'))
})

test('flags leading wildcard filters in FetchXML and OData', async () => {
    const result = await lint(`
        export function queries(name) {
            return [
                "<fetch><entity name='account'><filter><condition attribute='name' operator='like' value='%contoso%' /></filter></entity></fetch>",
                "?$select=name&$filter=startswith(name,'%contoso')",
                "?$select=name&$filter=endswith(name,'contoso')",
            ]
        }
    `)
    const messages = result.messages.filter((message) => message.ruleId === '@alm4dataverse/no-leading-wildcard-filter')
    assert.equal(messages.length, 3)
})

test('allows non-leading wildcard filters', async () => {
    const result = await lint(`
        export function queries() {
            return [
                "<fetch><entity name='account'><filter><condition attribute='name' operator='like' value='contoso%' /></filter></entity></fetch>",
                "?$select=name&$filter=startswith(name,'contoso')",
            ]
        }
    `)
    assert.ok(!ruleIds(result).includes('@alm4dataverse/no-leading-wildcard-filter'))
})

test('requires $select or explicit FetchXML attributes on retrieve calls', async () => {
    const result = await lint(`
        export async function load(id) {
            await Xrm.WebApi.retrieveRecord('account', id)
            await Xrm.WebApi.retrieveMultipleRecords('account', '?$filter=name eq \\'Contoso\\'')
            await Xrm.WebApi.retrieveMultipleRecords('account', '?$select=*')
            await Xrm.WebApi.retrieveMultipleRecords('account', '<fetch><entity name="account"><all-attributes /></entity></fetch>')
            await Xrm.WebApi.retrieveMultipleRecords('account', '<fetch><entity name="account"><filter><condition attribute="name" operator="eq" value="Contoso" /></filter></entity></fetch>')
        }
    `)
    const messages = result.messages.filter((message) => message.ruleId === '@alm4dataverse/require-query-select')
    assert.equal(messages.length, 5)
})

test('allows retrieve calls with explicit selected columns', async () => {
    const result = await lint(`
        export async function load(id) {
            await Xrm.WebApi.retrieveRecord('account', id, '?$select=name')
            await Xrm.WebApi.retrieveMultipleRecords('account', '?$select=name&$filter=statecode eq 0')
            await Xrm.WebApi.retrieveMultipleRecords('account', '<fetch><entity name="account"><attribute name="name" /></entity></fetch>')
        }
    `)
    assert.ok(!ruleIds(result).includes('@alm4dataverse/require-query-select'))
})

test('flags direct and unguarded local uses of form attributes and controls', async () => {
    const result = await lint(`
        export function onLoad(executionContext) {
            const formContext = executionContext.getFormContext()
            const name = formContext.getAttribute('name').getValue()
            const control = formContext.getControl('name')
            control.setVisible(false)
            return name
        }
    `)
    const messages = result.messages.filter((message) => message.ruleId === '@alm4dataverse/require-form-context-guard')
    assert.equal(messages.length, 2)
})

test('allows guarded and optional form attribute and control access', async () => {
    const result = await lint(`
        export function onLoad(executionContext) {
            const formContext = executionContext.getFormContext()
            const name = formContext.getAttribute('name')?.getValue()
            const control = formContext.getControl('name')
            if (control) {
                control.setVisible(false)
            }
            const allAttributes = formContext.getAttribute()
            return [name, allAttributes]
        }
    `)
    assert.ok(!ruleIds(result).includes('@alm4dataverse/require-form-context-guard'))
})

test('flags hard-coded GUID literals but not empty or test values', async () => {
    const result = await lint(`
        export const accountId = '11111111-2222-3333-4444-555555555555'
        export const emptyId = '00000000-0000-0000-0000-000000000000'
        export const label = 'not-a-guid'
    `)
    const messages = result.messages.filter((message) => message.ruleId === '@alm4dataverse/no-hardcoded-guid')
    assert.equal(messages.length, 1)

    const testResult = await lint("export const id = '11111111-2222-3333-4444-555555555555'", 'tests/form.test.js')
    assert.ok(!ruleIds(testResult).includes('@alm4dataverse/no-hardcoded-guid'))
})
