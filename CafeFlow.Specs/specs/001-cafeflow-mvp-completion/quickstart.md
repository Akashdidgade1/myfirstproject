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

## Verification Principle

For each user story, verify API authorization and business constraints with API tests, then verify the browser workflow where a browser client exists. SignalR notifications are not proof of persisted state; confirm final state through the API/database.
