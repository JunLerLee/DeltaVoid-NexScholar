# NexScholar — Research Event & Workshop Management System

**Developed by:** Group DeltaVoid  
**Industry Client:** NexScholar Sdn. Bhd.  
**Technology Stack:** C# / ASP.NET Core / Entity Framework Core / SQL Server  

A responsive C# web application built for NexScholar Sdn. Bhd. to manage free and paid research workshops for researchers, postgraduate students, and academics from initial registration through verified certificate issuance. The system consolidates registrations, payments, FIFO waitlists, attendance, feedback, and refunds into a single unified booking record, eliminating manual bank-transfer reconciliation and allowing participants to check their real-time status from mobile devices.

---

## System Architecture

Because the payment provider must operate independently of the core booking application, the solution is structured as two decoupled C# / ASP.NET Core services communicating over HTTP with HMAC-signed webhooks:

1. **`NexScholar.Web` (Core Application — ASP.NET Core MVC / Web API)**
   * Manages event lifecycles, role-based access control (RBAC), single-booking enforcement, FIFO waitlist promotion, QR attendance, feedback, and PDF certificate generation.
   * Runs a background worker (`BackgroundService`) to expire unpaid seat holds (e.g., 10-minute TTL), promote queued applicants, and trigger automated refunds at registration close.
   * Exposes an idempotent webhook endpoint that validates cryptographic signatures, amounts, currencies, and booking references before mutating booking state.
2. **`NexScholar.PaymentGateway` (Simulated Payment Provider — Standalone ASP.NET Core Service)**
   * Runs as an independent service with its own hosted checkout page and simulated test card processor.
   * Dispatches signed asynchronous payment notifications to `NexScholar.Web` and processes automated refund API requests.

### Technology Stack *(Update to match `.csproj` versions)*

| Layer | Technology |
| :--- | :--- |
| **Language & Runtime** | C# / .NET `[e.g., .NET 8 / .NET 9 / .NET 10]` |
| **Web Framework** | ASP.NET Core MVC / Razor Pages & Web API |
| **ORM & Database** | Entity Framework Core + Microsoft SQL Server |
| **Authentication & RBAC** | ASP.NET Core Identity (Role- & Resource-based Authorization) |
| **Background Processing** | `IHostedService` / `BackgroundService` (Hold expiration & deadline jobs) |
| **QR Code & PDF Generation** | `[e.g., QRCoder]` & `[e.g., QuestPDF]` |
| **Testing** | `[e.g., xUnit / NUnit]` + `WebApplicationFactory` |

---

## User Roles & Access Control

The platform enforces strict role-based and record-level data isolation across four user roles:

| Role | Core Capabilities | Data Access Boundaries |
| :--- | :--- | :--- |
| **Administrator** | Manage user accounts and roles; review registrations, attendance, payments, refunds, and ratings across all events. | Full read/audit visibility across all events and financial records. |
| **Organiser** | Create, publish, update, or cancel events; assign trainers; monitor queue and payment statuses; scan QR codes to record attendance. | May view payment records **only** for events they manage. |
| **Trainer** | Upload learning materials for assigned workshops; view aggregated participant feedback per session. | Views feedback summaries **only**—strictly no participant names or payment details. |
| **Participant** | Browse events, register, pay online, track booking/queue/refund status, access materials, submit feedback, and download certificates. | May view **only** their own bookings, payments, and refunds. |

---

## Core Functional Requirements

### 1. Event Registration & FIFO Waitlist
* **Event Listing:** Displays title, assigned trainer, date, time, venue or online meeting link, fee, capacity, and registration deadline.
* **Single Active Booking:** Enforces a strict constraint of at most one active booking per participant per event.
* **Instant Free Confirmation:** Free events confirm immediately if capacity is available.
* **Paid FIFO Queue:** When a paid event reaches capacity, applicants pay upfront upon joining the first-in, first-out queue.
* **Automated Promotion & Queue Exit:** When a spot opens before the registration deadline, the system automatically promotes and confirms the first participant in the queue; participants can view their real-time queue position or leave the queue at any time for an automatic full refund.
* **In-App Notifications:** Displays booking updates, queue changes, refund statuses, event reminders, and cancellations directly inside the application.

