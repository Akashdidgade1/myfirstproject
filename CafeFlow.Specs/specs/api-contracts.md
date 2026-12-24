# Feature Specification: API Contracts

**Feature Branch**: `###-api-contracts`

**Created**: 2026-12-24

**Status**: Draft

## Overview

This specification defines the REST API and SignalR contracts for the CafeFlow restaurant management system.

## Authentication and Authorization

### Authentication

All API endpoints require JWT Bearer authentication.

```
Authorization: Bearer <jwt_token>
```

### Role-Based Access Control

| Role | Description |
|------|-------------|
| Owner | Full access to all features and data |
| Manager | Access to management features, reports, and configuration |
| Waiter | Access to order taking, table management, and status updates |
| Kitchen | Access to kitchen display and order status updates |
| Cashier | Access to billing, payments, and refunds |
| CustomerQR | Limited access via QR session token |

## REST API Endpoints

### Authentication

#### POST /api/auth/login
Authenticate user and receive JWT token.

**Request Body:**
```json
{
  "email": "string",
  "password": "string"
}
```

**Response:**
```json
{
  "token": "string",
  "expiresAt": "datetime",
  "user": {
    "id": "guid",
    "name": "string",
    "role": "string"
  }
}
```

#### POST /api/auth/logout
Invalidate current JWT token.

**Response:**
```json
{
  "success": true
}
```

### Restaurants

#### GET /api/restaurants/{id}
Get restaurant details.

**Response:**
```json
{
  "id": "guid",
  "name": "string",
  "address": "string",
  "phone": "string",
  "email": "string",
  "timezone": "string"
}
```

### Tables

#### GET /api/restaurants/{restaurantId}/tables
Get all tables for a restaurant.

**Response:**
```json
[
  {
    "id": "guid",
    "tableNumber": "int",
    "capacity": "int",
    "location": "string",
    "status": "enum",
    "qrCodeData": "string"
  }
]
```

#### GET /api/tables/{id}
Get specific table details.

**Response:**
```json
{
  "id": "guid",
  "tableNumber": "int",
  "capacity": "int",
  "location": "string",
  "status": "enum",
  "qrCodeData": "string"
}
```

#### POST /api/tables/{id}/reserve
Reserve a table.

**Request Body:**
```json
{
  "customerName": "string",
  "partySize": "int",
  "reservationTime": "datetime"
}
```

**Response:**
```json
{
  "success": true,
  "reservationId": "guid"
}
```

### Menu

#### GET /api/restaurants/{restaurantId}/menu
Get complete menu with categories and items.

**Response:**
```json
{
  "categories": [
    {
      "id": "guid",
      "name": "string",
      "description": "string",
      "items": [
        {
          "id": "guid",
          "name": "string",
          "description": "string",
          "price": "decimal",
          "imageUrl": "string",
          "isAvailable": "boolean",
          "preparationTime": "int"
        }
      ]
    }
  ]
}
```

#### GET /api/menu/items/{id}
Get specific menu item details.

**Response:**
```json
{
  "id": "guid",
  "name": "string",
  "description": "string",
  "price": "decimal",
  "imageUrl": "string",
  "isAvailable": "boolean",
  "stationId": "guid",
  "preparationTime": "int"
}
```

### Dining Sessions

#### POST /api/sessions
Create a new dining session.

**Request Body:**
```json
{
  "tableId": "guid",
  "waiterId": "guid"
}
```

**Response:**
```json
{
  "id": "guid",
  "tableId": "guid",
  "waiterId": "guid",
  "status": "Occupied",
  "startedAt": "datetime"
}
```

#### GET /api/sessions/{id}
Get session details.

**Response:**
```json
{
  "id": "guid",
  "tableId": "guid",
  "waiterId": "guid",
  "status": "enum",
  "startedAt": "datetime",
  "closedAt": "datetime"
}
```

#### PUT /api/sessions/{id}/close
Close a dining session.

**Response:**
```json
{
  "success": true,
  "sessionId": "guid"
}
```

### Orders

#### POST /api/orders
Create a new order.

**Request Body:**
```json
{
  "sessionId": "guid",
  "source": "enum",
  "items": [
    {
      "menuItemId": "guid",
      "quantity": "int",
      "specialInstructions": "string"
    }
  ],
  "specialInstructions": "string"
}
```

**Response:**
```json
{
  "id": "guid",
  "orderNumber": "string",
  "sessionId": "guid",
  "source": "enum",
  "status": "Draft",
  "subtotal": "decimal",
  "taxTotal": "decimal",
  "total": "decimal"
}
```

#### GET /api/orders/{id}
Get order details.

**Response:**
```json
{
  "id": "guid",
  "orderNumber": "string",
  "sessionId": "guid",
  "source": "enum",
  "status": "enum",
  "items": [
    {
      "id": "guid",
      "menuItemId": "guid",
      "quantity": "int",
      "unitPrice": "decimal",
      "totalPrice": "decimal",
      "specialInstructions": "string",
      "status": "enum"
    }
  ],
  "subtotal": "decimal",
  "taxTotal": "decimal",
  "discountTotal": "decimal",
  "total": "decimal"
}
```

#### PUT /api/orders/{id}/submit
Submit an order to kitchen.

**Response:**
```json
{
  "success": true,
  "orderId": "guid"
}
```

#### PUT /api/orders/{id}/add-item
Add item to existing order.

**Request Body:**
```json
{
  "menuItemId": "guid",
  "quantity": "int",
  "specialInstructions": "string"
}
```

**Response:**
```json
{
  "success": true,
  "itemId": "guid"
}
```

### Kitchen

#### GET /api/kitchen/tickets
Get all active kitchen tickets.

