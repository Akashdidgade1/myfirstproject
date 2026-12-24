# Feature Specification: Test Scenarios

**Feature Branch**: `###-test-scenarios`

**Created**: 2026-12-24

**Status**: Draft

## Overview

This specification defines test scenarios for the CafeFlow restaurant management system, organized by module and user story.

## Customer Ordering Test Scenarios

### Test Scenario: CS-001 - Menu Display via QR Code
**User Story**: Browse Menu via QR Code
**Priority**: P1

**Preconditions:**
- Restaurant is configured with menu items
- Table has valid QR code with active session

**Test Steps:**
1. Scan QR code with mobile device
2. Wait for menu to load
3. Verify menu categories are displayed
4. Select a category
5. Verify items in category are displayed
6. Select an item
7. Verify item details (name, description, price, image) are shown

**Expected Results:**
- Menu loads within 2 seconds
- All categories are visible
- Item details are accurate
- Images load correctly

**Pass Criteria:** All verification steps pass

### Test Scenario: CS-002 - Add Item to Cart
**User Story**: Select Items and Customize Order
**Priority**: P1

**Preconditions:**
- Menu is displayed
- User is viewing an item detail page

**Test Steps:**
1. Select quantity (e.g., 2)
2. Select add-ons (if any)
3. Add special instructions (e.g., "No onions")
4. Add item to cart
5. View cart
6. Verify item is in cart with correct details

**Expected Results:**
- Item added to cart successfully
- Quantity is correct
- Add-ons are included
- Special instructions are saved

**Pass Criteria:** Cart shows correct item details

### Test Scenario: CS-003 - Place Order via QR
**User Story**: Place Order via QR
**Priority**: P1

**Preconditions:**
- Cart has items
- QR session is valid

**Test Steps:**
1. View cart
2. Submit order
3. Wait for confirmation
4. View order status

**Expected Results:**
- Order is created with unique identifier
- Order status is Draft initially
- Order appears in kitchen system
- Customer sees order confirmation

**Pass Criteria:** Order created and visible to kitchen

### Test Scenario: CS-004 - Order Status Tracking
**User Story**: Track Order Status
**Priority**: P2

**Preconditions:**
- Order is submitted
- Customer is viewing order status

**Test Steps:**
1. View initial order status
2. Wait for status change (simulated)
3. Refresh order status
4. Verify new status is displayed

**Expected Results:**
- Status updates within 1 second
- All status changes are reflected
- Customer receives notification

**Pass Criteria:** Real-time status updates work correctly

### Test Scenario: CS-005 - Request Waiter Assistance
**User Story**: Request Waiter Assistance
**Priority**: P2

**Preconditions:**
- Customer is at table with active session

**Test Steps:**
1. Tap "Request Waiter" button
2. Wait for confirmation
3. Verify request is sent

**Expected Results:**
- Request is sent to waiter interface
- Waiter receives notification
- Customer sees confirmation

**Pass Criteria:** Waiter receives request notification

### Test Scenario: CS-006 - Request Bill and View Invoice
**User Story**: Request Bill and View Invoice
**Priority**: P2

**Preconditions:**
- All items are served
- Dining session is active

**Test Steps:**
1. Request bill
2. Wait for invoice to generate
3. View invoice
4. Verify all items are listed
5. Verify calculations are correct

**Expected Results:**
- Bill request is sent to cashier
- Invoice is generated with correct totals
- All items are itemized
- Taxes and discounts are calculated correctly

**Pass Criteria:** Invoice is accurate and complete

## Waiter Operations Test Scenarios

### Test Scenario: WS-001 - Waiter Login
**User Story**: Login and Access Waiter Dashboard
**Priority**: P1

**Preconditions:**
- Waiter has valid credentials

**Test Steps:**
1. Enter email and password
2. Submit login form
3. Wait for authentication
4. Verify dashboard loads

**Expected Results:**
- Authentication succeeds
- Dashboard loads with assigned tables
- User profile is displayed

**Pass Criteria:** Waiter can access dashboard

### Test Scenario: WS-002 - View Floor Plan
**User Story**: View Restaurant Floor Plan and Tables
**Priority**: P1

**Preconditions:**
- Waiter is logged in
- Restaurant has tables configured

**Test Steps:**
1. Navigate to floor plan view
2. View all tables
3. Check table status indicators
4. Filter by status (if available)

**Expected Results:**
- All tables are displayed
- Status indicators are accurate
- Table numbers are visible
- Capacity is shown

**Pass Criteria:** Floor plan displays correctly

### Test Scenario: WS-003 - Assign Customer to Table
**User Story**: Assign Customer to Table
**Priority**: P1

**Preconditions:**
- Table is Available
- Waiter is on floor plan view

**Test Steps:**
1. Select an Available table
2. Enter customer details (optional)
3. Assign customer to table
4. Verify session is created

