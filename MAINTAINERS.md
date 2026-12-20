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
