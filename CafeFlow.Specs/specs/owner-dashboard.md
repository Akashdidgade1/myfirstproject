# Feature Specification: Owner Dashboard

**Feature Branch**: `###-owner-dashboard`

**Created**: 2026-12-24

**Status**: Draft

## User Scenarios & Testing

### User Story 1 - View Total Sales (Priority: P1)

Owner views total sales revenue for selected time period.

**Why this priority**: Primary business metric - owner needs to know revenue performance.

**Independent Test**: View total sales, verify it matches transaction records.

**Acceptance Scenarios**:
1. **Given** completed transactions exist, **When** owner views total sales, **THEN** amount matches sum of all completed payments
2. **Given** date range is selected, **When** viewed, **THEN** sales are filtered to that period

### User Story 2 - View Total Orders (Priority: P1)

Owner views total number of orders processed.

**Why this priority**: Key volume metric for business performance.

**Independent Test**: View order count, verify it matches completed orders.

**Acceptance Scenarios**:
1. **Given** orders are completed, **When** owner views count, **THEN** total matches number of closed sessions
2. **Given** time period is selected, **When** viewed, **THEN** count reflects orders in that period

### User Story 3 - View Revenue by Payment Method (Priority: P2)

Owner views revenue breakdown by payment method (Cash, UPI, Card).

**Why this priority**: Helps understand customer payment preferences and reconciliation needs.

**Independent Test**: View payment method breakdown, verify totals are accurate.

**Acceptance Scenarios**:
1. **Given** multiple payment methods are used, **When** owner views breakdown, **THEN** each method shows correct revenue
2. **Given** payment data exists, **When** viewed, **THEN** percentages are calculated correctly

### User Story 4 - View Active Dining Sessions (Priority: P1)

Owner views currently active dining sessions.

**Why this priority**: Real-time operational visibility.

**Independent Test**: View active sessions, verify they match system state.

**Acceptance Scenarios**:
1. **Given** sessions are active, **When** owner views dashboard, **THEN** all active sessions are listed
2. **Given** session closes, **When** owner views dashboard, **THEN** it disappears from active list

### User Story 5 - View Table Occupancy (Priority: P1)

Owner views current table occupancy status.

**Why this priority**: Capacity management and revenue optimization.

**Independent Test**: View table occupancy, verify status is accurate.

**Acceptance Scenarios**:
1. **Given** tables are in various states, **When** owner views occupancy, **THEN** all tables show correct status
2. **Given** occupancy changes, **When** viewed, **THEN** display updates in real-time

### User Story 6 - View Best-Selling Food Items (Priority: P2)

Owner views top-selling menu items.

**Why this priority**: Helps identify popular items for marketing and inventory decisions.

**Independent Test**: View best sellers, verify ranking is accurate.

**Acceptance Scenarios**:
1. **Given** sales data exists, **When** owner views best sellers, **THEN** items are ranked by quantity sold
2. **Given** time period is selected, **When** viewed, **THEN** ranking reflects that period

### User Story 7 - View Sales by Category (Priority: P2)

Owner views sales breakdown by menu category.

**Why this priority**: Helps understand menu performance and profitability.

**Independent Test**: View category sales, verify totals are accurate.

**Acceptance Scenarios**:
1. **Given** items belong to categories, **When** owner views sales by category, **THEN** each category shows correct total
2. **Given** category data exists, **When** viewed, **THEN** percentages are calculated correctly

### User Story 8 - View Daily and Monthly Revenue (Priority: P1)

Owner views revenue trends over daily and monthly periods.

**Why this priority**: Business performance tracking and forecasting.

**Independent Test**: View revenue trends, verify data is accurate.

**Acceptance Scenarios**:
1. **Given** historical data exists, **When** owner views daily revenue, **THEN** each day shows correct total
2. **Given** monthly view is selected, **WHEN** displayed, **THEN** monthly totals are accurate

### User Story 9 - View Estimated Gross Profit (Priority: P2)

