# Feature Specification: CafeFlow MVP Completion

**Feature Branch**: `001-cafeflow-mvp-completion`

**Created**: 2026-12-24

**Status**: In Progress

**Input**: User description: "Complete the CafeFlow MVP with QR and waiter-assisted ordering, unified dining sessions, kitchen coordination, billing, payments, real-time updates, and role-based operations."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Operate a Complete QR Dining Session (Priority: P1)

A customer scans the table QR code, reviews the menu, builds an order, submits it, tracks its progress, requests assistance or billing, and receives an itemized invoice. The dining session remains associated with the same table until all payments are complete and the session is closed.

**Why this priority**: QR ordering is the primary self-service value of CafeFlow and must work as a complete experience rather than a menu-only demo.

**Independent Test**: Scan a valid table QR code, place an order, observe status changes, request the bill, complete payment, and verify that the table becomes available.

**Acceptance Scenarios**:

1. **Given** a valid QR session for an active table, **When** the customer opens the menu, **Then** only available menu items for the restaurant are shown with accurate names, descriptions, prices, and kitchen stations.
2. **Given** a customer has valid menu items in the cart, **When** the order is submitted, **Then** the order is associated with the dining session and sent once to the kitchen.
3. **Given** a submitted order, **When** kitchen and waiter actions update its status, **Then** the customer sees the current status through live updates or a refresh.
4. **Given** all orders are served, **When** the customer requests billing, **Then** a single itemized invoice is generated for the dining session.
5. **Given** the invoice is fully paid, **When** payment is confirmed, **Then** the dining session closes and the table becomes available.

---

### User Story 2 - Operate Waiter-Assisted Tables and Orders (Priority: P1)

A waiter signs in, views assigned floor tables, opens a dining session for an arriving customer, creates or extends orders, observes kitchen readiness, marks items served, and requests billing.

**Why this priority**: Waiter-assisted service is the fallback ordering channel and must remain synchronized with the same order and billing engine used by QR customers.

**Independent Test**: Log in as a waiter, open an available table, create an order, submit it, receive a ready notification, mark items served, and request billing.

**Acceptance Scenarios**:

1. **Given** an authenticated waiter, **When** the floor view loads, **Then** all assigned tables and their current statuses are displayed.
2. **Given** an available table, **When** the waiter opens a session, **Then** exactly one active dining session is created and the table becomes occupied.
3. **Given** an occupied dining session, **When** the waiter creates or extends an order, **Then** the order is included in the session and routed to the correct kitchen stations.
4. **Given** kitchen items become ready, **When** the waiter receives the live notification, **Then** the waiter can mark the items served and the customer can see the status.
5. **Given** an active table session with at least one billable order, **When** the waiter requests billing, **Then** the complete session is sent to the cashier for invoice generation.

---

### User Story 3 - Coordinate Kitchen and Restaurant Operations (Priority: P1)

Kitchen staff view station-filtered tickets, update preparation status, mark items ready, and release accurate notifications to waiters and customers. Managers and owners monitor operational dashboards and revenue within their authorized scope.

**Why this priority**: Kitchen coordination, real-time status, and role separation are essential operational controls for a safe MVP.

**Independent Test**: Submit a multi-station order, verify each station receives only relevant items, mark preparation complete, and confirm the resulting notifications and reporting updates.

**Acceptance Scenarios**:

1. **Given** a submitted order with items for multiple stations, **When** it reaches the kitchen, **Then** each active station receives exactly the items assigned to it.
2. **Given** a kitchen ticket, **When** staff update item or order status, **Then** allowed status transitions are enforced and relevant users receive live updates.
3. **Given** every item in an order is ready, **When** the kitchen marks it ready, **Then** the waiter and customer are notified without duplicate tickets or notifications.
4. **Given** an authenticated manager or owner, **When** a dashboard or report is requested, **Then** only data authorized for that role and restaurant scope is visible.
5. **Given** a completed and paid session, **When** reports are refreshed, **Then** sales and payment totals reflect the transaction once.

---

### Edge Cases

