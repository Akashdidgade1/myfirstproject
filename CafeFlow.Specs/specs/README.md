# CafeFlow Product Specification - Summary

**Version**: 1.0.0
**Status**: In Progress
**Created**: 2026-12-24
**Last Updated**: 2026-12-31

## Overview

This document provides a comprehensive summary of the CafeFlow restaurant management system specifications, mapping the complete end-to-end workflow across all modules.

## Spec Kit Deliverables

### Feature Specification

| Feature | Specification |
|---|---|
| CafeFlow MVP Completion | [`001-cafeflow-mvp-completion/spec.md`](./001-cafeflow-mvp-completion/spec.md) |

The feature specification passed the requirements quality checklist. Planning is recorded in the feature folder; implementation and verification are in progress.

The following 13 specifications have been created as required:

| # | Specification | File |
|---|---------------|------|
| 1 | Customer Ordering | `specs/customer-ordering.md` |
| 2 | Waiter Operations | `specs/waiter-operations.md` |
| 3 | Table and Dining Sessions | `specs/dining-sessions.md` |
| 4 | Kitchen Display System | `specs/kitchen-display.md` |
| 5 | Cashier and Billing | `specs/cashier-billing.md` |
| 6 | Manager Dashboard | `specs/manager-dashboard.md` |
| 7 | Owner Dashboard | `specs/owner-dashboard.md` |
| 8 | Real-Time Notifications | `specs/real-time-notifications.md` |
| 9 | Data Model | `specs/data-model.md` |
| 10 | API Contracts | `specs/api-contracts.md` |
| 11 | Business Rules | `specs/business-rules.md` |
| 12 | Test Scenarios | `specs/test-scenarios.md` |
| 13 | End-to-End Workflow Mapping | `specs/workflow-mapping.md` |

## Key Architectural Decisions

### 1. Session-Centric Architecture
Dining sessions are the central unit connecting tables, orders, kitchen, and billing. This design ensures:
- Single source of truth for table status
- Consolidated billing per session
- Proper audit trail for all activities

### 2. Dual-Channel Ordering
Customers can order via QR code OR through a waiter, but both channels feed into a single unified order engine:
- Same order lifecycle regardless of source
- Same kitchen routing regardless of source
- Same billing regardless of source

### 3. Real-Time Communication via SignalR
All status updates, notifications, and dashboard refreshes use SignalR for:
- New kitchen orders
- Order status changes
- Food-ready notifications
- Table status updates
- Manager/Owner dashboard updates

### 4. Role-Based Access Control
Six distinct roles with specific permissions:
- **Owner**: Full access to all features and data
- **Manager**: Management features, reports, configuration
- **Waiter**: Order taking, table management, status tracking
- **Kitchen**: Kitchen display and order status updates
- **Cashier**: Billing, payments, refunds
- **CustomerQR**: Limited access via QR session token

## Order Lifecycle

```
Draft → Submitted → Accepted → Preparing → Ready → Served → Completed
```

## Dining Session Lifecycle

```
Available → Reserved → Occupied → BillingRequested → PaymentPending → Closed → Available
```

## Unresolved Business Decisions

The following business decisions need clarification before implementation:

### Session Management
1. **Reservation Duration**: How long should a Reserved session remain active before auto-closing?
2. **Session Timeout**: Should Occupied sessions auto-transition to Billing Requested after inactivity?
3. **Table Release**: Can a waiter release a table without closing the session (e.g., customer left)?
4. **Multi-Session Tables**: Should some tables support multiple simultaneous sessions (e.g., large parties)?

### Payment Processing
5. **Payment Verification**: How should UPI and card payments be verified (gateway callback, manual entry, etc.)?
6. **Refund Authorization**: Who can authorize refunds and what is the approval process?
7. **Split Payments**: Should there be limits on number of payment methods per transaction?

### Kitchen Operations
8. **Station Assignment**: Should station assignment be automatic (based on menu item) or manual?
9. **Prep Time Display**: Should estimated prep times be configurable per item?
10. **Order Priority**: Should urgent/priority orders be highlighted differently?

### Reporting and Analytics
11. **Report Granularity**: Should reports be hourly, daily, weekly, or monthly?
12. **Data Retention**: How long should historical data be retained?
13. **Export Formats**: Should reports be exportable to CSV, PDF, or other formats?

### System Configuration
14. **Tax Rate Storage**: Should tax rates be stored as simple percentages or with complex rules?
15. **Menu Versioning**: Should menu items be versioned or updated in place?
16. **API Versioning**: Should API be versioned (e.g., /api/v1/)?

## Test Coverage

The test scenarios specification includes:
- 6 Customer Ordering test scenarios
- 8 Waiter Operations test scenarios
- 4 Kitchen Display test scenarios
- 8 Cashier and Billing test scenarios
- 4 Manager Dashboard test scenarios
- 4 Owner Dashboard test scenarios
- 3 Real-Time Notifications test scenarios

## Current Delivery Status

- QR customer ordering supports staff-issued two-hour table links, menu display, server-priced order submission, status refresh, progress tracking, and bill requests.
- Kitchen routing, waiter serve transitions, audit history, refund recording, concurrent payment protection, and restaurant-scoped operational queries are implemented.
- **10 API integration tests pass**. The Angular build passes, the QR-to-paid-session Playwright flow passes, and Playwright passes at 360px and 768px viewport widths.
- Remaining known limitations include external payment-gateway settlement, durable distributed idempotency, multi-server concurrency coordination, and some dashboard/export/reporting features beyond the implemented daily-sales view.

## Document References

- Product Vision: `requirements/product-vision.md`
- Customer Ordering: `specs/customer-ordering.md`
- Waiter Operations: `specs/waiter-operations.md`
- Dining Sessions: `specs/dining-sessions.md`
- Kitchen Display: `specs/kitchen-display.md`
- Cashier/Billing: `specs/cashier-billing.md`
- Manager Dashboard: `specs/manager-dashboard.md`
- Owner Dashboard: `specs/owner-dashboard.md`
- Real-Time Notifications: `specs/real-time-notifications.md`
- Data Model: `specs/data-model.md`
- API Contracts: `specs/api-contracts.md`
- Business Rules: `specs/business-rules.md`
- Test Scenarios: `specs/test-scenarios.md`
- Workflow Mapping: `specs/workflow-mapping.md`