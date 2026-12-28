# Repository governance

## Status

The rules for `main` have been active since 28 December 2026 as a repository ruleset. Private vulnerability reporting is on.

## Roles

The owner approves releases, repository settings, visibility and license changes, and anything that rewrites history. Contributors propose changes through pull requests.

## Rules for `main`

| Rule | Value |
| --- | --- |
| Pull request before merging | Required |
| Required checks | `build`, `package`, `secrets`, `Analyze C#`, `stryker` |
| Branch up to date before merging | Required |
| Conversations resolved | Required |
| Force push and deletion | Blocked |
| Approvals | 0 while there is one maintainer, because GitHub does not count the author's own approval. 1 when there are two or more |
| Bypass | Nobody |

## Restoring them

If the ruleset is ever removed:

1. Open **Settings > Rules > Rulesets** and create a branch ruleset for `main` with the values above.
2. Turn on **Settings > Advanced Security > Private vulnerability reporting**. `SECURITY.md` and the issue forms depend on it. GitHub offers it for public repositories.
3. Open a test pull request with a failing check and confirm that it cannot be merged.
4. Update the status at the top of this page if anything changed.

## Issues and vulnerabilities

Issue forms ask for no personal information. Remove personal data from an issue as soon as you notice it, and delete the earlier revision from the edit history. Vulnerabilities follow [SECURITY.md](../SECURITY.md).

## Releases

A release needs an approved candidate, passing checks and the owner's signature. See [SECURITY.md](../SECURITY.md#verifying-releases).
