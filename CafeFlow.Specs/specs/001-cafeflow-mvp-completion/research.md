# Research: CafeFlow MVP Completion

## Decisions

### Preserve the existing application layout

- **Decision**: Implement in the existing ASP.NET Core API, EF Core database library, Angular app, and test projects.
- **Rationale**: These already implement the staff workflow and are the project's active architecture; new services/projects would increase scope without addressing a specified requirement.

### Keep API payloads separate from EF entities

- **Decision**: Return explicit response projections/DTOs from API endpoints.
- **Rationale**: EF navigation properties form cycles, and entity serialization already caused a 500 on order detail retrieval. Explicit payloads also prevent accidental exposure of unrelated fields.

### Treat live events as hints, not the source of truth

- **Decision**: Keep persistent API reads authoritative and use SignalR for prompt refresh/notification.
- **Rationale**: This meets the reconnect/stale-state requirement without introducing durable event infrastructure before it is needed.

### Preserve SQL data and defer schema upgrades to an explicit migration path

- **Decision**: Keep SQL Server migrations as explicit operator actions, preserve the original `InitialCreate` migration, and use `AddRemainingSchema` to cover the rest of the current EF model. Keep `EnsureCreated` only for the in-memory test provider.
- **Rationale**: `EnsureCreated` will not evolve an existing database and creates no migration history. Fresh SQL Server databases must be initialized with `dotnet ef database update`; databases previously initialized through `EnsureCreated` require backup, schema comparison, and DBA-reviewed migration-history adoption before later migrations can be applied.

### Use one-time table tokens for QR ordering

- **Decision**: Staff issue a random two-hour token only for an occupied table session. Store its SHA-256 hash, return the raw value once, and pass it to customer endpoints through `X-QR-Token`.
- **Rationale**: The opaque token avoids a customer login requirement, is scoped to the current table session, and is not sent in HTTP URLs. The frontend uses a URL fragment to launch customer mode; the fragment is not sent to the web server.
- **Lifecycle**: A replacement token revokes the prior one; session closure revokes all outstanding tokens for that table. Each API request resolves the currently active session, so a closed session cannot be reused.
- **Audit limitation**: Anonymous QR orders use the session's assigned waiter as the responsible staff user and retain `CustomerQR` as their source. A future customer identity/audit model may replace this attribution.

## Alternatives Considered

- **Rewrite the app around a new architecture**: rejected; unnecessary for the current feature and risky to working flows.
- **Use SignalR as the only state store**: rejected; disconnected clients need authoritative refreshes.
- **Reset the SQL Server database to apply model changes**: rejected; existing user data must be preserved.

## Open Risks

- QR order submissions are protected against double-clicks in the UI but do not yet use a persisted idempotency key for retry-after-timeout cases.
- The Playwright QR workflow is added but has not been run against the current local services; the API and Angular build checks pass.
- Concurrent session creation and payment recording need database-level guarantees; the current integration suite uses EF InMemory and cannot validate SQL Server locking/index behavior.
- The broad feature spec includes refunds and complete tenant scoping that are not covered by the current smoke tests.
