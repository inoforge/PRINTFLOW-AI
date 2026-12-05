# PrintFlow AI

PrintFlow AI is a printing-workflow application for customer file intake, transparent server-side quotes, payment review, job approval, and a local print-agent integration. The current build is an initial runnable foundation: the Mock Print Provider simulates work only and does not send anything to a physical printer.

## Stack

- React, TypeScript, Vite, Tailwind CSS
- ASP.NET Core Web API on .NET 10
- Entity Framework Core and Microsoft SQL Server
- ASP.NET Core Identity with role-based admin access and short-lived JWT access tokens
- A separate .NET Worker Service for the local Print Agent

## Objectives

- Replace manual file receipt and price calculation with a customer self-service workflow.
- Keep pricing, payment approval, and print queue authorization enforceable by the API.
- Provide clear job status and administrative oversight.
- Separate the central API from a local Print Agent so physical printer infrastructure can be integrated later.

## Key features

- Responsive customer upload and print-options portal.
- PDF, DOCX, JPEG, and PNG signature validation.
- Server-side, versioned TZS pricing with colour, paper, copy, duplex, and tax calculations.
- Idempotent print requests and public job-reference tracking.
- Manual payment confirmation and administrative job approval.
- ASP.NET Core Identity, role authorization, JWT access tokens, lockout, and rate limiting.
- EF Core SQL Server migrations and private file storage.
- Mock Print Agent with leases, duplicate prevention, retries, and provider-result reporting.

## Architecture

```text
React/Vite customer and staff UI
        |
        v
ASP.NET Core Web API
        |
        +--> SQL Server
        +--> Private upload storage
        |
        v
.NET Worker Print Agent
        |
        v
Mock provider today / physical printer provider later
```

See [ARCHITECTURE.md](docs/ARCHITECTURE.md) for service boundaries and [API.md](docs/API.md) for endpoints.

## Project structure

```text
apps/
  api/            ASP.NET Core Web API
  print-agent/    local .NET Worker Service
  web/            React and TypeScript application
docs/             architecture and operating documentation
tests/unit/       backend unit tests
database/         database workspace
infrastructure/   deployment infrastructure
.github/          CI and GitHub community templates
```

## Local setup (Windows PowerShell)

Prerequisites: .NET 10 SDK, Node.js 22+, Docker Desktop, and a running SQL Server (Docker Compose is provided).

1. Start SQL Server. Use a strong local password and keep it consistent with the API connection string:

   ```powershell
   $env:MSSQL_SA_PASSWORD = 'replace-with-a-strong-local-password'
   docker compose up -d sqlserver
   ```

2. Set API development configuration in the same PowerShell window used to run the API:

   ```powershell
   $env:ConnectionStrings__PrintFlow = "Server=localhost,1433;Database=PrintFlowAI;User Id=sa;Password=$env:MSSQL_SA_PASSWORD;TrustServerCertificate=True;Encrypt=False"
   $env:Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
   $env:DEV_ADMIN_EMAIL = 'admin@example.local'
   $env:DEV_ADMIN_PASSWORD = 'replace-with-a-strong-development-password'
   $env:PrintAgent__DeviceKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
   ```

   The password values above are placeholders. The development administrator is created only when both `DEV_ADMIN_EMAIL` and `DEV_ADMIN_PASSWORD` are set in Development. Do not reuse these values in production.

3. Restore tools, apply the database migration, and run the API:

   ```powershell
   dotnet dev-certs https --trust
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project apps\api\PrintFlow.Api.csproj --startup-project apps\api\PrintFlow.Api.csproj
   dotnet run --project apps\api\PrintFlow.Api.csproj --launch-profile https
   ```

   The API applies pending migrations at startup as well. OpenAPI is available at `https://localhost:7157/openapi/v1.json`; the HTTP API listener is `http://localhost:5258`.

4. In a separate terminal, install frontend dependencies and run the web app:

   ```powershell
   cd apps\web
   npm ci
   npm run dev
   ```

   Open `http://localhost:5173`.

5. To run the local Mock Print Agent, set the same device key and start a third terminal:

   ```powershell
   $env:PrintAgent__DeviceKey = '<the same value configured for the API>'
   dotnet run --project apps\print-agent\PrintFlow.PrintAgent.csproj
   ```

   The agent uses HTTPS at `https://localhost:7157` by default. Configure a trusted local development certificate before connecting it. It reports simulated completion and never claims a physical print occurred.

## Validation

```powershell
dotnet restore PrintFlowAI.slnx
dotnet build PrintFlowAI.slnx --no-restore
dotnet test tests\unit\PrintFlow.Api.Tests.csproj
cd apps\web
npm ci
npm run build
```

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Database](docs/DATABASE.md)
- [API](docs/API.md)
- [Print Agent](docs/PRINT-AGENT.md)
- [Installation](docs/INSTALLATION.md)
- [User guide](docs/USER-GUIDE.md)
- [Security](docs/SECURITY.md)
- [Roadmap](docs/ROADMAP.md)

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for setup, coding, branch, commit, test, and pull-request conventions.

## License

This project is licensed under the [MIT License](LICENSE).

MIT permits reuse, modification, distribution, and commercial use provided the copyright notice and license text are retained. It does not provide a warranty or patent grant.

## Author and contact

No public author name or contact address was available in the workspace. Maintainer identity and contact details should be added here after confirmation.

## Current scope and known limitations

The customer portal supports PDF, DOCX, JPEG, and PNG uploads and requires the customer to confirm page count. It provides A4/A3/A5, colour mode, copies, duplex, and orientation options. Prices are calculated by the API from versioned SQL Server rules. Customer requests begin in `AwaitingPayment`; an administrator confirms payment and separately approves the job before the agent can claim it.

Authentication currently supports a seeded development administrator and 30-minute JWT access tokens. Refresh-token handling, self-service customer accounts, advanced document conversion/page counting, QR-code administration, payment-provider integration, AI integrations, printer discovery/capability management, and production Windows printing are not yet implemented. Do not use the Mock Print Provider to infer physical printer status.

The current automated suite contains focused backend unit tests. SQL-backed integration tests, browser tests, end-to-end journeys, page-range selection, configurable special services, notification delivery, and reporting dashboards remain future work.
