# Acceptance Verification Matrix

## Functional Requirements

| Requirement | Status | Evidence |
|---|---|---|
| FR-001 to FR-003 | Pass | QR/waiter order tests and duplicate-active-session assertions |
| FR-004 | Pass | QR menu/order tests reject missing and revoked tokens |
| FR-005 | Pass | Server-side menu price calculations in order and invoice tests |
| FR-006 | Pass | Active-station routing and cross-station integration coverage |
| FR-007 | Pass | Invalid kitchen and duplicate serve-transition assertions |
| FR-008 | Pass | Order item status history and refund audit records |
| FR-009 | Pass | Consolidated session order and billing workflow |
| FR-010 | Pass | Invoice totals and session reconciliation in core workflow test |
| FR-011 | Pass | Partial payment support and session remains open until paid |
| FR-012 | Pass | Concurrent payment and refund balance assertions |
| FR-013 | Implemented | SignalR events plus reconnect refresh handlers |
| FR-014 | Pass | Automatic reconnect and reconnected refresh handlers; QR status polling |
| FR-015 | Pass | Role and restaurant scoping integration assertions |
| FR-016 | Partial | Refund and cancellation audit implemented; no general record-correction workflow |
| FR-017 | Pass | Daily-sales and kitchen/table/session operational queries |
| FR-018 | Pass | Structured validation/business error responses |
| FR-019 | Pass | Playwright 360px and 768px viewport checks |
| FR-020 | Pass | 10 API integration tests plus role and end-to-end Playwright tests |

## Success Criteria

| Criterion | Status | Evidence |
|---|---|---|
| SC-001 | Limited | QR browsing, ordering, status, billing, and closure are covered end to end |
| SC-002 | Limited | Kitchen ticket updates are verified in the local workflow; no external latency measurement |
| SC-003 | Pass | Playwright and API smoke flows complete the local workflow |
| SC-004 | Implemented | SignalR event handlers and reconnect refresh are present; no 1-second network benchmark |
| SC-005 | Pass | Invoice/payment assertions reconcile totals and balance |
| SC-006 | Pass | Duplicate active-session test |
| SC-007 | Limited | Waiter floor and table UI is covered; 20-table load testing is not automated |
| SC-008 | Pass | Negative authorization, cross-restaurant, and role tests |
| SC-009 | Pass | 360px and 768px Playwright checks |
| SC-010 | Pass | 10 integration tests and Playwright suites pass in repeated local runs |

## Verification Commands

- `dotnet test CafeFlow.Api.Tests/CafeFlow.Api.Tests.csproj --no-restore`
- `npm run build`
- `npm run e2e -- --grep "staff role|staff workspace" --workers=1`
- `npm run e2e -- --grep "waiter order flows"`
