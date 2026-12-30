# Implementation Plan: CafeFlow MVP Completion

**Branch**: `001-cafeflow-mvp-completion` | **Date**: 2026-12-26 | **Spec**: [spec.md](./spec.md)

## Summary

Complete the CafeFlow session-centric ordering, kitchen, billing, and reporting workflows for QR customers and staff. Build on the existing ASP.NET Core API, EF Core/SQL Server data layer, Angular client, SignalR notifications, and Playwright/API tests. Work is staged by user story; the current waiter-to-kitchen-to-cashier path is a verified baseline, not evidence that the full specification is done.

## Technical Context

**Language/Version**: C# / .NET 10; TypeScript / Angular 17
**Primary Dependencies**: ASP.NET Core, Entity Framework Core 10, SignalR, Angular, Playwright
**Storage**: SQL Server for local development; EF Core InMemory for API integration tests
**Testing**: `dotnet test CafeFlow.Api.Tests/CafeFlow.Api.Tests.csproj`; `npm run build` and `npm run e2e` from `CafeFlow.Frontend`
**Target Platform**: Browser clients on mobile/tablet/desktop; ASP.NET Core API
**Project Type**: Web application (API + frontend + database library)
**Performance Goals**: Kitchen order visibility within 2 seconds; live updates within 1 second under normal network conditions
**Constraints**: Preserve the existing local SQL Server data; keep business rules enforced server-side; use explicit response DTOs rather than serializing EF entity graphs
**Scale/Scope**: One restaurant or a small chain with explicitly isolated restaurant data; three P1 user stories

## Constitution Check

No project constitution was found in the CafeFlow workspace. Apply the repository task constraints: surgical changes, server-side validation, focused tests, and no destructive database resets. SQL Server schema changes require an explicit deployment/schema strategy; API startup does not apply migrations.

## Current-State Findings

- Verified baseline: authenticated staff workflow opens a table session, submits an order, marks kitchen items ready, generates an invoice, accepts payment, and closes the session.
- API smoke tests cover login/authorization, SignalR authentication, and that core lifecycle.
- QR ordering now uses a two-hour table token, a public menu/cart/order flow, status refresh, and bill requests; staff issue the QR after opening the dining session.
- QR tokens are hashed at rest and revoked on reissue or session close. The customer page refreshes its order context from the API after reload.
- QR order attribution currently records the session's assigned waiter as the responsible staff user while marking the order source as `CustomerQR`.
- `GET /api/orders/{id}` now returns an explicit response projection; an integration regression assertion covers order item details.
- The QR-to-paid-session Playwright scenario is added but has not been run against the currently running local servers.
- Restaurant scoping, refund processing/audit, broader state-transition enforcement, and complete dashboard/report coverage need implementation or explicit verification.
- EF migrations preserve the original `InitialCreate` and add a forward migration for the remaining current model; startup initializes only the in-memory provider and does not migrate SQL Server automatically.

## Project Structure

```text
CafeFlow.Api/
  Controllers/                 # REST endpoints and business rules
  Program.cs                   # Authentication, authorization, SignalR, startup
CafeFlow.Database/
  Models/BaseEntities.cs       # Domain entities and enums
  ApplicationDbContext.cs      # EF Core mappings and indexes
CafeFlow.Api.Tests/
  ApiSmokeTests.cs             # API integration tests
CafeFlow.Frontend/
  src/app/                     # Angular staff workflows
  e2e/                         # Playwright browser tests
CafeFlow.Specs/specs/001-cafeflow-mvp-completion/
  spec.md
  plan.md
  research.md
  data-model.md
  quickstart.md
  tasks.md
```

**Structure Decision**: Extend the existing API, database library, Angular frontend, and test projects. Do not introduce another application layer or replace the current persistence setup as part of this feature.

## Delivery Strategy

1. Make existing API contracts safe and reliably testable.
2. Complete and verify waiter-assisted ordering and session lifecycle.
3. Add the missing QR customer access and order experience.
4. Close billing/payment/refund integrity and authorization gaps.
5. Complete reporting, responsive UX, reconnection, and measurable end-to-end checks.

## Complexity Tracking

No constitution violations identified.
