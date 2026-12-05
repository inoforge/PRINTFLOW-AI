# Changelog

All notable project changes should be documented in this file.

The format follows Keep a Changelog principles and semantic versioning.

## [0.1.0] - 2026-12-05

### Added

- React, TypeScript, Vite, and Tailwind customer portal and staff console.
- ASP.NET Core API with EF Core, SQL Server, Identity, and JWT authentication.
- Private PDF, DOCX, JPEG, and PNG upload validation.
- Versioned server-side quote calculation and transparent breakdowns.
- Idempotent print-job submission and public job reference tracking.
- Manual payment confirmation and paid-job approval workflow.
- Mock Print Agent Worker Service with job claiming, leases, retries, and duplicate protection.
- EF Core SQL Server migrations.
- Backend unit tests for pricing, file signatures, and payment state transitions.
- Docker Compose SQL Server configuration, environment template, CI workflow, and documentation.

### Limitations

- Physical printer support is not implemented.
- The Print Agent Mock provider simulates output only.
- AI and external payment providers are not configured.
- SQL-backed integration and browser end-to-end tests require additional infrastructure.