### 2. Simulated Payment Gateway, Holds & Automated Refunds
* **Decoupled Checkout:** Bookings are never confirmed merely by clicking a UI button; payments route through the standalone gateway checkout service supporting test cards for **Successful**, **Declined**, and **Failed** outcomes.
* **Capacity Holds (TTL):** Starting a payment for an open seat locks that seat for a fixed duration (e.g., 10 minutes), during which both held and confirmed seats count against event capacity; if payment fails to complete in time, the hold expires and the seat transfers to the next person in the queue.
* **Signed Webhook Verification:** Before confirming a booking, the core application verifies the notification's cryptographic signature, amount, currency, and booking reference, rejecting and logging any tampered or mismatched payload.
* **Idempotent Processing:** Duplicate or replayed payment notifications are safely deduplicated so a booking is never confirmed twice and no duplicate payment record is created.
* **Automated Refund Rules:** Full refunds are issued automatically via the gateway—each tracked with its own refund record and visible completion status—whenever:
  * A payment succeeds after its seat hold has already expired.
  * A waitlisted participant does not receive a seat before registration closes.
  * A waitlisted participant leaves the queue.
  * An organiser cancels the event.

### 3. Attendance, Feedback & Certificate Verification
* **Materials & QR Pass:** Confirmed participants gain access to trainer-uploaded learning materials and receive a unique event QR code.
* **Idempotent Check-In:** Organisers scan participant QR codes to record attendance; scanning an already checked-in participant displays the existing attendance record without creating a duplicate entry.
* **Feedback-Gated PDF Certificates:** Attendees submit a rating and comments after the workshop; PDF certificates are generated **only** for participants who have both a recorded attendance and submitted feedback.
* **Public Verification:** Every issued certificate embeds a unique verification ID that third parties can validate via a dedicated certificate verification page.

---

## Repository Structure

```text
DeltaVoid-NexScholar/
├── NexScholar.sln
├── src/
│   ├── NexScholar.Web/               # Main ASP.NET Core application (MVC, RBAC, Workers, Webhooks)
│   ├── NexScholar.PaymentGateway/    # Standalone simulated payment provider & checkout UI
│   └── NexScholar.Shared/            # Shared DTOs, HMAC signing helpers, and webhook contracts
├── tests/
│   └── NexScholar.Tests/             # Automated unit & integration tests (idempotency, holds, RBAC)
├── docs/
│   ├── requirements.md               # Software Requirements Specification (SRS)
│   ├── database-design.md            # ERD, schema definitions & concurrency constraints
│   ├── ui-sketches/                  # Wireframes and responsive interface sketches
│   ├── api-documentation.md          # Core & Payment Gateway API + signed webhook payload spec
│   ├── test-results.md               # Automated & manual test execution evidence
│   └── user-guide.md                 # Short end-user guide for all 4 roles
└── README.md
```

---

## Prerequisites & Local Setup

### Prerequisites
* .NET SDK `[e.g., 8.0 / 9.0 / 10.0]`
* SQL Server (LocalDB, SQL Server Express, or Docker SQL Server)
* EF Core CLI (`dotnet tool install --global dotnet-ef`)
* Visual Studio `[2022 / 2026]` or VS Code

### 1. Clone the Repository
```bash
git clone <your-repository-url>
cd DeltaVoid-NexScholar
```

### 2. Configure Environment & Secrets
Configure the connection string and shared webhook signing key in `appsettings.Development.json` (or via `dotnet user-secrets`) for **both** services:

**`src/NexScholar.Web/appsettings.Development.json`**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexScholarDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "PaymentGateway": {
    "BaseUrl": "https://localhost:7002",
    "WebhookSecret": "<replace-with-shared-hmac-secret>",
    "HoldDurationMinutes": 10
  }
}
```

**`src/NexScholar.PaymentGateway/appsettings.Development.json`**
```json
{
  "GatewaySettings": {
    "CallbackUrl": "https://localhost:7001/api/webhooks/payment",
    "WebhookSecret": "<replace-with-same-shared-hmac-secret>"
  }
}
```

### 3. Apply Database Migrations & Seed Data
```bash
dotnet ef database update --project src/NexScholar.Web
```

### 4. Run Both Services
Start the Payment Gateway service and the Main Web Application concurrently (in two terminals, or via Multiple Startup Projects in Visual Studio):

```bash
# Terminal 1 — Simulated Payment Gateway
dotnet run --project src/NexScholar.PaymentGateway

# Terminal 2 — NexScholar Main Web Application
dotnet run --project src/NexScholar.Web
```

Default local endpoints *(adjust to match `launchSettings.json`)*:
* **Main Application:** `https://localhost:7001`
* **Payment Gateway:** `https://localhost:7002`

---

## Test Accounts & Simulated Payment Cards

### Seeded Accounts *(Update with actual seeded credentials)*

| Role | Email | Password |
| :--- | :--- | :--- |
| **Administrator** | `admin@nexscholar.local` | `[TBD]` |
| **Organiser** | `organiser@nexscholar.local` | `[TBD]` |
| **Trainer** | `trainer@nexscholar.local` | `[TBD]` |
| **Participant** | `participant@nexscholar.local` | `[TBD]` |

### Gateway Test Card Numbers *(Update to match gateway implementation)*

