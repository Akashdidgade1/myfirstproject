# Feature Specification: Manager Dashboard

**Feature Branch**: `###-manager-dashboard`

**Created**: 2026-12-24

**Status**: Draft

## User Scenarios & Testing

### User Story 1 - Monitor Active Orders (Priority: P1)

Manager views all active orders across the restaurant.

**Why this priority**: Essential for operational oversight and issue resolution.

**Independent Test**: View active orders, verify all orders are displayed with status.

**Acceptance Scenarios**:
1. **Given** orders are in various active states, **When** manager views dashboard, **Then** all orders are listed with current status
2. **Given** order status changes, **When** manager views dashboard, **THEN** status updates in real-time

### User Story 2 - Monitor Table Occupancy (Priority: P1)

Manager views real-time table occupancy status.

**Why this priority**: Critical for capacity management and staffing decisions.

**Independent Test**: View table occupancy, verify status matches actual restaurant state.

**Acceptance Scenarios**:
1. **Given** tables are in various states, **When** manager views occupancy, **THEN** all tables show correct status
2. **Given** table status changes, **When** manager views occupancy, **THEN** display updates immediately

### User Story 3 - Monitor Waiter Activity (Priority: P2)

Manager views waiter performance and activity metrics.

**Why this priority**: Enables staff management and performance optimization.

**Independent Test**: View waiter metrics, verify activity data is accurate.

**Acceptance Scenarios**:
1. **Given** waiters are working, **When** manager views activity, **THEN** each waiter's tables and status are visible
2. **Given** waiter performance data exists, **When** viewed, **THEN** metrics are displayed accurately

### User Story 4 - Monitor Kitchen Performance (Priority: P2)

Manager views kitchen performance metrics and order timing.

**Why this priority**: Helps identify bottlenecks and optimize kitchen workflow.

**Independent Test**: View kitchen metrics, verify timing data is accurate.

**Acceptance Scenarios**:
1. **Given** orders are being prepared, **When** manager views kitchen performance, **THEN** timing metrics are displayed
2. **Given** kitchen is busy, **When** viewed, **THEN** wait times are accurately reflected

### User Story 5 - Manage Menu Availability (Priority: P1)

Manager updates menu item availability in real-time.

**Why this priority**: Enables dynamic menu management based on inventory or specials.

**Implementation**: Owners and managers can edit existing menu item names, descriptions, prices, preparation times, and availability. The management menu includes unavailable items; the public restaurant menu continues to return only available items. Updates are scoped to the user's restaurant (owners may manage any restaurant), validated by the API, and broadcast to restaurant clients.

**Independent Test**: Update menu availability, verify it's reflected to customers and waiters.

**Acceptance Scenarios**:
1. **Given** menu item is out of stock, **When** manager marks it unavailable, **THEN** it disappears from customer menu
2. **Given** item is unavailable, **When** waiter views menu, **THEN** item is not selectable

### User Story 6 - Manage Reservations (Priority: P2)

Manager creates, modifies, and cancels table reservations.

**Why this priority**: Essential for advance planning and capacity management.

**Independent Test**: Create reservation, verify it's reflected in table status.

**Acceptance Scenarios**:
1. **Given** customer makes reservation, **When** manager creates it, **THEN** table is marked Reserved for that time
2. **Given** reservation exists, **When** manager modifies it, **THEN** new time is reflected

### User Story 7 - Manage Staff Shifts (Priority: P2)

Manager creates and manages staff shift schedules.

**Why this priority**: Enables proper staffing and payroll tracking.

**Independent Test**: Create shift schedule, verify it's visible to staff.

**Acceptance Scenarios**:
1. **Given** staff member is scheduled, **When** manager creates shift, **THEN** schedule is recorded
2. **Given** shift is created, **When** staff views schedule, **THEN** their shifts are visible

### User Story 8 - Review Discounts (Priority: P2)

Manager reviews and approves discount configurations.

**Why this priority**: Ensures proper discount management and prevents abuse.

**Independent Test**: Review discounts, verify approval status is clear.

**Acceptance Scenarios**:
1. **Given** discount is pending approval, **When** manager reviews it, **THEN** status is pending
2. **Given** manager approves discount, **WHEN** applied, **THEN** it's active

### User Story 9 - Monitor Inventory (Priority: P2)

Manager views inventory levels and receives low-stock alerts.

**Why this priority**: Prevents stockouts and enables proactive ordering.

**Independent Test**: View inventory, verify low-stock items are flagged.

**Acceptance Scenarios**:
1. **Given** inventory is low, **When** manager views inventory, **THEN** items are flagged as low stock
2. **Given** item is restocked, **When** viewed, **THEN** inventory level updates

### User Story 10 - Review Daily Sales (Priority: P1)

Manager views daily sales reports and performance metrics.

**Why this priority**: Provides business intelligence for decision making.

**Independent Test**: View daily sales, verify totals are accurate.

**Acceptance Scenarios**:
1. **Given** day's sales are complete, **When** manager views report, **THEN** total sales match actual transactions
2. **Given** sales data exists, **When** viewed, **THEN** metrics are calculated correctly

## Requirements

### Functional Requirements

- **FR-001**: System MUST display active orders with real-time status updates
- **FR-002**: System MUST show table occupancy status in real-time
- **FR-003**: System MUST display waiter activity and performance metrics
- **FR-004**: System MUST show kitchen performance and timing metrics
- **FR-005**: System MUST allow menu availability management
- **FR-006**: System MUST support reservation management
- **FR-007**: System MUST support staff shift scheduling
- **FR-008**: System MUST allow discount review and approval
- **FR-009**: System MUST display inventory levels with low-stock alerts
- **FR-010**: System MUST generate daily sales reports
- **FR-011**: System MUST support historical sales data access
- **FR-012**: System MUST provide exportable reports

### Key Entities

- **ManagerDashboard**: Active orders, table occupancy, staff activity, kitchen metrics
- **SalesReport**: Date range, total sales, order count, average order value, payment breakdown
- **InventoryAlert**: Item ID, current stock, threshold, alert status
- **Reservation**: Reservation ID, table ID, customer info, datetime, party size, status
- **ShiftSchedule**: Schedule ID, staff ID, date, start time, end time, status

## Success Criteria

### Measurable Outcomes

- **SC-001**: Dashboard loads within 3 seconds
- **SC-002**: Real-time updates propagate within 500ms
- **SC-003**: Sales reports are accurate to within 0.1%
- **SC-004**: Manager can perform all required tasks without system errors

## Unresolved Business Decisions

1. **Report Granularity**: Should reports be hourly, daily, weekly, or monthly?
2. **Alert Thresholds**: What inventory levels should trigger low-stock alerts?
3. **Performance Metrics**: Which specific metrics should be tracked for waiters and kitchen?
4. **Report Export**: Should reports be exportable to CSV, PDF, or other formats?
5. **Historical Data**: How far back should sales and performance data be retained?