**Expected Results:**
- Table status changes to Occupied
- Dining session is created
- Manager is notified of table status change

**Pass Criteria:** Session created and table status updated

### Test Scenario: WS-004 - Create Order
**User Story**: Create Customer Order
**Priority**: P1

**Preconditions:**
- Dining session is Occupied
- Waiter is on order creation screen

**Test Steps:**
1. Select session
2. Add menu items
3. Specify quantities
4. Add special instructions
5. Submit order

**Expected Results:**
- Order is created with correct items
- Order is sent to kitchen
- Order status is Submitted
- Kitchen receives notification

**Pass Criteria:** Order created and kitchen notified

### Test Scenario: WS-005 - Add Items to Existing Order
**User Story**: Add Items to Existing Order
**Priority**: P2

**Preconditions:**
- Order is in Active state (Submitted, Accepted, or Preparing)
- Waiter is viewing order details

**Test Steps:**
1. Open existing order
2. Add new item
3. Specify quantity and instructions
4. Submit addition

**Expected Results:**
- New item is added to order
- Order total is updated
- Kitchen receives updated order

**Pass Criteria:** Additional items added successfully

### Test Scenario: WS-006 - Receive Kitchen-Ready Notification
**User Story**: Receive Kitchen-Ready Notifications
**Priority:** P1

**Preconditions:**
- Order is in Preparing status
- Waiter is on order tracking screen

**Test Steps:**
1. Wait for kitchen notification
2. Receive notification
3. Acknowledge notification
4. Update order status

**Expected Results:**
- Waiter receives notification within 1 second
- Notification includes order details
- Order status updates to Ready

**Pass Criteria:** Notification received and processed

### Test Scenario: WS-007 - Mark Items as Served
**User Story**: Mark Items as Served
**Priority:** P1

**Preconditions:**
- Order is in Ready status
- Waiter has items ready to serve

**Test Steps:**
1. Open order details
2. Select items to mark served
3. Mark items as served
4. Confirm service

**Expected Results:**
- Items are marked as served
- Order status updates to Served
- Customer is notified

**Pass Criteria:** Items marked served correctly

### Test Scenario: WS-008 - Request Billing
**User Story**: Request Billing
**Priority:** P1

**Preconditions:**
- All items are served
- Dining session is complete

**Test Steps:**
1. Open session details
2. Request bill
3. Confirm billing request

**Expected Results:**
- Session status changes to BillingRequested
- Cashier receives billing request
- Invoice is generated

**Pass Criteria:** Billing request processed

## Kitchen Display Test Scenarios

### Test Scenario: KDS-001 - Receive New Order
**User Story**: Receive Incoming Orders in Real Time
**Priority:** P1

**Preconditions:**
- Order is submitted
- Kitchen display is open

**Test Steps:**
1. Submit order
2. Wait for kitchen notification
3. Verify order appears in display
4. Check order details

**Expected Results:**
- Order appears within 2 seconds
- All items are visible
- Table number is displayed
- Order number is displayed

**Pass Criteria:** Order received and displayed correctly

### Test Scenario: KDS-002 - Station Routing
**User Story**: Support Multiple Kitchen Stations
**Priority:** P1

**Preconditions:**
- Order contains items from multiple stations
- Kitchen display is open

**Test Steps:**
1. Submit order with hot, cold, and beverage items
2. Verify items appear in correct stations
3. Check Hot Kitchen station
4. Check Cold Kitchen station
5. Check Beverage Station

**Expected Results:**
- Items are routed to correct stations
- Each station shows only its items
- Order is grouped correctly

**Pass Criteria:** Items routed to correct stations

### Test Scenario: KDS-003 - Mark Items Ready
**User Story**: Mark Individual Items as Ready
**Priority:** P1

**Preconditions:**
- Order is in Preparing status
- Kitchen staff is viewing ticket

**Test Steps:**
1. Open order ticket
2. Select item to mark ready
3. Mark item as ready
4. Verify status update

**Expected Results:**
- Item status changes to Ready
- Waiter receives notification
- Order progress is updated

**Pass Criteria:** Item marked ready and notified

### Test Scenario: KDS-004 - Mark Complete Ticket Ready
**User Story**: Mark Complete Tickets as Ready
**Priority:** P1

**Preconditions:**
- All items in order are prepared
- Kitchen staff is viewing ticket

**Test Steps:**
1. Open order ticket
2. Mark all items as ready
3. Mark order as complete
4. Verify notification sent

**Expected Results:**
- Order status changes to Ready
- Waiter receives notification
- Customer is notified

**Pass Criteria:** Order marked ready and notified

## Cashier and Billing Test Scenarios

### Test Scenario: CB-001 - View Active Sessions
**User Story**: View Active Dining Sessions
**Priority:** P1

