# User guide

## Customer

1. Open the customer portal (the QR destination can point to `/`).
2. Upload a PDF, DOCX, JPG, or PNG. The API validates the file signature as well as its extension and keeps the file private.
3. Confirm the page count, choose colour, paper size, orientation, copies, and duplex.
4. Request an estimate. Prices are calculated by the API, not trusted from browser input.
5. Confirm the print request and keep the generated job reference.
6. Track status from the reference page. A new job remains `AwaitingPayment`; it is not released to the Print Agent.

## Staff

Sign in at `/admin`. The current staff console is limited to listing jobs, recording a manual payment reference, and approving a confirmed job. Approval is only available after payment confirmation. No payment is charged automatically.

## Print Agent

Run the separate Worker Service with the API device key configured. The Mock Print Provider exercises the authorized queue path but does not print on physical equipment.
