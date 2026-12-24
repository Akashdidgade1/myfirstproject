# Feature Specification: Cashier and Billing

**Feature Branch**: `###-cashier-billing`

**Created**: 2026-12-24

**Status**: Draft

## User Scenarios & Testing

### User Story 1 - View Active Dining Sessions (Priority: P1)

Cashier views all active dining sessions requiring attention.

**Why this priority**: First step in billing process - cashier needs to know what needs billing.

**Independent Test**: View active sessions, verify all sessions requiring billing are visible.

**Acceptance Scenarios**:
1. **Given** sessions are in BillingRequested or PaymentPending status, **When** cashier views dashboard, **Then** all sessions are listed with key details
2. **Given** session is closed, **When** cashier views dashboard, **THEN** it does not appear in active list

### User Story 2 - Retrieve Orders for Billing (Priority: P1)

Cashier retrieves all orders associated with a dining session for billing.

**Why this priority**: Core billing function - cashier needs complete order history.

**Independent Test**: Retrieve session orders, verify all items are included.

**Acceptance Scenarios**:
1. **Given** session has multiple orders, **When** cashier retrieves orders, **Then** all orders and items are included
2. **Given** order has been modified, **When** retrieved, **THEN** latest version is shown

### User Story 3 - Generate Invoices (Priority: P1)

Cashier generates invoices with itemized costs, taxes, and totals.

**Why this priority**: Primary billing deliverable - customers need accurate invoices.

**Independent Test**: Generate invoice, verify all costs are calculated correctly.

**Acceptance Scenarios**:
1. **Given** session has orders, **When** invoice is generated, **Then** all items are listed with prices and quantities
2. **Given** taxes apply, **When** invoice is generated, **THEN** tax calculations are correct
3. **Given** discounts apply, **When** invoice is generated, **THEN** discounts are reflected in total

### User Story 4 - Apply Authorized Discounts (Priority: P2)

Cashier applies authorized discounts to invoices.

**Why this priority**: Supports promotional and loyalty programs.

**Independent Test**: Apply discount, verify it's authorized and reflected in invoice.

**Acceptance Scenarios**:
1. **Given** discount is authorized, **When** cashier applies it, **THEN** discount appears on invoice
2. **Given** discount exceeds authorization, **When** cashier attempts to apply, **THEN** system rejects with error

### User Story 5 - Calculate Applicable Taxes (Priority: P1)

System calculates applicable taxes based on item type, location, and regulations.

**Why this priority**: Legal requirement - taxes must be calculated correctly.

**Independent Test**: Generate invoice, verify tax calculations match regulations.

**Acceptance Scenarios**:
1. **Given** items have different tax rates, **When** invoice is generated, **THEN** each item has correct tax applied
2. **Given** location has specific tax rules, **When** invoice is generated, **THEN** taxes match local regulations

### User Story 6 - Accept Cash Payments (Priority: P1)

Cashier accepts cash payments and records transactions.

**Why this priority**: Primary payment method - must be fully supported.

**Independent Test**: Record cash payment, verify transaction is logged.

**Acceptance Scenarios**:
1. **Given** customer pays in cash, **When** cashier records payment, **THEN** transaction is logged with amount and timestamp
2. **Given** payment amount matches total, **When** recorded, **THEN** session status updates to Paid

### User Story 7 - Record UPI Payments (Priority: P1)

Cashier records UPI (Unified Payments Interface) payments.

**Why this priority**: Popular digital payment method in India.

**Independent Test**: Record UPI payment, verify transaction is logged.

**Acceptance Scenarios**:
1. **Given** customer pays via UPI, **When** cashier records payment, **THEN** transaction is logged with UPI reference
2. **Given** UPI payment is verified, **When** recorded, **THEN** session status updates to Paid

### User Story 8 - Record Card Payments (Priority: P1)

Cashier records card payments (credit/debit).

**Why this priority**: Common payment method for customers.

**Independent Test**: Record card payment, verify transaction is logged.

**Acceptance Scenarios**:
1. **Given** customer pays by card, **When** cashier records payment, **THEN** transaction is logged with card type and last 4 digits
2. **Given** card payment is verified, **When** recorded, **THEN** session status updates to Paid

### User Story 9 - Support Split Payments (Priority: P2)

Cashier supports multiple payment methods for single bill.

**Why this priority**: Common customer need - may pay part cash, part card.

**Independent Test**: Process split payment, verify all parts are recorded.

**Acceptance Scenarios**:
1. **Given** bill total is $100, **When** customer pays $60 cash and $40 card, **THEN** both payments are recorded and total matches
2. **Given** split payment is processed, **When** session is closed, **THEN** all payment methods are accounted for

### User Story 10 - Record Refunds with Authorization (Priority: P2)

Cashier records refunds with proper authorization.

**Why this priority**: Legal and financial requirement - refunds must be tracked.

**Independent Test**: Process refund, verify it's authorized and logged.

**Acceptance Scenarios**:
1. **Given** refund is authorized, **When** cashier processes it, **THEN** refund is logged with reason and authorization
2. **Given** refund exceeds authorization, **When** cashier attempts, **THEN** system rejects with error

### User Story 11 - Close Completed Bills (Priority: P1)

Cashier closes completed bills after all payments are processed.

**Why this priority**: Finalizes transaction and makes table available.

**Independent Test**: Close bill, verify session is finalized and table is available.

**Acceptance Scenarios**:
1. **Given** all payments are complete, **When** cashier closes bill, **THEN** session status changes to Closed
2. **Given** session is closed, **When** table is viewed, **THEN** status is Available

## Requirements

### Functional Requirements

- **FR-001**: System MUST display active dining sessions requiring billing
- **FR-002**: System MUST retrieve all orders for a session
- **FR-003**: System MUST generate itemized invoices with costs, taxes, and totals
- **FR-004**: System MUST calculate applicable taxes based on regulations
- **FR-005**: System MUST apply authorized discounts to invoices
- **FR-006**: System MUST accept cash payments with transaction recording
- **FR-007**: System MUST record UPI payments with verification
- **FR-008**: System MUST record card payments with verification
- **FR-009**: System MUST support split payments across multiple methods
- **FR-010**: System MUST record refunds with authorization
- **FR-011**: System MUST close completed bills and update table status
- **FR-012**: System MUST never mark payment successful without verified result
- **FR-013**: System MUST prevent duplicate payment records
- **FR-014**: System MUST protect completed invoices from unauthorized changes

### Key Entities

- **Invoice**: Invoice ID, session ID, items, subtotal, taxes, discounts, total, status
- **Payment**: Payment ID, invoice ID, method (Cash, UPI, Card), amount, status, timestamp
- **Refund**: Refund ID, payment ID, amount, reason, authorized_by, timestamp
- **TaxRate**: Rate ID, item type, rate, jurisdiction, effective_from, effective_to
- **Discount**: Discount ID, code, amount, type (percentage/fixed), authorized_by, expires_at

## Success Criteria

### Measurable Outcomes

- **SC-001**: Invoice generation completes within 2 seconds
- **SC-002**: Payment processing success rate > 99.9%
- **SC-003**: Tax calculations are 100% accurate
- **SC-004**: Refunds are processed with proper authorization 100% of the time

## Unresolved Business Decisions

1. **Payment Verification**: How should UPI and card payments be verified (gateway callback, manual entry, etc.)?
2. **Refund Authorization**: Who can authorize refunds and what is the approval process?
3. **Tax Configuration**: How are tax rates configured per item type and location?
4. **Discount Types**: Should discounts be percentage-based or fixed-amount?
5. **Receipt Generation**: Should digital receipts be emailed or printed?