**Preconditions:**
- Sessions are in BillingRequested status
- Cashier is logged in

**Test Steps:**
1. Navigate to billing dashboard
2. View list of sessions
3. Check session details
4. Verify all sessions are listed

**Expected Results:**
- All sessions requiring billing are listed
- Session details are accurate
- Table numbers are visible
- Order totals are shown

**Pass Criteria:** All sessions visible with correct details

### Test Scenario: CB-002 - Generate Invoice
**User Story**: Generate Invoices
**Priority:** P1

**Preconditions:**
- Session has orders
- Cashier is on invoice screen

**Test Steps:**
1. Select session
2. Generate invoice
3. Review invoice details
4. Verify calculations

**Expected Results:**
- Invoice is generated
- All items are listed
- Subtotal is correct
- Taxes are calculated
- Total is accurate

**Pass Criteria:** Invoice generated correctly

### Test Scenario: CB-003 - Apply Discount
**User Story**: Apply Authorized Discounts
**Priority:** P2

**Preconditions:**
- Valid discount code exists
- Invoice is generated

**Test Steps:**
1. Enter discount code
2. Apply discount
3. Verify discount is applied
4. Check updated total

**Expected Results:**
- Discount is applied correctly
- Total is reduced by discount amount
- Discount is logged

**Pass Criteria:** Discount applied and reflected in total

### Test Scenario: CB-004 - Accept Cash Payment
**User Story**: Accept Cash Payments
**Priority:** P1

**Preconditions:**
- Invoice is generated
- Customer is ready to pay

**Test Steps:**
1. Select payment method: Cash
2. Enter amount received
3. Process payment
4. Print/receipt generation

**Expected Results:**
- Payment is recorded
- Change is calculated (if applicable)
- Session status updates
- Table becomes Available

**Pass Criteria:** Payment processed and session closed

### Test Scenario: CB-005 - Record UPI Payment
**User Story**: Record UPI Payments
**Priority:** P1

**Preconditions:**
- Invoice is generated
- Customer has UPI app ready

**Test Steps:**
1. Select payment method: UPI
2. Enter UPI transaction ID
3. Verify payment
4. Process payment

**Expected Results:**
- Payment is recorded
- Transaction ID is saved
- Session status updates
- Customer is notified

**Pass Criteria:** UPI payment recorded and verified

### Test Scenario: CB-006 - Record Card Payment
**User Story**: Record Card Payments
**Priority:** P1

**Preconditions:**
- Invoice is generated
- Customer has card ready

**Test Steps:**
1. Select payment method: Card
2. Enter card details (last 4 digits)
3. Process payment
4. Verify transaction

**Expected Results:**
- Payment is recorded
- Card details are saved
- Session status updates
- Customer is notified

**Pass Criteria:** Card payment recorded and verified

### Test Scenario: CB-007 - Split Payment
**User Story**: Support Split Payments
**Priority:** P2

**Preconditions:**
- Invoice is generated
- Customer wants to pay with multiple methods

**Test Steps:**
1. Enter first payment amount (Cash)
2. Process first payment
3. Enter second payment amount (Card)
4. Process second payment
5. Verify total matches invoice

**Expected Results:**
- Both payments are recorded
- Total matches invoice
- Session status updates to Closed

**Pass Criteria:** Split payment processed correctly

### Test Scenario: CB-008 - Process Refund
**User Story**: Record Refunds with Authorization
**Priority:** P2

**Preconditions:**
- Payment has been made
- Refund is authorized

**Test Steps:**
1. Select payment to refund
2. Enter refund amount
3. Enter reason
4. Process refund
5. Verify refund is recorded

**Expected Results:**
- Refund is recorded
- Reason is logged
- Authorization is recorded
- Payment status updates

**Pass Criteria:** Refund processed with proper audit trail

## Manager Dashboard Test Scenarios

### Test Scenario: MD-001 - Monitor Active Orders
**User Story**: Monitor Active Orders
**Priority:** P1

**Preconditions:**
- Orders are in various active states
- Manager is logged in

**Test Steps:**
1. Navigate to manager dashboard
2. View active orders
3. Check order statuses
4. Filter by status (if available)

**Expected Results:**
- All active orders are listed
- Statuses are current
- Order details are visible
- Real-time updates work

**Pass Criteria:** Dashboard shows accurate order status

### Test Scenario: MD-002 - Monitor Table Occupancy
**User Story**: Monitor Table Occupancy
**Priority:** P1

**Preconditions:**
- Tables are in various states
- Manager is logged in

**Test Steps:**
1. Navigate to table occupancy view
2. View all tables
3. Check status indicators
4. Verify counts

**Expected Results:**
- All tables are displayed
- Status indicators are accurate
- Occupancy count is correct
- Real-time updates work

**Pass Criteria:** Table occupancy accurately reflected

