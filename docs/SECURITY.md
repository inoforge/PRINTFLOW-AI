# Security Policy

## Supported versions

The `main` branch is the supported development line. Version `0.1.0` is an initial development release.

## Reporting a vulnerability

Use GitHub private vulnerability reporting if enabled for the repository. If unavailable, open an issue only if it contains no sensitive details and clearly requests a private contact channel. Do not post credentials, exploit payloads, customer documents, live tokens, or database details publicly.

Include:

- Affected component and commit or release.
- Impact and prerequisite conditions.
- Reproduction steps.
- Suggested mitigation, if known.

## Secret handling

- Never commit JWT signing keys, SQL passwords, Print Agent device keys, API keys, certificates, or refresh tokens.
- Use environment variables, ASP.NET Core user-secrets locally, or a production secret manager.
- Use `.env.example` only for placeholders.
- Rotate an exposed credential immediately.
- Keep uploaded documents outside public web roots and retain only operationally required data.

## Implemented controls

- Identity password hashing, failed-login lockout, short-lived JWT access tokens, and role-gated staff endpoints.
- Login, upload, and global IP rate limits.
- Upload size and signature validation and private server-side file storage.
- Server-side price calculation and immutable confirmed job quotes.
- Payment and staff approval required before Print Agent claim.
- Device-key and per-job lease protection for Print Agent routes.
- EF Core parameterization and SQL Server row locking for queue claims.

## Updates

Security fixes should receive a patch or minor release according to semantic versioning, with a changelog entry and required migration or configuration changes.
