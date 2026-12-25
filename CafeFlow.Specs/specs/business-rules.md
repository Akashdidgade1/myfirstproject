# Feature Specification: Business Rules

**Feature Branch**: `###-business-rules`

**Created**: 2026-12-24

**Status**: Draft

## Overview

This specification defines the business rules and constraints that govern the CafeFlow restaurant management system.

## Order Business Rules

### OR-001: Order Uniqueness
**Rule**: Every order MUST have a unique identifier.
**Implementation**: System generates GUID for internal ID and sequential number for display.
**Validation**: Database unique constraint on order_number per restaurant.
**Error**: CONFLICT_001 if duplicate order number is attempted.

### OR-002: Restaurant Context
**Rule**: Every order MUST be associated with exactly one restaurant context.
**Implementation**: Order entity includes restaurant_id foreign key.
**Validation**: Restaurant ID derived from session/table assignment.
**Error**: VALIDATION_001 if restaurant context is missing.

### OR-003: Dining Session Association
**Rule**: Dine-in orders MUST be associated with a dining session.
**Implementation**: Order entity includes session_id foreign key (nullable for non-dine-in).
**Validation**: Session must be in Occupied or Active state.
**Error**: BUSINESS_001 if session is invalid.

### OR-004: Additional Orders Support
**Rule**: Additional orders MUST be supported within an active dining session.
**Implementation**: Multiple orders can reference same session_id.
**Validation**: Session must be in Occupied state.
**Error**: BUSINESS_001 if session is closed.

### OR-005: Order History Preservation
**Rule**: All orders MUST be preserved for audit and reporting.
**Implementation**: Orders are soft-deleted (status = Cancelled) rather than physically deleted.
**Validation**: DELETE operations are blocked; only status updates allowed.
**Error**: BUSINESS_002 if delete attempted.

### OR-006: Modification Tracking
**Rule**: System MUST track who created and modified orders.
**Implementation**: created_by, updated_by fields with foreign keys to User table.
**Validation**: User ID required for all modifications.
**Error**: VALIDATION_001 if user ID missing.

### OR-007: Order Cancellation
**Rule**: Orders can be cancelled with proper audit trail.
**Implementation**: Status changes to Cancelled with cancellation_reason and cancelled_by.
**Validation**: Only orders in Draft, Submitted, or Accepted status can be cancelled.
**Error**: BUSINESS_003 if order cannot be cancelled in current state.

## Order Item Business Rules

### OI-001: Quantity Validation
**Rule**: Order item quantity MUST be >= 1.
**Implementation**: Database constraint and application validation.
**Validation**: Integer >= 1.
**Error**: VALIDATION_001 if quantity < 1.

### OI-002: Price Calculation
**Rule**: Order item total_price MUST equal quantity × unit_price.
**Implementation**: Calculated at order creation and stored.
**Validation**: Unit price captured at time of order.
**Error**: BUSINESS_004 if calculation mismatch.

### OI-003: Item Status Lifecycle
**Rule**: Order item status MUST follow defined lifecycle.
**Implementation**: State machine validation.
**Valid Transitions**: Draft -> Submitted -> Accepted -> Preparing -> Ready -> Served -> Completed
**Error**: BUSINESS_005 if invalid transition attempted.

## Dining Session Business Rules

### DS-001: Table Session Uniqueness
**Rule**: A table CANNOT have multiple active sessions.
**Implementation**: Database unique constraint on (table_id, status) where status IN (Reserved, Occupied, BillingRequested, PaymentPending).
**Validation**: Check before creating new session.
**Error**: CONFLICT_001 if duplicate active session attempted.

### DS-002: Session Status Lifecycle
**Rule**: Session status MUST follow defined lifecycle.
**Implementation**: State machine validation.
**Valid Transitions**: Available -> Reserved -> Occupied -> BillingRequested -> PaymentPending -> Closed -> Available
**Error**: BUSINESS_006 if invalid transition attempted.

### DS-003: Session Closure
**Rule**: Session can only be closed after payment is complete.
**Implementation**: Payment verification required before status change.
**Validation**: All payments must be Completed status.
**Error**: BUSINESS_007 if payment incomplete.

## Payment Business Rules

### PAY-001: Payment Amount Limit
**Rule**: Payment amount MUST NOT exceed invoice total.
**Implementation**: Application validation before recording payment.
**Validation**: Payment amount <= Invoice total.
**Error**: BUSINESS_008 if payment exceeds total.

### PAY-002: Duplicate Payment Prevention
**Rule**: A payment CANNOT be recorded twice for the same invoice.
**Implementation**: Unique constraint on (invoice_id, reference_number) or application-level check.
**Validation**: Check for existing payment with same reference.
**Error**: CONFLICT_001 if duplicate payment attempted.

### PAY-003: Partial Payment Support
**Rule**: System MUST support partial payments.
**Implementation**: Payment status = PaymentPending until full amount is paid.
**Validation**: Sum of payments must equal invoice total.
**Error**: BUSINESS_009 if payment verification fails.

### PAY-004: Payment Verification
**Rule**: Payment MUST be verified before marking as successful.
**Implementation**: Payment status remains Pending until verification.
**Validation**: External payment gateway confirmation required.
**Error**: BUSINESS_010 if verification fails.

### PAY-005: Refund Amount Limit
**Rule**: Refund amount MUST NOT exceed original payment amount.
**Implementation**: Application validation before processing refund.
**Validation**: Refund amount <= Payment amount.
**Error**: BUSINESS_011 if refund exceeds payment.

