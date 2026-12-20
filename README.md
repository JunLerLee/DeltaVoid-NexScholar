# NexScholar — Research Event & Workshop Management System

**Course:** SECP3106 Application Development (WBL Group Project) — Session 2026/2027  
**Industry Client:** NexScholar Sdn. Bhd.  
**Team:** DeltaVoid  
**Development Window:** 17 Dec 2026 – 21 Jan 2027  
**Jira Workspace Key:** `DV`

---

## Overview

A responsive web application built for **NexScholar Sdn. Bhd.** to manage free and paid research workshops end-to-end from a single source of truth. The system automates seat holds, first-in-first-out (FIFO) waiting lists, signed webhook payment verification, automatic refunds, QR-based attendance tracking, anonymized trainer feedback summaries, and feedback-gated PDF certificate issuance with public verification.

---

## Architecture & Tech Stack

* **Main Application (`NexScholar.Web`):** ASP.NET Core MVC (C#), ASP.NET Core Identity (4-role RBAC), Entity Framework Core, SQL Server.
* **Simulated Payment Gateway (`NexScholar.PaymentGateway`):** Separate ASP.NET Core MVC service running inside the same Visual Studio solution with its own database, standalone checkout UI, test cards, HMAC-SHA256 webhook dispatcher, and refund API.
* **Background Automation:** `.NET BackgroundService` (`PeriodicTimer` polling every 5–10 seconds) handling timed seat-hold expiries, automatic FIFO queue promotions, and post-deadline queue refunds inside SQL Server row-locked transactions (`UPDLOCK, ROWLOCK`).
* **Frontend:** Responsive Razor Views + Bootstrap.

---

## Repository Structure

```text
DeltaVoid.NexScholar.sln
├── global.json                        # Pins exact .NET SDK version across all machines
├── .gitignore                         # Excludes bin/, obj/, .vs/, *.user, and local uploads
├── docs/                              # SRS, SDD, STD, 3NF ERD, webhook & RBAC specs
└── src/
    ├── NexScholar.Web/                # Main MVC application + BackgroundService worker
    └── NexScholar.PaymentGateway/     # Separate simulated payment gateway service
```

---

## Prerequisites

All contributors and evaluators need:
* **.NET SDK** matching the version pinned in `global.json` (run `dotnet --version` to verify)
* **Visual Studio** (with ASP.NET and web development workload)
* **SQL Server LocalDB** or **SQL Server Express**
* **EF Core CLI tools:** `dotnet tool install --global dotnet-ef`

---

## Localhost Setup & Running Both Services

1. **Clone the repository**
   ```powershell
   git clone [https://github.com/](https://github.com/)<your-org-or-username>/deltavoid-nexscholar.git
   cd deltavoid-nexscholar
   ```

2. **Trust the local HTTPS development certificate (required once per machine for gateway-to-app webhooks)**
   ```powershell
   dotnet dev-certs https --trust
   ```

3. **Verify configuration**
   Check `ConnectionStrings`, `PaymentGateway:BaseUrl`, `PaymentGateway:WebhookSecret`, and `Booking:HoldDurationSeconds` (default `600` seconds; can be lowered to `30` seconds for live demonstrations) in both projects' `appsettings.json`.

4. **Apply database migrations**
   ```powershell
   dotnet ef database update --project src/NexScholar.Web
   dotnet ef database update --project src/NexScholar.PaymentGateway
   ```

5. **Run both services simultaneously**
   * Open `DeltaVoid.NexScholar.sln` in Visual Studio.
   * Right-click the Solution → **Configure Startup Projects...** → select **Multiple startup projects**.
   * Set both `NexScholar.Web` and `NexScholar.PaymentGateway` to **Start**.
   * Press **F5** (or run each project in separate terminals via `dotnet run --project`).

   | Service | Local URL |
   | :--- | :--- |
   | `NexScholar.Web` (Main App) | `https://localhost:7001` *(update to actual launchSettings port)* |
   | `NexScholar.PaymentGateway` (Checkout & API) | `https://localhost:7002` *(update to actual launchSettings port)* |

---

## Test Accounts (Seeded for Evaluation)

| Role | Email | Password | Access Scope |
| :--- | :--- | :--- | :--- |
| **Administrator** | `admin@nexscholar.test` | `<Set-Seeded-Password>` | Manage users/roles; view all registrations, attendance, payments, refunds, and ratings. |
| **Organiser** | `organiser@nexscholar.test` | `<Set-Seeded-Password>` | Manage own events, assign trainers, record QR attendance, view queue/payments for managed events only. |
| **Trainer** | `trainer@nexscholar.test` | `<Set-Seeded-Password>` | Upload learning materials for assigned workshops; view anonymized feedback summaries only. |
| **Participant** | `participant@nexscholar.test` | `<Set-Seeded-Password>` | Browse/register/pay, track own booking/queue/refund status, access materials, download certificates. |

---

## Simulated Payment Gateway Test Cards

| Card Number | Outcome |
| :--- | :--- |
| `4242 4242 4242 4242` | **Succeeded** (triggers signed `payment.succeeded` webhook) |
| `4000 0000 0000 0002` | **Declined** (triggers signed `payment.declined` webhook) |
| `4000 0000 0000 9995` | **Failed** (triggers signed `payment.failed` webhook) |

Full webhook JSON schema, `X-NexScholar-Signature` HMAC-SHA256 verification rules, and `/api/refunds` endpoints are documented in `docs/webhook-contract.md`.

---

## Team DeltaVoid — Git & Jira Workflow Rules

This repository is linked to our Jira Scrum board (`DV`) via **GitHub for Jira**. Every contributor must follow these rules so contributions are tracked cleanly and `main` never breaks:

1. **Protected `main` Branch:** Direct pushes to `main` are blocked. All work must be merged via a **Pull Request (PR)** with at least **1 approval from the Team Leader**.
2. **Branch Naming Convention:** Always branch off an up-to-date `main` and include the Jira ticket key:
   * Features: `feat/DV-12-short-description`
   * Bug fixes: `fix/DV-19-short-description`
   * Docs/chore: `docs/DV-12-srs-erd`
3. **Commit & PR Prefix Rule:** Start every commit message and PR title with the Jira key so Jira auto-links your work:
   * Example commit: `DV-7: Add global.json and multi-startup solution`
   * Example PR title: `DV-8: Implement ASP.NET Identity and 4-role RBAC`
4. **Database Migration Lock (Strict Rule):** Only the **Team Leader** generates and commits EF Core migrations (`dotnet ef migrations add`) to prevent `AppDbContextModelSnapshot.cs` merge conflicts. If your feature needs a schema change, comment on the Jira ticket; once merged, pull `main` and run `dotnet ef database update`.
5. **No Build Artifacts or Large Media:** Never commit `bin/`, `obj/`, `.vs/`, `*.user`, or test file uploads.

---

## Team & Module Ownership

| Member | Role & Ownership Domain |
| :--- | :--- |
| **Lee Jun Ler** | Team Leader — Architecture, 3NF Schema & EF Migrations, Payment Gateway, HMAC Webhooks, `BackgroundService`, PR Reviews |
| `<Member 2 Name>` | Identity, 4-Role RBAC & Ownership Filters, Admin Management, Organiser Event CRUD & Cancellation |
| `<Member 3 Name>` | Responsive UI Layout, Event Catalog, Free/Paid Registration, Live Queue & Self-Refund UI, In-App Notifications |
| `<Member 4 Name>` | QR Code Generation & Idempotent Scanner, Trainer Materials, Anonymized Feedback, PDF Certificates & Public Verification |
| `<Member 5 Name>` | Admin/Organiser Financial Dashboards, 1-Click Demo Seeder, Alpha/UAT Testing, Documentation & Video Packaging |

---

## Pre-Submission Packaging Checklist (< 50 MB Limit)

Before zipping the localhost submission archive:
1. Copy the repository into a clean export folder.
2. Delete `bin/`, `obj/`, `.vs/`, `.git/`, and any temporary uploaded files.
3. Verify the resulting `.zip` archive is **strictly under 50 MB**.
4. Test a clean extract + `dotnet ef database update` + `F5` multi-project startup on a second machine using only the instructions above.
