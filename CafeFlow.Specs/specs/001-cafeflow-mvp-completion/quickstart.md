# Quickstart: CafeFlow MVP Completion

## Prerequisites

- .NET 10 SDK
- Node.js/npm and the installed frontend dependencies
- SQL Server Express database `CafeFlowDb` for local interactive use, or the existing EF InMemory test configuration
- Chromium installed through Playwright for browser tests

## Verify the Current Baseline

From the workspace root:

```powershell
dotnet test CafeFlow.Api.Tests\CafeFlow.Api.Tests.csproj
```

From `CafeFlow.Frontend`:

```powershell
npm run build
npm run e2e
```

The current Playwright workflow creates a paid session in the persistent development database. Do not run it against production data; clean up only test-created records when using the local SQL database.

## Local Application

- API: `http://localhost:5173`
- Angular: `http://localhost:4200`
- Demo staff accounts use the local seed credentials documented in the development configuration; do not use them in a deployed environment.
- Configure `ConnectionStrings:DefaultConnection` and `Jwt:Key` in the Git-ignored `CafeFlow.Api/appsettings.Development.json` or via `ConnectionStrings__DefaultConnection` and `Jwt__Key` environment variables before starting the API. Use a strong, unique JWT key of at least 32 bytes. Never commit real credentials.
- API integration tests supply a test-only signing key and use the in-memory database; they do not require local database credentials.
- Demo seed data retains the coffee and sandwich items and adds six Indian favorites. Seeded prices follow the application's existing USD display.

## SQL Server Migrations

SQL Server schema creation and upgrades are explicit operator actions; API startup does not apply migrations. For a new, empty database, install the EF CLI if needed and apply the checked-in migrations from the workspace root:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef database update --project CafeFlow.Database\CafeFlow.Database.csproj --startup-project CafeFlow.Api\CafeFlow.Api.csproj
```

The migration history preserves the original `InitialCreate` migration and adds the rest of the current model in `AddRemainingSchema`. Back up any database before a schema operation. Existing databases initialized with `EnsureCreated` have no EF migration history; do not run `database update` against them. Their schema and data need a DBA-reviewed comparison and migration-history adoption plan before they can use future migrations. No migration is applied automatically at API startup.

## Verification Principle

For each user story, verify API authorization and business constraints with API tests, then verify the browser workflow where a browser client exists. SignalR notifications are not proof of persisted state; confirm final state through the API/database.
