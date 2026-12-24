# Feature Specification: End-to-End Workflow Mapping

**Feature Branch**: `###-workflow-mapping`

**Created**: 2026-12-24

**Status:** Draft

## Overview

This document maps the complete end-to-end workflow across all CafeFlow modules, showing how the 11 spec kit deliverables interconnect.

## Module Interconnection Map

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           CafeFlow Ecosystem                               │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌──────────────────┐    ┌──────────────────┐    ┌──────────────────┐  │
│  │  Customer        │    │   Waiter         │    │   Kitchen        │  │
│  │  Ordering        │    │   Operations     │    │   Display        │  │
│  │                  │    │                  │    │                  │  │
│  │  - QR Scan       │    │  - Floor Plan    │    │  - Order Receipt │  │
│  │  - Menu Browse   │◄──►│  - Table Assign  │◄──►│  - Station View │  │
│  │  - Cart Mgmt     │    │  - Order Create  │    │  - Item Status  │  │
│  │  - Order Submit  │    │  - Add Items     │    │  - Ready Notify │  │
│  │  - Status Track  │    │  - Status Track  │    │                  │  │
│  └────────┬─────────┘    └────────┬─────────┘    └────────┬─────────┘  │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Dining        │              │              │
│           │              │   Session       │              │              │
│           │              │   Engine        │              │              │
│           │              │                 │              │              │
│           │              │ - Session Mgmt  │              │              │
│           │              │ - Table Status  │              │              │
│           │              │ - Order Link    │              │              │
│           │              │ - Lifecycle     │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Order         │              │              │
│           │              │   Engine        │              │              │
│           │              │                 │              │              │
│           │              │ - Order Mgmt    │              │              │
│           │              │ - Status Flow   │              │              │
│           │              │ - Item Tracking │              │              │
│           │              │ - History       │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Kitchen       │              │              │
│           │              │   Routing       │              │              │
│           │              │                 │              │              │
│           │              │ - Station Assign│              │              │
│           │              │ - Item Routing  │              │              │
│           │              │ - Status Sync   │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Billing       │              │              │
│           │              │   Engine        │              │              │
│           │              │                 │              │              │
│           │              │ - Invoice Gen   │              │              │
│           │              │ - Payment Proc  │              │              │
│           │              │ - Tax Calc      │              │              │
│           │              │ - Discount App  │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Cashier       │              │              │
│           │              │   Interface     │              │              │
│           │              │                 │              │              │
│           │              │ - Session View  │              │              │
│           │              │ - Invoice View  │              │              │
│           │              │ - Payment Proc  │              │              │
│           │              │ - Refund Proc   │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Manager       │              │              │
│           │              │   Dashboard     │              │              │
│           │              │                 │              │              │
│           │              │ - Order Monitor │              │              │
│           │              │ - Table Monitor │              │              │
│           │              │ - Staff Monitor │              │              │
│           │              │ - Kitchen Perf  │              │              │
│           │              │ - Menu Mgmt     │              │              │
│           │              │ - Reports       │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   Owner         │              │              │
│           │              │   Dashboard     │              │              │
│           │              │                 │              │              │
│           │              │ - Sales View    │              │              │
│           │              │ - Profit View   │              │              │
│           │              │ - Inventory     │              │              │
│           │              │ - Staff Perf    │              │              │
│           │              │ - Branch Comp   │              │              │
│           │              └────────┬────────┘              │              │
│           │                       │                       │              │
│           │              ┌────────▼────────┐              │              │
│           │              │                 │              │              │
│           │              │   SignalR       │              │              │
│           │              │   Hub           │              │              │
│           │              │                 │              │              │
│           │              │ - Real-time     │              │              │
│           │              │ - Notifications │              │              │
│           │              │ - Status Sync   │              │              │
│           │              │ - Reconnect     │              │              │
│           │              └─────────────────┘              │              │
│           │                                               │              │
└─────────────────────────────────────────────────────────────────────────────┘
```

## Data Flow Through Modules

### Phase 1: Session Creation Flow

```
Customer/Waiter Action
        │
        ▼
[Table Assignment]
        │
        ▼
[DiningSession Engine] ◄── Creates session record
        │
        ▼
[Session Status Update]
        │
        ▼
[SignalR Hub] ──► Manager Dashboard (table status update)
        │
        ▼
[Table Record Updated]
```

### Phase 2: Order Creation Flow

```
Customer/Waiter Action
        │
        ▼
[Order Engine] ◄── Creates order record
        │
        ▼
[Order Item Engine] ◄── Creates order items
        │
        ▼
[Kitchen Routing Engine] ◄── Routes items to stations
        │
        ▼
[SignalR Hub] ──► Kitchen Display (new order notification)
        │
        ▼