**Response:**
```json
[
  {
    "ticketId": "guid",
    "orderId": "guid",
    "stationId": "guid",
    "items": [
      {
        "itemId": "guid",
        "menuItemId": "guid",
        "quantity": "int",
        "specialInstructions": "string",
        "status": "enum"
      }
    ],
    "receivedAt": "datetime"
  }
]
```

#### PUT /api/kitchen/tickets/{id}/ready
Mark ticket items as ready.

**Request Body:**
```json
{
  "itemIds": ["guid"],
  "markAllReady": "boolean"
}
```

**Response:**
```json
{
  "success": true,
  "orderId": "guid"
}
```

### Billing

#### GET /api/billing/sessions
Get active sessions requiring billing.

**Response:**
```json
[
  {
    "sessionId": "guid",
    "tableId": "guid",
    "orders": [
      {
        "orderId": "guid",
        "items": [
          {
            "itemId": "guid",
            "name": "string",
            "quantity": "int",
            "unitPrice": "decimal",
            "totalPrice": "decimal"
          }
        ],
        "subtotal": "decimal",
        "taxTotal": "decimal",
        "total": "decimal"
      }
    ],
    "total": "decimal"
  }
]
```

#### POST /api/billing/invoice
Generate invoice for session.

**Request Body:**
```json
{
  "sessionId": "guid",
  "discounts": [
    {
      "code": "string",
      "amount": "decimal"
    }
  ]
}
```

**Response:**
```json
{
  "invoiceId": "guid",
  "invoiceNumber": "string",
  "subtotal": "decimal",
  "taxTotal": "decimal",
  "discountTotal": "decimal",
  "total": "decimal"
}
```

### Payments

#### POST /api/payments
Record a payment.

**Request Body:**
```json
{
  "invoiceId": "guid",
  "method": "enum",
  "amount": "decimal",
  "referenceNumber": "string",
  "cardLastFour": "string",
  "upiTransactionId": "string"
}
```

**Response:**
```json
{
  "paymentId": "guid",
  "paymentNumber": "string",
  "status": "Completed",
  "amount": "decimal"
}
```

#### POST /api/payments/{id}/refund
Process a refund.

**Request Body:**
```json
{
  "amount": "decimal",
  "reason": "string"
}
```

**Response:**
```json
{
  "refundId": "guid",
  "status": "Processed",
  "amount": "decimal"
}
```

### Reports

#### GET /api/reports/daily-sales
Get daily sales report.

**Query Parameters:**
- date (optional, default: today)

**Response:**
```json
{
  "date": "date",
  "totalSales": "decimal",
  "totalOrders": "int",
  "averageOrderValue": "decimal",
  "paymentBreakdown": [
    {
      "method": "string",
      "amount": "decimal",
      "count": "int"
    }
  ]
}
```

#### GET /api/reports/table-occupancy
Get table occupancy report.

**Query Parameters:**
- date (optional, default: today)

**Response:**
```json
{
  "date": "date",
  "totalTables": "int",
  "occupiedTables": "int",
  "utilizationRate": "decimal",
  "averageTurnoverTime": "int"
}
```

## SignalR Hub Contracts

### NotificationHub

#### Connection
```
GET /notificationHub
```

#### Events

##### OrderCreated
Sent when a new order is created.

**Payload:**
```json
{
  "orderId": "guid",
  "orderNumber": "string",
  "sessionId": "guid",
  "tableId": "guid",
  "items": [
    {
      "itemId": "guid",
      "menuItemId": "guid",
      "name": "string",
      "quantity": "int",
      "stationId": "guid"
    }
  ],
  "timestamp": "datetime"
}
```

##### OrderStatusChanged
Sent when order status changes.

**Payload:**
```json
{
  "orderId": "guid",
  "orderNumber": "string",
  "oldStatus": "string",
  "newStatus": "string",
  "timestamp": "datetime"
}
```

##### ItemReady
Sent when kitchen items are marked ready.

**Payload:**
```json
{
  "orderId": "guid",
  "orderNumber": "string",
  "tableId": "guid",
  "itemIds": ["guid"],
  "timestamp": "datetime"
}
```

##### TableStatusChanged
Sent when table status changes.

**Payload:**
```json
{
  "tableId": "guid",
  "tableNumber": "int",
  "oldStatus": "string",
  "newStatus": "string",
  "timestamp": "datetime"
}
```

##### SessionClosed
Sent when dining session is closed.

**Payload:**
```json
{
  "sessionId": "guid",
  "tableId": "guid",
  "invoiceId": "guid",
  "total": "decimal",
  "timestamp": "datetime"
}
```

## Error Responses

### Standard Error Format
```json
{
  "error": {
    "code": "string",
    "message": "string",
    "details": "string"
  }
}
```

### Common Error Codes

| Code | Description | HTTP Status |
|------|-------------|-------------|
| AUTH_001 | Invalid credentials | 401 |
| AUTH_002 | Token expired | 401 |
| AUTH_003 | Insufficient permissions | 403 |
| VALIDATION_001 | Invalid request data | 400 |
| NOT_FOUND_001 | Resource not found | 404 |
| CONFLICT_001 | Resource conflict | 409 |
| BUSINESS_001 | Business rule violation | 422 |

## Unresolved Business Decisions

1. **API Versioning**: Should API be versioned (e.g., /api/v1/)?
2. **Rate Limiting**: Should rate limiting be implemented?
3. **Pagination**: Should list endpoints support pagination?
4. **Filtering**: Should endpoints support filtering and sorting?
5. **Webhook Events**: Should system emit webhooks for external integrations?
6. **API Documentation**: Should OpenAPI/Swagger documentation be generated?