| Scenario | Card Number | Expiry | CVV | Expected Gateway Outcome |
| :--- | :--- | :--- | :--- | :--- |
| **Success** | `[e.g., 4242 4242 4242 4242]` | Any future | Any 3 digits | Payment captured; signed `SUCCEEDED` webhook sent. |
| **Declined** | `[e.g., 4000 0000 0000 0002]` | Any future | Any 3 digits | Card declined; signed `DECLINED` webhook sent. |
| **Failed** | `[e.g., 4000 0000 0000 0099]` | Any future | Any 3 digits | Processing error; signed `FAILED` webhook sent. |

---

## Payment Webhook Contract *(Reference)*

Every callback from `NexScholar.PaymentGateway` to `NexScholar.Web` includes an HMAC signature header (`X-NexScholar-Signature`) computed over the raw request body using the shared secret.

```json
{
  "eventId": "evt_01J...",
  "transactionId": "txn_01J...",
  "bookingReference": "BK-2026-00030",
  "status": "SUCCEEDED",
  "amount": 50.00,
  "currency": "MYR",
  "timestampUtc": "2026-12-17T08:00:00Z"
}
```

Verification rules enforced on receipt:
1. Validate `X-NexScholar-Signature` using constant-time comparison.
2. Confirm `amount`, `currency`, and `bookingReference` match the stored payment/booking record.
3. Log and return `400`/`401` on any validation mismatch without altering booking status.
4. Check `eventId` / `transactionId` uniqueness to guarantee idempotency on duplicate deliveries.

---

## Client Demonstration & Acceptance Walkthrough

The application includes seed data / test tooling to execute NexScholar's exact acceptance scenario end-to-end:

* **Baseline Setup:** Paid workshop with **30 places at RM50 each**, initialized with **29 confirmed bookings**, **1 participant currently holding a seat in checkout**, and **5 paid participants in the FIFO queue**.
* **Step 1 — Hold Expiry & Auto-Promotion:** Allow the active payment hold to expire; verify that Queue #1 is automatically promoted and confirmed.
* **Step 2 — Late Payment Auto-Refund:** Complete the payment for the expired hold; verify the system detects the expired hold and automatically issues a RM50 refund.
* **Step 3 — Tampered Webhook Rejection:** Send a modified payment notification (invalid signature or altered amount); verify rejection and audit logging.
* **Step 4 — Webhook Idempotency:** Replay a valid payment notification twice; verify only a single payment record is persisted.
* **Step 5 — Registration Close & Queue Refunds:** Close workshop registration; verify the remaining 4 queued participants are automatically refunded RM50 each.
* **Step 6 — Attendance Idempotency:** Scan one confirmed participant's QR code twice; verify the second scan displays the existing check-in record without duplicating attendance.
* **Step 7 — Certificate Gating & Verification:** Attempt certificate download prior to feedback submission (blocked), submit rating and comments, download the generated PDF certificate, and validate its unique ID on the public verification page.

### Expected Financial Reconciliation Report (Post-Demo)

| Metric | Expected Value | Breakdown |
| :--- | :--- | :--- |
| **Confirmed Bookings** | **30** | 29 initial + 1 promoted from queue |
| **Total Received** | **RM1,750** | 29 confirmed + 5 queued + 1 expired-hold completion (35 × RM50) |
| **Total Refunded** | **RM250** | 1 expired-hold refund + 4 unplaced queue refunds (5 × RM50) |
| **Net Revenue** | **RM1,500** | 30 confirmed seats × RM50 |

---

## Submission Deliverables Index

| Deliverable | Location |
| :--- | :--- |
| Requirements Specification | [`docs/requirements.md`](docs/requirements.md) |
| Database Design & ERD | [`docs/database-design.md`](docs/database-design.md) |
| Interface Sketches | [`docs/ui-sketches/`](docs/ui-sketches/) |
| API & Payment Gateway Documentation | [`docs/api-documentation.md`](docs/api-documentation.md) |
| Test Results | [`docs/test-results.md`](docs/test-results.md) |
| User Guide | [`docs/user-guide.md`](docs/user-guide.md) |

---

## Team DeltaVoid

| Name | Matric No. | Role / Module Ownership |
| :--- | :--- | :--- |
| `<Member 1>` | `<Matric No.>` | `<e.g., Core Booking Engine & FIFO Queue>` |
| `<Member 2>` | `<Matric No.>` | `<e.g., Simulated Payment Gateway & Webhooks>` |
| `<Member 3>` | `<Matric No.>` | `<e.g., QR Attendance, Feedback & PDF Certificates>` |
| `<Member 4>` | `<Matric No.>` | `<e.g., RBAC, Admin Reporting & UI/UX>` |
