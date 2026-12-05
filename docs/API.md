# API

The API uses JSON, except document upload, which uses multipart form data. Development OpenAPI is exposed at `/openapi/v1.json`.

## Customer endpoints

| Method and path | Description |
|---|---|
| `POST /api/documents` | Validate a PDF, DOCX, JPEG, or PNG and save it privately. Form field: `file`. |
| `POST /api/quotes` | Calculate a quote from the current pricing rules and submitted options. |
| `POST /api/jobs` | Create an `AwaitingPayment` job and pending payment. Requires an `Idempotency-Key` header. |
| `GET /api/jobs/{reference}` | Return public job status and quote total by high-entropy reference. |
| `POST /api/auth/login` | Issue a short-lived access token for a staff account. |

The API does not infer a reliable page count in the current version. Customers must confirm the count before requesting a quote.

## Staff endpoints

Staff operations below require a JWT with the `Admin` role.

| Method and path | Description |
|---|---|
| `GET /api/admin/jobs` | List the most recent 100 jobs. |
| `GET /api/admin/pricing` | Read the current pricing configuration. |
| `PUT /api/admin/pricing` | Validate and publish new rates as the next pricing version. |
| `POST /api/admin/jobs/{id}/confirm-payment` | Record manual payment confirmation and move the job to `AwaitingApproval`. |
| `POST /api/admin/jobs/{id}/approve` | Move a confirmed, paid job to `Queued`. |

## Print Agent endpoints

These endpoints require the `X-Print-Agent-Key` header. A claim returns a short-lived lease token; reporting the result additionally requires `X-Print-Lease`.

| Method and path | Description |
|---|---|
| `POST /api/print-agent/jobs/claim` | Atomically claim a paid, approved job. |
| `GET /api/print-agent/jobs/{documentId}/document` | Download a private file for the trusted agent. |
| `POST /api/print-agent/jobs/{id}/result` | Report the provider result for the active lease. |

No endpoint exposes a document through a predictable public URL. API authentication does not yet include refresh tokens or customer accounts.