### Test Scenario: MD-003 - Manage Menu Availability
**User Story**: Manage Menu Availability
**Priority:** P1

**Preconditions:**
- Menu items exist
- Manager is logged in

**Test Steps:**
1. Navigate to menu management
2. Select item to update
3. Toggle availability
4. Save changes
5. Verify change reflected

**Expected Results:**
- Item availability is updated
- Change is saved
- Customer menu reflects change
- Waiter menu reflects change

**Pass Criteria:** Menu availability updated correctly

### Test Scenario: MD-004 - Review Daily Sales
**User Story**: Review Daily Sales
**Priority:** P1

**Preconditions:**
- Sales data exists
- Manager is logged in

**Test Steps:**
1. Navigate to sales report
2. Select date range
3. View sales summary
4. Check breakdown by payment method

**Expected Results:**
- Total sales are accurate
- Order count is correct
- Payment breakdown is accurate
- Data is exportable (if supported)

**Pass Criteria:** Sales report accurate and complete

## Owner Dashboard Test Scenarios

### Test Scenario: OD-001 - View Total Sales
**User Story**: View Total Sales
**Priority:** P1

**Preconditions:**
- Sales data exists
- Owner is logged in

**Test Steps:**
1. Navigate to owner dashboard
2. View total sales
3. Select time period
4. Verify sales amount

**Expected Results:**
- Total sales amount is displayed
- Amount matches transaction records
- Time period filtering works

**Pass Criteria:** Total sales accurate and filterable

### Test Scenario: OD-002 - View Revenue by Payment Method
**User Story**: View Revenue by Payment Method
**Priority:** P2

**Preconditions:**
- Multiple payment methods used
- Owner is logged in

**Test Steps:**
1. Navigate to payment breakdown
2. View revenue by method
3. Check percentages
4. Verify totals

**Expected Results:**
- Each payment method shows correct revenue
- Percentages are accurate
- Total matches overall sales

**Pass Criteria:** Payment breakdown accurate

### Test Scenario: OD-003 - View Best-Selling Items
**User Story**: View Best-Selling Food Items
**Priority:** P2

**Preconditions:**
- Sales data exists
- Owner is logged in

**Test Steps:**
1. Navigate to best sellers report
2. View item rankings
3. Check quantities sold
4. Verify sorting

**Expected Results:**
- Items are ranked by quantity sold
- Quantities are accurate
- Sorting is correct

**Pass Criteria:** Best sellers accurately ranked

### Test Scenario: OD-004 - View Gross Profit
**User Story**: View Estimated Gross Profit
**Priority:** P2

**Preconditions:**
- Cost data exists for menu items
- Owner is logged in

**Test Steps:**
1. Navigate to profit report
2. View gross profit
3. Check calculation
4. Verify against manual calculation

**Expected Results:**
- Gross profit is calculated correctly
- Formula: Revenue - COGS
- No fabricated data

**Pass Criteria:** Gross profit accurate and not fabricated

## Real-Time Notifications Test Scenarios

### Test Scenario: RTN-001 - New Kitchen Order Notification
**User Story**: New Kitchen Orders Notification
**Priority:** P1

**Preconditions:**
- Order is submitted
- Kitchen display is connected via SignalR

**Test Steps:**
1. Submit order
2. Wait for SignalR notification
3. Verify notification received
4. Check order details in notification

**Expected Results:**
- Notification received within 500ms
- Order details are correct
- No duplicate notifications

**Pass Criteria:** Real-time notification works correctly

### Test Scenario: RTN-002 - Order Status Change Notification
**User Story**: Order Status Changes Notification
**Priority:** P1

**Preconditions:**
- Order is in progress
- Customer/waiter is connected via SignalR

**Test Steps:**
1. Change order status
2. Wait for notification
3. Verify notification received
4. Check new status in notification

**Expected Results:**
- Notification received within 500ms
- New status is correct
- Customer sees updated status

**Pass Criteria:** Status change notification works

### Test Scenario: RTN-003 - SignalR Reconnection
**User Story**: SignalR Connection Management
**Priority:** P1

**Preconditions:**
- SignalR connection is established
- Connection is interrupted

**Test Steps:**
1. Interrupt SignalR connection
2. Wait for reconnection
3. Verify connection restored
4. Check for missed notifications

**Expected Results:**
- Connection reconnects automatically
- Missed notifications are received
- No duplicate notifications

**Pass Criteria:** Reconnection handles missed events

## Unresolved Test Scenarios

1. **Multi-Branch Testing**: Test scenarios for multi-branch operations
2. **Offline Mode Testing**: Test scenarios for offline QR ordering with sync
3. **Load Testing**: Performance test scenarios for high-volume periods
4. **Security Testing**: Penetration testing scenarios for payment processing
5. **Integration Testing**: End-to-end scenarios spanning all modules