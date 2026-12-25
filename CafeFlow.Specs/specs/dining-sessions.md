# Feature Specification: Table and Dining Sessions

**Feature Branch**: `###-dining-sessions`

**Created**: 2026-12-24

**Status**: Draft

## User Scenarios & Testing

### User Story 1 - Create Dining Session (Priority: P1)

System creates a dining session when a customer is assigned to a table.

**Why this priority**: Dining session is the central unit connecting tables, orders, kitchen, and billing.

**Independent Test**: Assign customer to table, verify dining session is created with correct associations.

**Acceptance Scenarios**:
1. **Given** customer is assigned to table, **When** waiter creates session, **Then** dining session is created with table, waiter, and timestamp
2. **Given** session is created, **When** multiple orders are added, **Then** all orders are associated with the same session

### User Story 2 - Manage Session Lifecycle (Priority: P1)

System manages dining session through its lifecycle: Available -> Reserved -> Occupied -> Billing Requested -> Payment Pending -> Closed -> Available.

**Why this priority**: Core state machine that governs all dining operations.

**Independent Test**: Progress session through lifecycle stages, verify state transitions are valid.

**Acceptance Scenarios**:
1. **Given** table is Available, **When** customer is assigned, **Then** session status changes to Occupied
2. **Given** session is Occupied, **When** waiter requests bill, **Then** status changes to Billing Requested
3. **Given** session is Billing Requested, **When** payment is initiated, **Then** status changes to Payment Pending
4. **Given** session is Payment Pending, **When** payment is completed, **THEN** status changes to Closed
5. **Given** session is Closed, **When** next customer is assigned, **THEN** status changes to Available

### User Story 3 - Prevent Concurrent Sessions (Priority: P1)

System prevents multiple active sessions for the same table.

**Why this priority**: Critical data integrity rule - prevents double-booking and billing conflicts.

**Independent Test**: Attempt to create second session on occupied table, verify it's rejected.

**Acceptance Scenarios**:
1. **Given** table has active session, **When** attempt is made to create another session, **Then** system rejects the request with appropriate error
2. **Given** session is Closed, **When** new customer is assigned, **Then** new session is created successfully

### User Story 4 - Add Orders to Session (Priority: P1)

System allows adding multiple orders to a single dining session.

**Why this priority**: Supports the natural dining flow where customers may order in multiple rounds.

**Independent Test**: Create multiple orders in same session, verify they're all associated correctly.

**Acceptance Scenarios**:
1. **Given** session is Occupied, **When** waiter creates first order, **Then** order is associated with session
2. **Given** first order exists, **When** waiter creates second order, **Then** second order is also associated with same session
3. **Given** multiple orders exist, **When** bill is requested, **THEN** all orders are included in invoice

### User Story 5 - Session Status Tracking (Priority: P2)

System provides real-time session status tracking to all relevant parties.

**Why this priority**: Enables coordination between waiters, kitchen, cashier, and customers.

**Independent Test**: Update session status, verify all connected clients receive update.

**Acceptance Scenarios**:
1. **Given** session status changes, **When** update occurs, **Then** waiter dashboard shows new status
2. **Given** session status changes, **When** update occurs, **Then** cashier interface shows updated session
3. **Given** customer is tracking order, **When** session status changes to Closed, **THEN** they receive notification

### User Story 6 - Session History and Audit (Priority: P2)

System maintains complete history of session activities and modifications.

**Why this priority**: Required for dispute resolution, analytics, and compliance.

**Independent Test**: View session history, verify all actions are logged with timestamps and actors.

**Acceptance Scenarios**:
1. **Given** session has multiple status changes, **When** history is viewed, **Then** all changes are logged with timestamps and user IDs
2. **Given** session is closed, **When** history is accessed, **THEN** complete audit trail is available

## Requirements

### Functional Requirements

- **FR-001**: System MUST create dining sessions when customers are assigned to tables
- **FR-002**: System MUST enforce session lifecycle: Available -> Reserved -> Occupied -> Billing Requested -> Payment Pending -> Closed -> Available
- **FR-003**: System MUST prevent multiple concurrent active sessions for the same table
- **FR-004**: System MUST allow multiple orders within a single dining session
- **FR-005**: System MUST generate consolidated bills for all orders in a session
- **FR-006**: System MUST track session status changes in real-time
- **FR-007**: System MUST maintain complete audit history for session modifications
- **FR-008**: System MUST validate table availability before creating new sessions
- **FR-009**: System MUST support optional table reservation before occupancy
- **FR-010**: System MUST track who created and modified sessions

### Key Entities

- **DiningSession**: Session ID, table ID, waiter ID, status, created_at, updated_at, closed_at
- **SessionStatus**: Available, Reserved, Occupied, BillingRequested, PaymentPending, Closed
- **Table**: Table ID, number, capacity, location, status
- **SessionHistory**: History ID, session ID, action, actor ID, timestamp, details

## Success Criteria

### Measurable Outcomes

- **SC-001**: Session creation completes within 500ms
- **SC-002**: Status transitions occur within 100ms of triggering action
- **SC-003**: 100% of sessions maintain data integrity (no concurrent sessions on same table)
- **SC-004**: Complete session history available for all closed sessions

## Unresolved Business Decisions

1. **Reservation Duration**: How long should a Reserved session remain active before auto-closing?
2. **Session Timeout**: Should Occupied sessions auto-transition to Billing Requested after inactivity?
3. **Table Release**: Can a waiter release a table without closing the session (e.g., customer left)?
4. **Multi-Session Tables**: Should some tables support multiple simultaneous sessions (e.g., large parties)?

QR ordering tokens expire after two hours and are revoked when staff issue a replacement or close the dining session.