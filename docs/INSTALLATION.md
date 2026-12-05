# Local installation

See the root [README](../README.md) for the complete Windows PowerShell setup and validation commands.

The API requires:

- SQL Server connection string `ConnectionStrings__PrintFlow`.
- A random JWT signing key of at least 32 bytes as `Jwt__SigningKey`.
- A configured allowed browser origin.
- A writable private file-storage root.

For development, SQL Server can be started with Docker Compose. Compose requires `MSSQL_SA_PASSWORD`; it does not contain a committed password. The API creates its schema by applying migrations at startup.

To provision a development administrator, set both `DEV_ADMIN_EMAIL` and `DEV_ADMIN_PASSWORD` before starting the API in the Development environment. Use a unique password that satisfies the configured Identity password policy.
