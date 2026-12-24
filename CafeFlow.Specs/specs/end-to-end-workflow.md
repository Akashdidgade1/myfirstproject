# Feature Specification: End-to-End Restaurant Workflow

**Feature Branch**: `###-end-to-end-workflow`

**Created**: 2026-12-24

**Status**: Draft

## Overview

This specification maps the complete end-to-end workflow across all CafeFlow modules, showing how customer ordering, waiter operations, kitchen display, cashier/billing, manager dashboard, and owner dashboard interact seamlessly.

## Complete Workflow Map

### Phase 1: Table Assignment and Session Creation

```
Customer Arrives at Table
         |
         v
Waiter views floor plan
         |
         v
Waiter assigns customer to table
         |
         v
System creates DiningSession (Status: Occupied)
         |
         v
System notifies manager (table status update)
```

### Phase 2: Order Creation

#### Option A: QR Ordering

```
Customer scans QR code
         |
         v
System validates QR session
         |
         v
Customer views menu
         |
         v
Customer selects items, adds customizations
         |
         v
Customer places order
         |
         v
System creates Order (Source: CustomerQR, Status: Draft)
         |
         v
System sends notification to kitchen
         |
         v
System updates waiter dashboard
```

#### Option B: Waiter-Assisted Ordering

```
Waiter creates order for table
         |
         v
System creates Order (Source: Waiter, Status: Draft)
         |
         v
Waiter adds items with customizations
         |
         v
Waiter submits order
         |
         v
System changes Order status to Submitted
         |
         v
System sends notification to kitchen
         |
         v
System updates manager dashboard
```

### Phase 3: Kitchen Processing

```
Kitchen receives order notification
         |
         v
System routes items to stations (Hot, Cold, Beverage, Bakery)
         |
         v
Kitchen staff views ticket
         |
         v
Kitchen changes status to Preparing
         |
         v
Kitchen marks items as Ready
         |
         v
System sends notification to waiter
         |
         v
System updates order status to Ready
```

### Phase 4: Service Completion

```
Waiter receives ready notification
         |
         v
Waiter marks items as Served
         |
         v
System changes order status to Served
         |
         v
Waiter requests bill
         |
         v
System changes DiningSession status to BillingRequested
         |
         v
System notifies cashier
```

### Phase 5: Payment Processing

```
Cashier views billing request
         |
         v
Cashier generates invoice
         |
         v
Cashier applies discounts (if authorized)
         |
         v
Cashier calculates taxes
         |
         v
Customer pays (Cash/UPI/Card/Split)
         |
         v
Cashier records payment
         |
         v
System changes DiningSession status to PaymentPending
         |
         v
System verifies payment result
         |
         v
System changes DiningSession status to Closed
         |
         v
System updates table status to Available
         |
         v
System updates manager dashboard
```

### Phase 6: Reporting and Analytics

```
System aggregates daily sales data
         |
         v
System calculates performance metrics
         |
         v
System updates owner dashboard
         |
         v
Manager reviews operational metrics
         |
         v
Owner views financial reports
```

## Data Flow Diagram

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   Customer  │     │    Waiter   │     │   Kitchen   │
│   (QR App)  │     │             │     │   Display   │
└──────┬──────┘     └──────┬──────┘     └──────┬──────┘
       │                   │                   │
       │                   │                   │
       v                   v                   v
┌─────────────────────────────────────────────────────┐
│                 CafeFlow Backend API                │
│                                                     │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐ │
│  │   Orders    │  │  Sessions   │  │  Menu Mgmt  │ │
│  │   Engine    │  │   Engine    │  │             │ │
│  └─────────────┘  └─────────────┘  └─────────────┘ │
│                                                     │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐ │
│  │  Kitchen    │  │   Billing   │  │  Users/Roles│ │
│  │  Routing    │  │   Engine    │  │             │ │
│  └─────────────┘  └─────────────┘  └─────────────┘ │
└──────────────────────────┬──────────────────────────┘
                           │
                           v
┌─────────────────────────────────────────────────────┐
│              SignalR Notification Hub               │
│  - Order Status Updates                             │
│  - Kitchen Notifications                            │
│  - Table Status Changes                             │
│  - Manager Dashboard Updates                        │
└──────────────────────────┬──────────────────────────┘
                           │
         ┌─────────────────┼─────────────────┐
         v                 v                 v
┌─────────────────┐ ┌─────────────────┐ ┌─────────────────┐
│   Cashier       │ │   Manager       │ │    Owner        │
│   Interface     │ │   Dashboard     │ │   Dashboard     │
└─────────────────┘ └─────────────────┘ └─────────────────┘
```

## Order Lifecycle

```
Draft
  │
  ├─ Customer modifies order
  │
  v
