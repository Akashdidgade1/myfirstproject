# Feature Specification: Data Model

**Feature Branch**: `###-data-model`

**Created**: 2026-12-24

**Status**: Draft

## Overview

This specification defines the core data entities, relationships, and constraints for the CafeFlow restaurant management system.

## Core Entities

### Restaurant

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique restaurant identifier |
| name | string | Required, max 100 chars | Restaurant name |
| address | string | Required, max 500 chars | Physical address |
| phone | string | Optional, max 20 chars | Contact phone |
| email | string | Optional, max 100 chars | Contact email |
| timezone | string | Required | Restaurant timezone |
| tax_rates | JSON | Optional | Default tax rates by item type |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### Table

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique table identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| table_number | int | Required, unique per restaurant | Display number |
| capacity | int | Required, min 1 | Maximum seating capacity |
| location | string | Optional, max 100 chars | Location description (e.g., "Patio", "Window") |
| qr_code_data | string | Optional | Encoded QR code data |
| status | enum | Required | Available, Reserved, Occupied, Cleaning |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### MenuItem

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique menu item identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| category_id | GUID | FK, Required | Reference to MenuCategory |
| name | string | Required, max 100 chars | Item name |
| description | string | Optional, max 1000 chars | Item description |
| price | decimal | Required, min 0 | Base price |
| image_url | string | Optional | URL to item image |
| is_available | boolean | Required, default true | Availability status |
| station_id | GUID | FK, Required | Reference to KitchenStation |
| preparation_time | int | Optional, min 1 | Estimated prep time in minutes |
| tax_rate_id | string | Optional | Tax rate identifier |
| sort_order | int | Required, default 0 | Display order |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### MenuCategory

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique category identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| name | string | Required, max 50 chars | Category name |
| description | string | Optional, max 200 chars | Category description |
| is_active | boolean | Required, default true | Active status |
| sort_order | int | Required, default 0 | Display order |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### KitchenStation

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique station identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| name | string | Required, max 50 chars | Station name (Hot Kitchen, Cold Kitchen, Beverage, Bakery) |
| display_name | string | Required, max 50 chars | Display name |
| is_active | boolean | Required, default true | Active status |
| sort_order | int | Required, default 0 | Display order |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### User

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique user identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| employee_id | string | Optional, unique | Employee ID |
| name | string | Required, max 100 chars | Full name |
| email | string | Optional, max 100 chars | Email address |
| phone | string | Optional, max 20 chars | Phone number |
| role | enum | Required | Owner, Manager, Waiter, Kitchen, Cashier |
| password_hash | string | Required | Hashed password |
| is_active | boolean | Required, default true | Active status |
| last_login_at | datetime | Optional | Last login timestamp |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### DiningSession

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique session identifier |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| table_id | GUID | FK, Required | Reference to Table |
| waiter_id | GUID | FK, Required | Reference to User (Waiter) |
| status | enum | Required | Available, Reserved, Occupied, BillingRequested, PaymentPending, Closed |
| started_at | datetime | Required | Session start timestamp |
| closed_at | datetime | Optional | Session end timestamp |
| created_by | GUID | FK, Required | User who created session |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### Order

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique order identifier |
| order_number | string | Required, unique | Display order number |
| restaurant_id | GUID | FK, Required | Reference to Restaurant |
| session_id | GUID | FK, Required | Reference to DiningSession |
| source | enum | Required | CustomerQR, Waiter, Cashier, Manager |
| created_by | GUID | FK, Required | User who created order |
| status | enum | Required | Draft, Submitted, Accepted, Preparing, Ready, Served, Completed, Cancelled |
| subtotal | decimal | Required, min 0 | Sum of item prices |
| tax_total | decimal | Required, min 0 | Total tax amount |
| discount_total | decimal | Required, default 0 | Total discount amount |
| total | decimal | Required, min 0 | Final total (subtotal + tax - discount) |
| special_instructions | string | Optional | General order instructions |
| notes | string | Optional | Internal notes |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |
| cancelled_at | datetime | Optional | Cancellation timestamp |
| cancelled_by | GUID | FK, Optional | User who cancelled |
| cancellation_reason | string | Optional | Reason for cancellation |

### OrderItem

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique order item identifier |
| order_id | GUID | FK, Required | Reference to Order |
| menu_item_id | GUID | FK, Required | Reference to MenuItem |
| quantity | int | Required, min 1 | Number of items |
| unit_price | decimal | Required, min 0 | Price at time of order |
| total_price | decimal | Required, min 0 | quantity × unit_price |
| special_instructions | string | Optional | Item-specific instructions |
| status | enum | Required | Draft, Submitted, Accepted, Preparing, Ready, Served, Completed, Cancelled |
| station_id | GUID | FK, Required | Reference to KitchenStation |
| created_at | datetime | Required | Creation timestamp |
| updated_at | datetime | Required | Last update timestamp |

