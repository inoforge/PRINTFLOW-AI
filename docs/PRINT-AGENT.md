# Print Agent

`apps/print-agent` is a separate .NET Worker Service that polls the API, claims paid and approved jobs, downloads their files over HTTPS, and reports the provider result. The API protects the agent routes with `X-Print-Agent-Key` and requires the per-job `X-Print-Lease` to report a result. Leases expire after two minutes and failed jobs have at most three claims.

The current provider is `MockPrintProvider`. It reads the uploaded file and reports a simulated completion for development. It does not submit the file to Windows printing infrastructure, enumerate printers, or verify physical output. Do not describe mock completion as real printing.

Set `PrintAgent:ApiBaseUrl` to the API's HTTPS URL and `PrintAgent:DeviceKey` to the same random secret configured on the API. Keep the device key private and use a trusted certificate. A production Windows provider, durable local deduplication, printer registration, heartbeat, job progress, and recovery testing remain future work.
