# Maintainer notes

## Rule help links and documentation versioning

Every Roslyn diagnostic help link targets the latest stable documentation page:

`https://alm4dataverse.github.io/dataverse-analyzers/stable/rules/<rule-id>/`

Do not put a package version in the help link. The versioned documentation snapshots remain useful for readers who select an older version in the site version selector, but diagnostics from any package version should open the current stable explanation.

Because older package versions link to the same stable page, rule documentation must stay accurate across versions:

- Describe the current behavior of the rule in the main page body.
- When behavior changes between package versions, add or update a `## Version notes` section on the rule page. Record the affected package version and the user-visible difference, for example a changed default severity, a new detection pattern, a removed pattern, a new configuration option, or a changed exception to the rule.
- Keep the version notes when later versions are published. A reader using an older package can then compare the stable page with the version they installed.
- When a rule is introduced, note the first package version that contains it.
- Do not remove or rewrite history for an older version in a way that makes an older package's diagnostic misleading; add a new version note instead.
- Update `docs/rules/<rule-id>.md` for every analyzer behavior change in the same pull request, and keep the rule index and package README consistent with the current defaults.

Package release documentation and upgrade notes describe breaking changes. Rule pages carry the per-rule details that older package users need when the stable page has moved ahead.

## npm trusted publishing

The npm package is published from `.github/workflows/publish-npm.yml` through GitHub Actions OIDC. The matching trusted publisher on npmjs.com must be configured as:

- Provider: GitHub Actions
- Organization or user: `ALM4Dataverse`
- Repository: `ALM4Dataverse.DataverseAnalyzers`
- Workflow filename: `publish-npm.yml`
- Environment name: `npm`
- Allowed actions: `npm publish` enabled (and `npm stage publish` if staged releases are also wanted)
- Tag patterns accepted by the workflow: shared `v*` release tags and npm-only `npm-v*` tags (use `npm-v0.2.0` when the .NET package version should not change)

The workflow job runs in the `npm` GitHub environment with `id-token: write`, Node 24 and npm `11.21.3` (trusted publishing requires npm CLI 11.5.1 or later and Node 22.14.0 or later). No `NPM_TOKEN` secret is used.

Because npm does not allow configuring a trusted publisher until the package exists on the registry, the first `@alm4dataverse/dataverse-analyzers` version must be published manually by an owner with 2FA after `npm login` and `npm publish --access public` in `js/`. Configure the trusted publisher immediately afterwards and complete a trusted-publishing release within 48 hours, otherwise the configuration expires. After trusted publishing is working, set package Publishing access to require two-factor authentication and disallow traditional tokens.

Cleanup of package.json `repository.url` must stay in sync with the GitHub repository URL, and the workflow filename, repository and environment above must match npm's trusted publisher configuration exactly (they are case-sensitive).
