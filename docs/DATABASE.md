# Database

The API uses Entity Framework Core with SQL Server and the `PrintFlowDbContext`.

## Current entities

| Entity | Purpose |
|---|---|
| `ApplicationUser` and Identity tables | Staff credentials and role membership |
| `PricingConfiguration` | Current versioned rates and currency |
| `UploadedDocument` | Private file metadata, hash, and generated storage key |
| `PrintingJob` | Customer request, immutable quote snapshot, print options, state, and agent lease |
| `PaymentRecord` | Manual payment state and reference for a job |

Important indexes and constraints include unique document storage keys, job references and idempotency keys, one payment per job, and an index for status/time queue lookup. Amounts use decimal precision; timestamps are UTC.

## Migrations

EF Core migrations are kept in `apps/api/Data/Migrations`. Restore the local tool and apply migrations with:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project apps\api\PrintFlow.Api.csproj --startup-project apps\api\PrintFlow.Api.csproj
```

The API applies pending migrations and seeds default pricing and Identity roles at startup. Development administrator creation requires both `DEV_ADMIN_EMAIL` and `DEV_ADMIN_PASSWORD`; no fixed password is seeded.

The broader target schema (branches, QR locations, printer capabilities, audit events, notifications, refunds, and AI logs) is future work and is not represented as implemented here.