[Kitchen Display] ◄── Receives and displays order
```

### Phase 3: Kitchen Processing Flow

```
Kitchen Staff Action
        │
        ▼
[Kitchen Display]
        │
        ▼
[Order Status Update]
        │
        ▼
[SignalR Hub] ──► Waiter App (item ready notification)
        │
        ▼
[Waiter App] ◄── Receives notification
        │
        ▼
[Customer App] ◄── Receives status update (via SignalR)
```

### Phase 4: Billing Flow

```
Waiter Action
        │
        ▼
[Billing Engine] ◄── Generates invoice
        │
        ▼
[Cashier Interface] ◄── Receives billing request
        │
        ▼
[Payment Processing] ◄── Records payment
        │
        ▼
[SignalR Hub] ──► Manager Dashboard (session closed)
        │
        ▼
[Owner Dashboard] ◄── Receives sales data
```

## Module Dependencies

### Customer Ordering Module
- **Depends On**: Dining Session Engine (for QR session validation)
- **Provides To**: Order Engine (order creation)
- **Notifies**: SignalR Hub (status updates)

### Waiter Operations Module
- **Depends On**: Table Management, Order Engine, Dining Session Engine
- **Provides To**: Kitchen Routing (order submission)
- **Notifies**: SignalR Hub (status updates)

### Kitchen Display System Module
- **Depends On**: Order Engine, SignalR Hub
- **Provides To**: Waiter App (ready notifications)
- **Notifies**: SignalR Hub (status updates)

### Cashier and Billing Module
- **Depends On**: Order Engine, Dining Session Engine
- **Provides To**: None (terminal module)
- **Notifies**: SignalR Hub (session closure)

### Manager Dashboard Module
- **Depends On**: All modules (data aggregation)
- **Provides To**: None (monitoring module)
- **Notifies**: None

### Owner Dashboard Module
- **Depends On**: All modules (historical data)
- **Provides To**: None (reporting module)
- **Notifies**: None

### Real-Time Notifications Module
- **Depends On**: SignalR infrastructure
- **Provides To**: All modules (notifications)
- **Notifies**: All connected clients

## Shared Data Models

### Order Status Flow
```
CustomerQR/Waiter
    │
    ▼
Order (Status: Draft)
    │
    ▼
Submit Order
    │
    ▼
Order (Status: Submitted)
    │
    ▼
Kitchen Accepts
    │
    ▼
Order (Status: Accepted)
    │
    ▼
Kitchen Starts Prep
    │
    ▼
Order (Status: Preparing)
    │
    ▼
Kitchen Completes
    │
    ▼
Order (Status: Ready)
    │
    ▼
Waiter Serves
    │
    ▼
Order (Status: Served)
    │
    ▼
Billing Requested
    │
    ▼
Order (Status: Completed)
```

### Dining Session Status Flow
```
Available Table
    │
    ▼
Table (Status: Available)
    │
    ▼
Customer Assigned
    │
    ▼
DiningSession (Status: Occupied)
    │
    ▼
Orders Created
    │
    ▼
All Items Served
    │
    ▼
DiningSession (Status: BillingRequested)
    │
    ▼
Payment Initiated
    │
    ▼
DiningSession (Status: PaymentPending)
    │
    ▼
Payment Verified
    │
    ▼
DiningSession (Status: Closed)
    │
    ▼
Table (Status: Available)
```

## Integration Points Summary

| Source Module | Target Module | Integration Type | Data Flow |
|---------------|---------------|------------------|-----------|
| Customer Ordering | Order Engine | API | Create orders |
| Waiter Operations | Order Engine | API | Create/modify orders |
| Order Engine | Kitchen Routing | Internal | Route items |
| Order Engine | SignalR Hub | Event | Order notifications |
| Kitchen Display | SignalR Hub | Event | Status updates |
| Order Engine | Billing Engine | API | Generate invoices |
| Billing Engine | Cashier Interface | API | Billing requests |
| Cashier Interface | SignalR Hub | Event | Session closure |
| All Modules | SignalR Hub | Event | Real-time updates |
| All Modules | Manager Dashboard | API/Event | Monitoring data |
| All Modules | Owner Dashboard | API | Historical reports |

## Unresolved Integration Questions

1. **API Gateway**: Should there be a single API gateway for all module communication?
2. **Event Bus**: Should we use a message queue (e.g., RabbitMQ, Kafka) for event-driven communication?
3. **Data Consistency**: How should we handle eventual consistency between modules?
4. **Circuit Breakers**: Should we implement circuit breakers for module failures?
5. **Rate Limiting**: Should we implement rate limiting for API calls between modules?
6. **Caching Strategy**: What data should be cached at each module level?