Submitted
  │
  ├─ Waiter adds items
  │
  v
Accepted
  │
  ├─ Kitchen acknowledges preparation
  │
  v
Preparing
  │
  ├─ Kitchen marks items ready
  │
  v
Ready
  │
  ├─ Waiter marks items served
  │
  v
Served
  │
  ├─ Waiter requests bill
  │
  v
Completed
  │
  ├─ Payment processed
  │
  v
Closed (DiningSession)
```

## Dining Session Lifecycle

```
Available Table
  │
  ├─ Reservation made (optional)
  │
  v
Reserved
  │
  ├─ Customer assigned
  │
  v
Occupied
  │
  ├─ All items served
  │
  v
Billing Requested
  │
  ├─ Payment initiated
  │
  v
Payment Pending
  │
  ├─ Payment verified
  │
  v
Closed
  │
  ├─ Next customer assigned
  │
  v
Available Table
```

## Integration Points

### Customer QR Ordering Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| QR Code | Table QR scanner | Table ID, Branch ID |
| QR Session | Backend validation | Session token, expiry |
| Menu | Customer app | Menu items, prices, images |
| Order | Backend API | Order details, customizations |
| Status | SignalR | Real-time status updates |

### Waiter Operations Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| Floor Plan | Waiter app | Table positions, status |
| Order Creation | Backend API | Order details |
| Kitchen Notification | SignalR | Order ready alerts |
| Billing Request | Backend API | Session closure request |

### Kitchen Display Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| Order Receipt | SignalR | New order notifications |
| Station Routing | Backend | Item-to-station mapping |
| Status Update | Backend API | Preparation status |
| Ready Notification | SignalR | Items ready alerts |

### Cashier/Billing Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| Session Retrieval | Backend API | Active sessions |
| Invoice Generation | Backend API | Calculated totals |
| Payment Recording | Backend API | Payment details |
| Refund Processing | Backend API | Refund authorization |

### Manager Dashboard Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| Real-time Metrics | SignalR | Live updates |
| Order Management | Backend API | Order status |
| Table Management | Backend API | Table assignments |
| Reporting | Backend API | Historical data |

### Owner Dashboard Integration

| Component | Integration Point | Data Flow |
|-----------|-------------------|-----------|
| Financial Reports | Backend API | Sales data |
| Performance Metrics | Backend API | Staff/kitchen metrics |
| Inventory Value | Backend API | Stock levels, costs |
| Branch Comparisons | Backend API | Multi-branch data |

## Business Rules Enforcement

### Order Uniqueness
- Every order MUST have a unique identifier
- Order ID format: `ORD-{RestaurantCode}-{YYYYMMDD}-{SequenceNumber}`

### Restaurant Context
- Every order MUST be associated with exactly one restaurant
- Restaurant ID is derived from table assignment

### Dining Session Association
- Dine-in orders MUST be associated with a dining session
- Session is created when customer is assigned to table

### Additional Orders
- Additional orders MUST be supported within an active dining session
- All orders in session contribute to single bill

### Order History Preservation
- All orders MUST be preserved for audit and reporting
- Orders cannot be deleted, only cancelled with audit trail

### Modification Tracking
- System MUST track who created and modified orders
- All modifications MUST be logged with timestamp and user ID

### Payment Record Prevention
- System MUST prevent duplicate payment records
- Payment ID is unique and verified against existing records

### Partial Payment Support
- System MUST support partial payments
- Session remains in PaymentPending until fully paid

### Invoice Protection
- Completed invoices MUST be protected from unauthorized changes
- Only authorized managers can modify closed invoices

### Cancellation and Refund Audit
- All cancellations and refunds MUST be audited
- Audit includes reason, authorization, and timestamp

## Unresolved Business Decisions

1. **Order Numbering**: Should order numbers be sequential per day or globally unique?
2. **Session Timeout**: Should Occupied sessions auto-transition after inactivity period?
3. **QR Session Expiry**: How long should QR sessions remain valid?
4. **Table Release**: Can waiters release tables without closing sessions?
5. **Multi-Session Tables**: Should large tables support multiple simultaneous sessions?
6. **Payment Verification**: How should UPI and card payments be verified?
7. **Refund Authorization**: Who can authorize refunds and what is the approval process?
8. **Tax Configuration**: How are tax rates configured per item type and location?
9. **Report Granularity**: Should reports be hourly, daily, weekly, or monthly?
10. **Data Retention**: How long should historical data be retained?