## Invoice Business Rules

### INV-001: Invoice Protection
**Rule**: Completed invoices MUST be protected from unauthorized changes.
**Implementation**: Status-based write protection.
**Validation**: Only Invoices with status = Generated can be modified.
**Error**: BUSINESS_012 if modification attempted on closed invoice.

### INV-002: Invoice Generation
**Rule**: Invoice MUST be generated from session orders.
**Implementation**: All orders in session are included in invoice.
**Validation**: Session must have at least one order.
**Error**: BUSINESS_013 if no orders exist.

## Kitchen Business Rules

### KIT-001: Station Routing
**Rule**: Order items MUST be routed to correct kitchen station.
**Implementation**: MenuItem.station_id determines routing.
**Validation**: Station must be active for restaurant.
**Error**: BUSINESS_014 if station is inactive.

### KIT-002: Order Preparation Status
**Rule**: Order status MUST update when all items are prepared.
**Implementation**: System monitors item statuses.
**Validation**: All items must be Ready before order can be Served.
**Error**: BUSINESS_015 if incomplete order served.

## Table Business Rules

### T-001: Table Status Management
**Rule**: Table status MUST be updated based on session state.
**Implementation**: Automatic status updates via triggers.
**Validation**: Table status derived from active sessions.
**Error**: BUSINESS_016 if status mismatch.

### T-002: QR Code Validation
**Rule**: QR session token MUST be valid before allowing ordering.
**Implementation**: A random, table-scoped token is stored as a hash and expires two hours after issuance.
**Validation**: Token must be active, unexpired, associated with the same restaurant/table, and backed by an open dining session. Reissuing a token or closing the session revokes it.
**Error**: AUTH_002 if token expired, AUTH_003 if invalid.

## Discount Business Rules

### DISC-001: Discount Authorization
**Rule**: Discounts MUST be authorized before application.
**Implementation**: Discount code validation against authorized list.
**Validation**: Discount must be active and within validity period.
**Error**: BUSINESS_017 if discount not authorized.

### DISC-002: Discount Application
**Rule**: Discount total MUST be subtracted from subtotal before tax calculation.
**Implementation**: Invoice calculation: (subtotal - discount) * (1 + tax_rate).
**Validation**: Discount cannot exceed 100% of subtotal.
**Error**: BUSINESS_018 if discount exceeds limit.

## Tax Business Rules

### TAX-001: Tax Calculation
**Rule**: Tax MUST be calculated on (subtotal - discount).
**Implementation**: Tax = (subtotal - discount) * tax_rate.
**Validation**: Tax rate must be valid for restaurant location.
**Error**: BUSINESS_019 if invalid tax rate.

### TAX-002: Tax Rate Application
**Rule**: Different items MAY have different tax rates based on type.
**Implementation**: MenuItem.tax_rate_id determines applicable rate.
**Validation**: Tax rate must exist and be active.
**Error**: BUSINESS_020 if tax rate invalid.

## Waiter Business Rules

### W-001: Table Assignment
**Rule**: Waiter CANNOT be assigned to tables outside their section.
**Implementation**: Waiter.section field with table.section matching.
**Validation**: Section must match or waiter must be manager.
**Error**: BUSINESS_021 if section mismatch.

### W-002: Order Creation
**Rule**: Waiter CAN only create orders for assigned tables.
**Implementation**: Session table_id must match waiter's assigned tables.
**Validation**: Waiter must have access to table.
**Error**: BUSINESS_022 if unauthorized.

## Manager Business Rules

### M-001: Menu Availability
**Rule**: Menu items can be marked unavailable by manager.
**Implementation**: MenuItem.is_available field update.
**Validation**: Only managers can update availability.
**Error**: AUTH_003 if unauthorized.

### M-002: Order Cancellation
**Rule**: Manager CAN cancel orders with proper authorization.
**Implementation**: Cancellation requires manager role.
**Validation**: Manager role required.
**Error**: AUTH_003 if unauthorized.

## Owner Business Rules

### OWN-001: Financial Data Integrity
**Rule**: Financial metrics MUST NOT be fabricated.
**Implementation**: All metrics derived from actual transaction data.
**Validation**: No synthetic data generation.
**Error**: N/A - system design prevents fabrication.

### OWN-002: Branch Access
**Rule**: Owner CAN view all branches data.
**Implementation**: Owner role has cross-branch access.
**Validation**: Owner role required.
**Error**: AUTH_003 if unauthorized.

## Audit Trail Requirements

### AUDIT-001: Modification Logging
**Rule**: All modifications MUST be logged with user ID and timestamp.
**Implementation**: updated_at and updated_by fields on all entities.
**Validation**: User ID required for all updates.
**Error**: VALIDATION_001 if user ID missing.

### AUDIT-002: Cancellation Refund Audit
**Rule**: All cancellations and refunds MUST be audited.
**Implementation**: Cancellation_reason, cancelled_by, cancellation_time on Order; Refund entity for refunds.
**Validation**: Reason and authorization required.
**Error**: BUSINESS_023 if audit data missing.

## Unresolved Business Decisions

1. **Order Cancellation Window**: Should there be a time limit for cancelling orders?
2. **Table Release Policy**: Should waiters be able to release tables without closing sessions?
3. **Multi-Session Tables**: Should large tables support multiple simultaneous sessions?
4. **Refund Approval Workflow**: Should refunds require multi-level approval?
5. **Discount Stacking**: Can multiple discounts be applied to same order?
6. **Tax Exemption**: Should certain items be tax-exempt? How is this configured?