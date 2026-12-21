# NexScholar Payment Gateway & Webhook Contract

**Scope:** Shared API contract between `NexScholar.Web` (main MVC application) and `NexScholar.PaymentGateway` (external checkout & refund simulator).  
**Owner:** Member 1 (Team Leader / Architecture & Payment)  
**Shared Secret Config Key:** `PaymentGateway:WebhookSecret` (must match identically in both projects' `appsettings.json`).

---

## 1. Payment Webhook (`NexScholar.PaymentGateway` → `NexScholar.Web`)

When a checkout attempt completes on `NexScholar.PaymentGateway`, the gateway sends an HTTP `POST` request to the `callbackUrl` provided when the session was created (default: `POST /api/webhooks/payment`).

### Request Headers
| Header | Required | Value |
| :--- | :---: | :--- |
| `Content-Type` | Yes | `application/json` |
| `X-NexScholar-Signature` | Yes | Lowercase hexadecimal **HMAC-SHA256** digest of the **raw UTF-8 JSON request body**, signed with `PaymentGateway:WebhookSecret`. |

### Request Body (JSON)
```json
{
  "transactionId": "TXN-A1B2C3D4E5",
  "bookingReference": "NS-20261221-0001",
  "amount": 50.00,
  "currency": "MYR",
  "status": "Succeeded",
  "occurredAtUtc": "2026-12-21T04:55:00Z"
}
```

| Field | Type | Notes |
| :--- | :--- | :--- |
| `transactionId` | `string` | Unique gateway reference (`TXN-...`). Enforced unique in `Payments.GatewayTransactionId` to guarantee idempotency. |
| `bookingReference` | `string` | Matches `Bookings.BookingReference` in `NexScholarDb`. |
| `amount` | `decimal` | Must match `Events.Fee` (`precision(10, 2)`). |
| `currency` | `string` | ISO currency code (default `"MYR"`). Must match `Events.Currency`. |
| `status` | `string` | One of `"Succeeded"`, `"Declined"`, or `"Failed"`. |
| `occurredAtUtc` | `string` | ISO 8601 UTC timestamp. |

### Verification & Response Codes (`NexScholar.Web`)
Every incoming webhook is recorded in `WebhookAuditLogs` with its outcome:

| HTTP Status | `WebhookOutcome` | Condition |
| :---: | :--- | :--- |
| `200 OK` | `Accepted` | Valid signature, new `transactionId`, amount/currency match, booking updated inside a row-locked transaction (`UPDLOCK, ROWLOCK`). |
| `200 OK` | `DuplicateIgnored` | Valid signature, `transactionId` already exists in `Payments`. No duplicate payment or state change is performed. |
| `400 Bad Request` | `RejectedDataMismatch` | `bookingReference` not found, or `amount`/`currency` does not match the event. Transaction rolled back. |
| `401 Unauthorized` | `RejectedInvalidSignature` | Missing or invalid `X-NexScholar-Signature` (verified with `CryptographicOperations.FixedTimeEquals`). |

---

## 2. Refund Endpoint (`NexScholar.Web` → `NexScholar.PaymentGateway`)

`NexScholar.Web` calls this endpoint whenever an automatic or manual full refund is triggered (expired hold paid late, registration deadline closed with queued participants, participant leaves queue, or organiser cancels an event).

### Endpoint
`POST /api/refunds`

### Request Body (JSON)
```json
{
  "gatewayTransactionId": "TXN-A1B2C3D4E5",
  "amount": 50.00,
  "reason": "Hold expired before payment completed"
}
```

| Field | Type | Notes |
| :--- | :--- | :--- |
| `gatewayTransactionId` | `string` | Matches `GatewayTransactions.TransactionRef` in `NexScholarGatewayDb`. |
| `amount` | `decimal` | Refund amount (`precision(10, 2)`). Must not exceed original transaction amount. |
| `reason` | `string` | Human-readable reason stored in `NexScholarDb.Refunds.Reason`. |

### Success Response (`200 OK`)
```json
{
  "gatewayRefundId": "REF-9F8E7D6C5B",
  "gatewayTransactionId": "TXN-A1B2C3D4E5",
  "amount": 50.00,
  "status": "Completed",
  "processedAtUtc": "2026-12-21T04:56:00Z"
}
```

| HTTP Status | Condition |
| :---: | :--- |
| `200 OK` | Refund created (or existing refund returned) with status `"Completed"`. |
| `400 Bad Request` | Invalid amount or non-succeeded transaction. |
| `404 Not Found` | `gatewayTransactionId` does not exist in `GatewayTransactions`. |

---

## 3. Standard Test Cards (`NexScholar.PaymentGateway`)
| Card Number | Simulated Outcome |
| :--- | :--- |
| `4242 4242 4242 4242` | `Succeeded` |
| `4000 0000 0000 0002` | `Declined` |
| `4000 0000 0000 9995` | `Failed` |