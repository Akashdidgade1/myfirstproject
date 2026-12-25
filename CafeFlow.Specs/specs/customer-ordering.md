# Feature Specification: Customer Ordering

**Feature Branch**: `###-customer-ordering`

**Created**: 2026-12-24

**Status**: Draft

## User Scenarios & Testing

### User Story 1 - Browse Menu via QR Code (Priority: P1)

Customer scans table QR code and views the restaurant menu with food descriptions, prices, and images.

**Why this priority**: This is the entry point for QR ordering - without it, customers cannot access the menu.

**Independent Test**: Scan QR code at any table, verify menu loads with correct items, prices, and images.

**Acceptance Scenarios**:
1. **Given** customer is at a table with QR code enabled, **When** they scan the QR code with their mobile device, **Then** they see the restaurant menu with food items, descriptions, prices, and images
2. **Given** menu is displayed, **When** customer scrolls through categories, **Then** all menu items load correctly with proper images

### User Story 2 - Select Items and Customize Order (Priority: P1)

Customer selects food items, chooses quantities, adds add-ons, and provides special instructions.

**Why this priority**: Core ordering functionality - customers need to customize their orders.

**Independent Test**: Add items to cart with various quantities and customizations, verify order details are captured correctly.

**Acceptance Scenarios**:
1. **Given** customer is viewing menu items, **When** they select an item and choose quantity/add-ons, **Then** the item is added to cart with correct specifications
2. **Given** item is in cart, **When** customer adds special instructions, **Then** instructions are saved with the order item

### User Story 3 - Place Order via QR (Priority: P1)

Customer places order through QR ordering system.

**Why this priority**: The primary transaction - customers need to submit orders.

**Independent Test**: Place a complete order via QR, verify it appears in kitchen system with correct details.

**Acceptance Scenarios**:
1. **Given** customer has items in cart, **When** they submit the order, **Then** order is created with unique identifier and sent to kitchen
2. **Given** order is submitted, **When** customer views order status, **Then** they see real-time status updates (Draft -> Submitted -> Accepted -> Preparing -> Ready)

### User Story 4 - Track Order Status (Priority: P2)

Customer tracks their order status in real-time.

**Why this priority**: Provides visibility and sets customer expectations.

**Independent Test**: Monitor order status changes from submission to completion.

**Acceptance Scenarios**:
1. **Given** order is submitted, **When** kitchen staff updates order status, **Then** customer sees updated status on their device
2. **Given** order is ready, **When** customer checks status, **Then** they see "Ready for pickup" notification

### User Story 5 - Request Waiter Assistance (Priority: P2)

Customer can request waiter assistance for various needs.

**Why this priority**: Important for service recovery and additional requests.

**Independent Test**: Send waiter request, verify it reaches staff interface.

**Acceptance Scenarios**:
1. **Given** customer is dining, **When** they request waiter assistance, **Then** request appears in waiter/staff interface
2. **Given** waiter is available, **When** they acknowledge request, **Then** customer receives confirmation

### User Story 6 - Request Bill and View Invoice (Priority: P2)

Customer requests bill and views digital invoice.

**Why this priority**: Completes the dining experience with payment preparation.

**Independent Test**: Request bill, verify invoice displays with correct order totals.

**Acceptance Scenarios**:
1. **Given** dining session is active, **When** customer requests bill, **Then** invoice is generated with itemized costs, taxes, and totals
2. **Given** invoice is displayed, **When** customer reviews it, **Then** all charges are accurate and itemized

## Requirements

### Functional Requirements

- **FR-001**: System MUST allow customers to view restaurant menu with food items, descriptions, prices, and images
- **FR-002**: System MUST allow customers to select quantities and add-ons for menu items
- **FR-003**: System MUST allow customers to add special instructions to order items
- **FR-004**: System MUST allow customers to place orders through QR code scanning
- **FR-005**: System MUST generate unique order identifiers for each order
- **FR-006**: System MUST associate orders with appropriate restaurant context
- **FR-007**: System MUST display real-time order status updates to customers
- **FR-008**: System MUST allow customers to request waiter assistance
- **FR-009**: System MUST generate digital invoices with itemized costs
- **FR-010**: System MUST validate QR session tokens before allowing ordering
- **FR-011**: System MUST prevent duplicate payment records for the same order
- **FR-012**: System MUST preserve order history for completed orders

### QR Session Details

- Staff issue customer ordering tokens only for an occupied table session.
- Tokens expire after two hours, are stored as hashes, and are revoked on reissue or session closure.
- The customer client sends the token in the `X-QR-Token` header; the URL fragment is used only to open the ordering page.
- Menu prices and kitchen station assignments are resolved and validated by the server when the order is created.

### Key Entities

- **Order**: Unique identifier, restaurant context, customer info, items, status, timestamps, source (CustomerQR, Waiter, Cashier, Manager)
- **OrderItem**: Order reference, menu item, quantity, price, add-ons, special instructions, status
- **MenuCategory**: Name, display order, active status
- **MenuItem**: Name, description, price, image URL, category, availability, station assignment
- **QRSession**: Token, table ID, restaurant ID, expiry, status
- **OrderStatus**: Draft, Submitted, Accepted, Preparing, Ready, Served, Completed

## Success Criteria

### Measurable Outcomes

- **SC-001**: Menu loads within 2 seconds on 4G mobile networks
- **SC-002**: Order placement completes within 3 seconds
- **SC-003**: Order status updates reach customer within 1 second of kitchen update
- **SC-004**: 95% of customers can successfully place orders via QR without assistance

## Assumptions

- Customers have smartphones with camera capability
- Restaurant has stable WiFi for QR ordering
- Tables have printed QR codes with table/branch encoding
- Payment processing is handled externally via payment provider interface