### Invoice

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique invoice identifier |
| session_id | GUID | FK, Required | Reference to DiningSession |
| invoice_number | string | Required, unique | Display invoice number |
| subtotal | decimal | Required, min 0 | Sum of item prices |
| tax_total | decimal | Required, min 0 | Total tax amount |
| discount_total | decimal | Required, default 0 | Total discount amount |
| total | decimal | Required, min 0 | Final total |
| status | enum | Required | Draft, Generated, Paid, Refunded, Closed |
| generated_by | GUID | FK, Required | User who generated invoice |
| generated_at | datetime | Required | Generation timestamp |
| closed_at | datetime | Optional | Closure timestamp |
| closed_by | GUID | FK, Optional | User who closed invoice |

### Payment

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique payment identifier |
| invoice_id | GUID | FK, Required | Reference to Invoice |
| payment_number | string | Required, unique | Display payment number |
| method | enum | Required | Cash, UPI, Card, Split |
| amount | decimal | Required, min 0 | Payment amount |
| status | enum | Required | Pending, Completed, Failed, Refunded |
| reference_number | string | Optional | Payment gateway reference |
| card_last_four | string | Optional | Last 4 digits of card |
| upi_transaction_id | string | Optional | UPI transaction identifier |
| processed_by | GUID | FK, Required | User who processed payment |
| processed_at | datetime | Required | Processing timestamp |
| verified_at | datetime | Optional | Verification timestamp |
| verified_by | GUID | FK, Optional | User who verified payment |

### Refund

| Attribute | Type | Constraints | Description |
|-----------|------|-------------|-------------|
| id | GUID | PK, Required | Unique refund identifier |
| payment_id | GUID | FK, Required | Reference to Payment |
| amount | decimal | Required, min 0 | Refund amount |
| reason | string | Required, max 500 chars | Reason for refund |
| status | enum | Required | Pending, Approved, Processed, Rejected |
| authorized_by | GUID | FK, Required | User who authorized refund |
| authorized_at | datetime | Required | Authorization timestamp |
| processed_at | datetime | Optional | Processing timestamp |
| processed_by | GUID | FK, Optional | User who processed refund |

## Entity Relationships

```
Restaurant 1 ──< Table
Restaurant 1 ──< MenuItem
MenuItem >─── MenuCategory
MenuItem >─── KitchenStation
Restaurant 1 ──< KitchenStation
Restaurant 1 ──< User
Restaurant 1 ──< DiningSession
Table >─── DiningSession
User >─── DiningSession (as waiter)
DiningSession 1 ──< Order
User >─── Order (as creator)
Order 1 ──< OrderItem
MenuItem >─── OrderItem
KitchenStation >─── OrderItem
DiningSession >─── Invoice
Order >─── Invoice
User >─── Invoice (as generator)
Invoice 1 ──< Payment
User >─── Payment (as processor)
Payment 1 ──< Refund
User >─── Refund (as authorizer)
```

## Key Constraints and Business Rules

### Order Uniqueness
- Order numbers MUST be unique within a restaurant
- Format: `ORD-{RestaurantCode}-{YYYYMMDD}-{SequenceNumber}`

### Session Integrity
- A table CANNOT have multiple active sessions
- Session status transitions MUST follow defined lifecycle
- Session MUST be associated with exactly one table

### Payment Integrity
- Payment amounts MUST NOT exceed invoice total
- A payment CANNOT be recorded twice for the same invoice
- Refund amount MUST NOT exceed original payment amount

### Order Item Constraints
- Order item quantity MUST be >= 1
- Order item total_price = quantity × unit_price
- Order item status transitions MUST follow defined lifecycle

### Audit Trail
- All modifications MUST be logged with user ID and timestamp
- Cancellation and refund MUST include reason and authorization

## Indexes

### Restaurant
- `idx_restaurant_name` on (name)

### Table
- `idx_table_restaurant` on (restaurant_id)
- `idx_table_status` on (status)

### MenuItem
- `idx_menuitem_restaurant` on (restaurant_id)
- `idx_menuitem_category` on (category_id)
- `idx_menuitem_available` on (is_available)

### User
- `idx_user_restaurant` on (restaurant_id)
- `idx_user_role` on (role)
- `idx_user_email` on (email)

### DiningSession
- `idx_session_table` on (table_id)
- `idx_session_status` on (status)
- `idx_session_restaurant` on (restaurant_id)

### Order
- `idx_order_session` on (session_id)
- `idx_order_status` on (status)
- `idx_order_restaurant` on (restaurant_id)
- `idx_order_number` on (order_number)

### OrderItem
- `idx_orderitem_order` on (order_id)
- `idx_orderitem_station` on (station_id)

### Invoice
- `idx_invoice_session` on (session_id)
- `idx_invoice_status` on (status)
- `idx_invoice_number` on (invoice_number)

### Payment
- `idx_payment_invoice` on (invoice_id)
- `idx_payment_status` on (status)
- `idx_payment_method` on (method)

## Unresolved Business Decisions

1. **Tax Rate Storage**: Should tax rates be stored as simple percentages or with complex rules?
2. **Menu Versioning**: Should menu items be versioned or updated in place?
3. **Price History**: Should we track historical prices for audit purposes?
4. **Discount Storage**: How should discounts be stored and applied (percentage vs fixed amount)?
5. **Reservation Data**: What additional data should be stored for reservations?
6. **Shift Scheduling**: Should shift schedules be part of User entity or separate entity?