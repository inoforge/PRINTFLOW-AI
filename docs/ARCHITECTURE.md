# Architecture

```mermaid
flowchart LR
  Customer[Customer browser] --> Web[React and Vite]
  Staff[Staff browser] --> Web
  Web -->|HTTPS JSON and multipart upload| API[ASP.NET Core API]
  API --> DB[(SQL Server)]
  API --> PrivateFiles[Private file storage]
  Agent[Local .NET Print Agent] -->|Device key and job lease| API
  Agent --> Mock[Mock Print Provider]
```

The web app is a client of the API; authoritative validation, pricing, payment state, job state, and file storage remain server-side. The API is organized around endpoint, service, model, and EF Core data layers. SQL Server is the only supported persistent database in this implementation.

Uploads are stored under a non-public application data directory with generated names. Public tracking exposes a high-entropy job reference and status only. The Print Agent uses a shared device key plus a per-claim lease token. The API claim query uses SQL Server row locks and returns only paid jobs that have been approved.

Prices are attached to a quote snapshot and pricing version at job submission. Changes to the current pricing configuration should affect future quotes, not existing jobs.

## Current boundaries

The Print Agent includes only a Mock Print Provider. A simulated success means that the software test path completed; it does not mean a printer accepted or physically produced the pages. AI, external payments, and physical printer providers are intentionally not configured.
