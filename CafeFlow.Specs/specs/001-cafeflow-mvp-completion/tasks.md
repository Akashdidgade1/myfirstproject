# Tasks: CafeFlow MVP Completion

**Input**: [Design documents](./)
**Prerequisites**: [spec.md](./spec.md), [plan.md](./plan.md), [research.md](./research.md), [data-model.md](./data-model.md)

## Phase 1: Baseline API Contracts

**Purpose**: Make existing end-to-end behavior inspectable and prevent regressions.

- [x] T001 [US1] Replace EF entity serialization in `CafeFlow.Api/Controllers/OrdersController.cs` with an explicit order response projection.
- [x] T002 [US1] Add an API integration assertion for `GET /api/orders/{id}` including persisted item details in `CafeFlow.Api.Tests/ApiSmokeTests.cs`.
- [ ] T003 [US1] Run the QR-to-paid-session Playwright flow against the rebuilt local API and Angular servers; API tests and Angular build pass, but the currently running API predates the QR endpoints.

## Phase 2: User Story 1 - QR Dining Session (P1)

**Goal**: A QR customer can securely browse a restaurant menu, submit and track orders, request billing, and complete a session.

- [x] T004 [P] [US1] Specify QR token lifetime, replacement, session-close revocation, and customer endpoint behavior in `CafeFlow.Specs/specs/001-cafeflow-mvp-completion/spec.md`.
- [x] T005 [US1] Implement table-scoped QR token validation, menu/order/status, and bill-request endpoints in `CafeFlow.Api/Controllers/QrOrderingController.cs`.
- [x] T006 [US1] Implement QR link generation, customer menu/cart/order/status UI, and refresh recovery in `CafeFlow.Frontend/src/app/`.
- [x] T007 [US1] Add QR authorization and customer ordering integration coverage in `CafeFlow.Api.Tests/ApiSmokeTests.cs`.
- [x] T008 [US1] Add a Playwright customer QR-to-paid-session flow in `CafeFlow.Frontend/e2e/service-workflow.spec.ts`.

## Phase 3: User Story 2 - Waiter-Assisted Tables and Orders (P1)

**Goal**: Waiters manage assigned tables and order lifecycle consistently with QR ordering.

- [x] T009 [US2] Enforce restaurant/table/waiter scope on session creation in `CafeFlow.Api/Controllers/SessionsController.cs`.
- [x] T010 [US2] Enforce session, menu item, and station restaurant consistency when creating orders in `CafeFlow.Api/Controllers/OrdersController.cs`.
- [ ] T011 [US2] Add order-item served/status transitions and audit data in the API/domain model.
- [ ] T012 [US2] Add API tests for cross-restaurant rejection, invalid transitions, and duplicate active sessions in `CafeFlow.Api.Tests/`.
- [ ] T013 [US2] Verify waiter floor/table assignment and serve/bill flow in `CafeFlow.Frontend/e2e/`.

## Phase 4: User Story 3 - Kitchen, Billing, and Operations (P1)

**Goal**: Kitchen stations receive correctly scoped tickets; payment, refunds, reporting, and live updates preserve integrity.

- [ ] T014 [US3] Enforce active station and restaurant ownership in kitchen routing in `CafeFlow.Api/Controllers/OrdersController.cs` and `KitchenController.cs`.
- [ ] T015 [US3] Make invoice/payment balance checks safe under concurrent requests in `CafeFlow.Api/Controllers/BillingController.cs` and `PaymentsController.cs`.
- [ ] T016 [US3] Implement authorized refund recording with reason, actor, and payment-balance validation in `CafeFlow.Api/Controllers/PaymentsController.cs`.
- [ ] T017 [US3] Scope reports and operational queries to the authenticated user's restaurant in `CafeFlow.Api/Controllers/`.
- [ ] T018 [US3] Add targeted tests for station routing, concurrent/over-balance payment, refunds, and restaurant authorization in `CafeFlow.Api.Tests/`.
- [ ] T019 [US3] Verify SignalR reconnect/refresh behavior and responsive layouts at 360px and tablet widths in `CafeFlow.Frontend/`.

## Phase 5: Schema and Acceptance Verification

**Purpose**: Close cross-cutting acceptance criteria without risking existing SQL data.

- [x] T020 Preserve the historical EF migration, add a current-model migration baseline, and document safe SQL Server migration steps.
- [ ] T021 Reconcile all requirements FR-001–FR-020 and success criteria SC-001–SC-010 against automated test evidence in `CafeFlow.Specs/specs/001-cafeflow-mvp-completion/`.
- [ ] T022 Update `CafeFlow.Specs/specs/README.md` with final delivered scope and remaining known limitations.
- [x] T023 [US3] Add and run one Playwright UI test covering Owner, Waiter, Kitchen, and Cashier demo workspaces in `CafeFlow.Frontend/e2e/role-access.spec.ts`.

## Dependencies and Execution

- T001 precedes T002; T003 verifies their baseline.
- T004 precedes T005 and T006; T007 depends on T005; T008 depends on T006 and T007.
- T009 and T010 precede the related waiter/order tests T012 and T013.
- T014–T018 depend on the shared API/domain behavior; T019 can proceed independently.
- T020 must precede any database schema/index change relied upon by SQL Server.
- T021 and T022 depend on completion of the intended feature scope.
