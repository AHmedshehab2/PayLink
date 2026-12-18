# Operations and notification delivery

## Settlement import and daily totals

In Development, the API exposes:

- `POST /api/operations/billers/{billerId}/settlement?settlementDate=YYYY-MM-DD`
- `GET /api/operations/payment-totals?date=YYYY-MM-DD`

The upload body is CSV (`text/csv` or `application/csv`) with a header containing `reference`, `status`, and `bill_amount` (or `biller_transaction_reference`, `biller_status`, and `amount`). Include `X-File-Name`. The upload is limited to 10 MB and 100,000 data rows. Settlement comparisons create discrepancy records and do not alter payment state.

These operational endpoints are limited to Development until Phase 4 authentication and Support/Admin authorization are configured.

## Notification provider endpoints

The payment transaction writes pending SMS and push notifications to the database. The API background worker checks the outbox every 30 seconds and sends each notification to the configured provider endpoint. Configure each channel through environment variables or a secret store:

```text
Notifications__Sms__Endpoint
Notifications__Sms__ApiKey
Notifications__Push__Endpoint
Notifications__Push__ApiKey
Notifications__Email__Endpoint
Notifications__Email__ApiKey
```

The sender sends a JSON object containing `notificationId`, `userId`, `paymentId`, `channel`, `templateCode`, `recipient`, and `body`. The optional API key is sent as `X-Api-Key`. A successful 2xx response marks the notification Sent. Delivery errors are retried up to three times after the initial attempt; after the fourth failed attempt the notification becomes Undelivered. Provider endpoints and credentials are not included in the repository.

Provider endpoints should treat `notificationId` as an idempotency key so a network timeout after provider acceptance does not produce duplicate messages.