- A table has an active session; a second session or table assignment for that table is rejected.
- A QR token is missing, expired, revoked, or associated with the wrong table.
- An order item becomes unavailable or its price changes after the customer opens the menu.
- Two users attempt to submit or pay the same invoice concurrently.
- A connection drops during order submission or kitchen status updates.
- A partial payment is recorded; the session remains open until the full invoice is paid.
- A refund is requested for more than the original eligible payment amount.
- A kitchen item is marked ready more than once or a status transition is invalid.
- An inactive or unauthorized kitchen station receives no tickets.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST support QR and waiter-assisted orders through one session and order lifecycle.
- **FR-002**: The system MUST associate every dine-in order with exactly one active dining session.
- **FR-003**: The system MUST prevent a table from having more than one active dining session.
- **FR-004**: The system MUST validate QR session credentials before allowing menu access or order submission.
- **FR-005**: The system MUST calculate order totals from server-side menu prices at the time of ordering.
- **FR-006**: The system MUST route each order item to the active kitchen station assigned to its menu item.
- **FR-007**: The system MUST enforce allowed order, item, session, table, invoice, and payment status transitions.
- **FR-008**: The system MUST preserve submitted, cancelled, completed, and refunded records for audit and reporting.
- **FR-009**: The system MUST allow an active dining session to receive additional orders until the bill is requested or the session closes.
- **FR-010**: The system MUST generate one itemized invoice per dining session containing all billable orders, taxes, discounts, and final total.
- **FR-011**: The system MUST support full and partial payments and keep the session open until its invoice balance is paid.
- **FR-012**: The system MUST prevent payment or refund amounts from exceeding their eligible invoice or payment balance.
- **FR-013**: The system MUST notify relevant users when table, order, kitchen, invoice, payment, and session states change.
- **FR-014**: The system MUST reconnect clients to live notifications without treating stale connection state as the source of truth.
- **FR-015**: The system MUST restrict capabilities by authenticated role and restaurant scope.
- **FR-016**: The system MUST allow authorized staff to cancel or correct operational records with an audit trail.
- **FR-017**: The system MUST expose daily sales, table occupancy, kitchen progress, and active-session information to authorized roles.
- **FR-018**: The system MUST return consistent validation and business-rule errors that identify whether input, authorization, conflict, or lifecycle rules failed.
- **FR-019**: The system MUST keep menu, session, order, kitchen, invoice, and payment operations usable on mobile and tablet devices.
- **FR-020**: The system MUST provide an automated verification suite covering authentication, authorization, session uniqueness, order routing, invoice totals, payment, and session closure.

### Key Entities *(include if feature involves data)*

- **Restaurant**: Restaurant identity, location, timezone, menu, stations, users, and configured tables.
- **Table**: Physical table identity, number, capacity, location, QR data, and operational status.
- **Dining Session**: The time-bounded customer visit connecting a table, assigned waiter, orders, invoice, and lifecycle status.
- **QR Session**: Short-lived, table-scoped access credential for anonymous customer ordering.
- **Menu Category and Menu Item**: Customer-visible menu structure, prices, availability, preparation details, and kitchen station.
- **Order and Order Item**: Submitted transaction, source channel, item quantities, prices, instructions, and preparation status.
- **Kitchen Ticket**: Station-specific collection of order items requiring preparation.
- **Invoice**: Consolidated session charges, taxes, discounts, payment balance, and final status.
- **Payment and Refund**: Recorded monetary transaction, method, reference, verification state, and audit trail.
- **User**: Staff identity, role, restaurant scope, active status, and assigned responsibilities.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At least 95 percent of QR customers can complete menu browsing, order submission, status viewing, billing, and payment on their first attempt.
- **SC-002**: Submitted orders reach the relevant kitchen view within 2 seconds in normal network conditions.
- **SC-003**: At least 95 percent of end-to-end smoke tests complete a session, order, kitchen update, invoice, payment, and closure within 60 seconds.
- **SC-004**: Live table and order state changes reach connected clients within 1 second in normal operating conditions.
- **SC-005**: All generated invoices reconcile exactly to their session order totals, taxes, discounts, and recorded payments.
- **SC-006**: No table can remain with two active dining sessions under concurrent access.
- **SC-007**: Waiters can manage up to 20 assigned tables without losing session or order context.
- **SC-008**: Unauthorized role or restaurant requests are denied in at least 99 percent of negative security tests.
- **SC-009**: Core flows remain usable with screens as narrow as 360 pixels and on common tablet widths.
- **SC-010**: Automated authentication and core workflow tests pass consistently in repeated integration test runs.

## Assumptions

- The MVP serves one restaurant or a small chain through explicit restaurant-scoped data.
- Stable local or restaurant Wi-Fi is available for QR ordering and live updates.
- Printed QR codes encode a short-lived session rather than trusted permanent customer identity.
- QR ordering links expire after two hours, are invalidated when the dining session closes, and are replaced when staff issue a new link for the table.
- Payment gateways are represented by provider abstractions; external provider settlement is confirmed before final payment verification.
- Tax and discount rules are simple enough for server-side invoice calculation in MVP.
- The MVP targets mobile web and tablet browsers, not native mobile applications or hardware POS devices.
- SQL Server is used for persistent production data and an in-memory provider is used only for local development and integration tests.
- The existing CafeFlow specification set remains the detailed business reference for module-level requirements.
