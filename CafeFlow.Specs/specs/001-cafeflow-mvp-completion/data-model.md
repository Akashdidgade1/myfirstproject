# Data Model: CafeFlow MVP Completion

The QR implementation reuses the existing entities in `CafeFlow.Database/Models/BaseEntities.cs`; it does not require a new table or columns.

## Existing Core Relationships

- `Restaurant` owns tables, users, menu categories/items, kitchen stations, and dining sessions.
- `DiningSession` belongs to one restaurant and table and has a waiter, orders, and invoices.
- `Order` belongs to one session and restaurant and contains priced `OrderItem` snapshots.
- Each `OrderItem` references its menu item and assigned kitchen station.
- `Invoice` consolidates a session; `Payment` records amounts against an invoice; `Refund` records a payment refund and authorization.
- `QrSession` associates a token and expiry with a table and restaurant.

QR tokens are cryptographically random, stored as SHA-256 hashes, expire two hours after issuance, and are revoked on reissue or dining-session closure. Since the current `QrSession` schema has no dining-session foreign key, each customer request also resolves the table's currently open dining session; closed sessions cannot be reused.

Anonymous QR orders retain `OrderSource.CustomerQR`; `CreatedById` is set to the session's assigned waiter as the responsible staff member because the current schema requires a user foreign key and has no anonymous actor field.

## Invariants to Enforce

1. A table has at most one active session (Reserved, Occupied, BillingRequested, or PaymentPending).
2. Every order's restaurant matches its session's restaurant; every menu item and station matches that restaurant.
3. Order item prices are copied from the authoritative menu at order creation.
4. One invoice is generated per session; invoice totals reconcile to included billable orders and authorized discounts.
5. Completed payments cannot exceed the remaining invoice balance, including under concurrent requests.
6. Refund totals cannot exceed the completed payment balance and must retain reason/authorization.
7. Session/table state and invoice/payment state change only through allowed lifecycle transitions.

## Schema and Migration Note

Fresh SQL Server databases must be initialized with the checked-in EF migrations; API startup does not apply migrations. Existing databases initialized with `EnsureCreated` have no EF migration history. Do not run `dotnet ef database update` against those databases until a backup, schema comparison, and DBA-reviewed migration-history adoption have been completed.
