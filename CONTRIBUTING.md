# Contributing

## Development setup

Prerequisites:

- .NET 10 SDK
- Node.js 22+
- SQL Server 2022 or a compatible SQL Server instance
- Docker Desktop, optional but recommended for local SQL Server

Restore and validate the project:

```powershell
dotnet restore PrintFlowAI.slnx
dotnet build PrintFlowAI.slnx --no-restore
dotnet test tests/unit/PrintFlow.Api.Tests.csproj

Push-Location apps/web
npm ci
npm run lint
npm run build
Pop-Location
```

## Coding standards

- Keep ASP.NET Core endpoint, service, model, and EF Core responsibilities separated.
- Calculate authoritative prices and enforce payment/job authorization in the API.
- Keep Print Agent operations behind a device key and job lease.
- Use server-side validation and parameterized EF Core queries.
- Keep frontend forms, API calls, and reusable UI components separated.
- Add focused tests for behavior changes.
- Never commit secrets, private files, database backups, credentials, or generated directories.

## Branches

Use short, descriptive branch names:

- `feat/customer-upload`
- `fix/payment-state-transition`
- `docs/github-publication`
- `test/pricing-engine`
- `chore/dependency-updates`

## Commits

Use Conventional Commits:

```text
feat: add pricing configuration
fix: prevent unpaid jobs from printing
docs: improve local setup guide
test: cover document signatures
chore: configure GitHub automation
```

## Pull requests

- Keep changes focused and describe the behavior change.
- Include setup or migration instructions when required.
- Link related issues.
- Add or update tests.
- Confirm builds, tests, and lint pass.
- Do not claim physical printing or external AI/payment integrations without real verification.
- Never include secrets or customer documents in logs, screenshots, or fixtures.

## Reporting issues

Use the bug or feature issue templates. Include environment details, exact steps, expected behavior, observed behavior, logs with secrets removed, and relevant screenshots. For security issues, follow the private process in [SECURITY.md](docs/SECURITY.md).
