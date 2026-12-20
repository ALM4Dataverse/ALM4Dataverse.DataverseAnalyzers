import js from '@eslint/js'
import globals from 'globals'
import powerApps from '@microsoft/eslint-plugin-power-apps'
import reactHooks from 'eslint-plugin-react-hooks'
import tseslint from 'typescript-eslint'
import dataversePlugin from './plugin.mjs'

const reactHookRules =
    reactHooks.configs?.['recommended-latest']?.rules ??
    reactHooks.configs?.flat?.recommended?.rules ??
    reactHooks.configs?.recommended?.rules ??
    {}

/**
 * Recommended ESLint flat config for Power Platform JavaScript, TypeScript and React projects.
 *
 * This preset composes ESLint, typescript-eslint, React Hooks and Power Apps checker
 * rules with the Dataverse query safety, N+1, column selection, form guard and
 * hard-coded GUID rules. Add project overrides after the spread config.
 */
const config = [
    {
        ignores: [
            '**/node_modules/**',
            '**/dist/**',
            '**/build/**',
            '**/out/**',
            '**/bin/**',
            '**/obj/**',
            '**/generated/**',
            '**/*.min.js',
        ],
    },
    js.configs.recommended,
    ...tseslint.configs.recommended,
    {
        files: ['**/*.{js,mjs,cjs,jsx,ts,tsx}'],
        languageOptions: {
            parser: tseslint.parser,
            ecmaVersion: 'latest',
            sourceType: 'module',
            parserOptions: {
                ecmaFeatures: { jsx: true },
            },
            globals: {
                ...globals.browser,
                ...globals.es2022,
                ComponentFramework: 'readonly',
                Xrm: 'readonly',
            },
        },
        plugins: {
            '@microsoft/power-apps': powerApps,
            '@alm4dataverse': dataversePlugin,
            'react-hooks': reactHooks,
        },
        settings: {
            ...(powerApps.configs.paCheckerHosted.settings || {}),
        },
        rules: {
            ...(powerApps.configs.paCheckerHosted.rules || {}),
            ...reactHookRules,
            '@alm4dataverse/no-unsafe-fetchxml': 'error',
            '@alm4dataverse/no-unsafe-odata-query': 'error',
            '@alm4dataverse/no-query-in-loop': 'warn',
            '@alm4dataverse/no-leading-wildcard-filter': 'warn',
            '@alm4dataverse/require-query-select': 'warn',
            '@alm4dataverse/require-form-context-guard': 'warn',
            '@alm4dataverse/no-hardcoded-guid': 'warn',
            'no-eval': 'error',
            'no-with': 'error',
        },
    },
]

export { config as recommended }
export default config
