# Security Policy

## Supported versions

Only the latest release receives security fixes.

| Version | Supported |
| ------- | --------- |
| 2.x     | yes       |
| < 2.0   | no        |

## Reporting a vulnerability

Please do **not** open a public issue for a security problem.

Report it privately through GitHub:
[Report a vulnerability](https://github.com/Gurmeta/task-tracker-api/security/advisories/new).

Include what you found, how to reproduce it and which version is affected.
You can expect an acknowledgement within a few days. Because this is a small
learning project maintained by one person, fixes are made on a best-effort basis.

## Known limitations

By design, anyone who can reach the service can register, read and change public tasks, and read `/metrics`,
`/api/v1/metrics/summary` and the OpenAPI document. There is no email verification, password reset or token
revocation, and webhook secrets are stored in clear text in the database because they are needed for signing.
Reports that only point out these limits are not treated as vulnerabilities. A way to reach another user's
private data, or to make the server connect to an internal address, very much is.
See "Scope and limitations" in the [README](README.md).

## Security practices in this repository

- The CI pipeline fails when a NuGet package with a known vulnerability is found.
- Dependabot proposes dependency and GitHub Actions updates every week.
- Third-party GitHub Actions are pinned to full commit SHAs.
- Workflows run with read-only permissions by default. Write access is granted only to the single job that needs it.
- Images are published with the built-in `GITHUB_TOKEN`. No personal access tokens or other secrets are stored in the repository.
- Requests are rate limited per client address, and responses have security headers.
- The container runs as a non-root user, and CI fails if that changes.
- Passwords are stored as salted hashes. Without a configured signing key a random one is used.
- Webhooks connect only to public addresses, checked when the connection is made, and follow no redirects.
- Configuration (such as the connection string) comes from environment variables, never from source code.