Owner views estimated gross profit calculations.

**Why this priority**: Financial performance metric for business decisions.

**Independent Test**: View gross profit, verify calculation is correct.

**Acceptance Scenarios**:
1. **Given** cost data exists, **When** owner views gross profit, **THEN** calculation is COGS subtracted from revenue
2. **Given** profit margin is displayed, **WHEN** viewed, **THEN** percentage is calculated correctly

### User Story 10 - View Expenses (Priority: P2)

Owner views business expenses.

**Why this priority**: Complete financial picture for business management.

**Independent Test**: View expenses, verify they are recorded correctly.

**Acceptance Scenarios**:
1. **Given** expenses are recorded, **When** owner views expense report, **THEN** all expenses are listed
2. **Given** expense category is selected, **When** viewed, **THEN** only that category is shown

### User Story 11 - View Inventory Value (Priority: P2)

Owner views current inventory value.

**Why this priority**: Asset valuation and ordering decisions.

**Independent Test**: View inventory value, verify calculation is correct.

**Acceptance Scenarios**:
1. **Given** inventory has cost data, **When** owner views value, **THEN** total equals sum of (quantity × cost)
2. **Given** inventory changes, **When** viewed, **THEN** value updates accordingly

### User Story 12 - View Staff Performance (Priority: P2)

Owner views staff performance metrics.

**Why this priority**: HR and performance management.

**Independent Test**: View staff metrics, verify data is accurate.

**Acceptance Scenarios**:
1. **Given** staff activity exists, **When** owner views performance, **THEN** metrics are displayed
2. **Given** performance data is available, **When** viewed, **THEN** rankings are accurate

### User Story 13 - View Branch Comparisons (Priority: P3)

Owner compares performance across multiple branches.

**Why this priority**: Multi-branch management and optimization.

**Independent Test**: View branch comparison, verify data is accurate.

**Acceptance Scenarios**:
1. **Given** multiple branches exist, **When** owner views comparison, **THEN** each branch shows metrics
2. **Given** branch data exists, **When** compared, **THEN** rankings and differences are accurate

## Requirements

### Functional Requirements

- **FR-001**: System MUST display total sales revenue
- **FR-002**: System MUST display total order count
- **FR-003**: System MUST show revenue breakdown by payment method
- **FR-004**: System MUST display active dining sessions
- **FR-005**: System MUST show table occupancy status
- **FR-006**: System MUST display best-selling food items
- **FR-007**: System MUST show sales by category
- **FR-008**: System MUST display daily and monthly revenue
- **FR-009**: System MUST calculate and display estimated gross profit
- **FR-010**: System MUST display business expenses
- **FR-011**: System MUST show inventory value
- **FR-012**: System MUST display staff performance metrics
- **FR-013**: System MUST support branch comparisons (multi-branch)
- **FR-014**: System MUST NOT fabricate financial metrics

### Key Entities

- **SalesSummary**: Period, total_sales, order_count, average_order_value
- **PaymentBreakdown**: Payment method, amount, percentage
- **BranchPerformance**: Branch ID, sales, orders, profit, ranking
- **StaffPerformance**: Staff ID, metrics (orders handled, speed, customer ratings)
- **Expense**: Expense ID, category, amount, date, description

## Success Criteria

### Measurable Outcomes

- **SC-001**: Dashboard loads within 5 seconds
- **SC-002**: All financial metrics are accurate to within 0.01%
- **SC-003**: Data refreshes at least every 60 seconds
- **SC-004**: Owner can access all required metrics without navigation issues

## Unresolved Business Decisions

1. **Data Granularity**: Should financial metrics be broken down by hour, day, week, or month?
2. **Profit Calculation**: What costs should be included in gross profit calculation?
3. **Expense Categories**: How should expenses be categorized and tracked?
4. **Performance Metrics**: Which specific metrics should be tracked for staff performance?
5. **Branch Access**: Should all owners see all branches, or should access be restricted?