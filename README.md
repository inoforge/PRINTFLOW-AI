# PrintFlow AI

PrintFlow AI is a print-order portal for document intake, server-side quotes, payment review, and approved job handoff to a local mock print agent.

It gives customers a price before they submit an order and lets print shop staff verify payment before releasing the job.

## Features

- Upload PDF, DOCX, JPEG, or PNG files. Confirm the page count and select paper size, color mode, copies, duplex, and orientation.
- Calculate an itemized quote from versioned pricing rules and look up a job by reference.
- Sign in as an administrator to review orders and pricing, confirm payment, and approve jobs.
- Run a .NET worker that claims approved jobs, downloads their documents, and reports simulated print results.

## Tech stack and layout

| Path | Stack and role |
| --- | --- |
| `apps/web/` | React, TypeScript, Vite, and Tailwind CSS customer and admin interface |
| `apps/api/` | ASP.NET Core on .NET 10, Identity/JWT, pricing, uploads, and job endpoints |
| `apps/api/Data/` | Entity Framework Core models, SQL Server migrations, and development seed |
| `apps/print-agent/` | .NET 10 Worker Service with the mock provider |
| `tests/unit/` | xUnit tests for pricing, upload checks, and job state transitions |
| `PrintFlowAI.slnx` | .NET solution for API, agent, and tests |

## Local setup

Install the .NET 10 SDK, Node.js 24 with npm, Docker with Compose v2, and PowerShell 7.2 or later. Run from the repository root. Set distinct local SQL Server and development admin passwords. Generate a local device key with the following command and use the same value for both the API and agent prompts.

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

```powershell
$env:MSSQL_SA_PASSWORD = Read-Host 'Local SQL Server password' -MaskInput
$env:ConnectionStrings__PrintFlow = "Server=localhost,1433;Database=PrintFlowAI;User Id=sa;Password=$env:MSSQL_SA_PASSWORD;TrustServerCertificate=True;Encrypt=False"
$env:Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:DEV_ADMIN_EMAIL = 'admin@example.local'
$env:DEV_ADMIN_PASSWORD = Read-Host 'Local admin password' -MaskInput
$env:PrintAgent__DeviceKey = Read-Host 'Local print-agent device key' -MaskInput

docker compose up -d --wait sqlserver
dotnet dev-certs https --trust
dotnet restore PrintFlowAI.slnx
dotnet run --project apps/api/PrintFlow.Api.csproj --launch-profile https
```

The API applies SQL Server migrations at startup and seeds the admin from those credentials in Development. Development OpenAPI is at `https://localhost:7157/openapi/v1.json`.

Start the web app in a separate terminal at the repository root.

```powershell
Set-Location apps/web
npm ci
npm run dev
```

Open `http://localhost:5173`. The frontend uses `https://localhost:7157` by default.

To try the agent, open another PowerShell terminal at the repository root and enter the same device key set in the API terminal.

```powershell
$env:PrintAgent__DeviceKey = Read-Host 'Same local device key as the API' -MaskInput
dotnet run --project apps/print-agent/PrintFlow.PrintAgent.csproj
```

The agent connects to the same local HTTPS API. An administrator records payment confirmation manually.

## Checks

Run these commands from the repository root.

```powershell
dotnet test PrintFlowAI.slnx
Set-Location apps/web
npm ci
npm run lint
npm run build
```

See the [architecture](docs/ARCHITECTURE.md), [API](docs/API.md), [database](docs/DATABASE.md), and [print agent](docs/PRINT-AGENT.md) documentation. See [LICENSE](LICENSE).

## Screenshots / Demo

- Screenshot — TODO
- Hosted demo — TODO
