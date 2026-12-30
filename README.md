# CafeFlow

CafeFlow is a dual-channel Cafe & Restaurant Management System supporting **Customer QR ordering** and **Waiter-assisted ordering** through a single unified backend engine.

---

## Key Features

- **Dual-Channel Ordering**: Customers scan table QR codes (2-hour revocable, SHA-256 hashed tokens) while waiters manage tables and orders through the same API.
- **Role-Based Access Control (JWT)**: Dedicated permissions and views for `Owner`, `Manager`, `Waiter`, `Kitchen`, and `Cashier`.
- **Real-Time Updates (SignalR)**: Live notifications via `/notificationHub` for table status changes, new orders, ready items, bill requests, and menu updates.
- **Kitchen Ticket Management**: View active order tickets by station and mark items ready.
- **Menu Management**: Owners and managers can update prices, descriptions, preparation times, and availability in real time.
- **Billing, Payments & Reports**: Consolidated session invoicing (5% tax), payment recording (`Cash`, `UPI`, `Card`, `Split`), session closing (automatically releases table and revokes QR tokens), and daily sales reporting.
- **Auto-Seeded Demo Data**: First startup seeds a demo restaurant, 6 tables, staff accounts, and menu items (including Indian favorites).

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| **Frontend** | Angular 17, `@microsoft/signalr`, `qrcode` |
| **Reverse Proxy** | Nginx (`nginx:stable-alpine`) — serves static build & proxies `/api/` and `/notificationHub` |
| **Backend API** | ASP.NET Core (`.NET 10`), JWT Bearer Auth, SignalR, Swagger/OpenAPI |
| **Database** | SQL Server 2022 (Docker) / EF Core 10 (InMemory option for local dev) |
| **Testing** | xUnit (`CafeFlow.Api.Tests`), Playwright (`CafeFlow.Frontend/e2e`) |
| **Containers** | Docker & Docker Compose v2+ |

---

## Architecture

```text
Browser
   │
   ▼
cafeflow-frontend (Nginx :80, host :4200)
   ├── /                 ──► Angular production static files
   ├── /api/             ──► http://cafeflow-api:8080
   └── /notificationHub  ──► http://cafeflow-api:8080 (WebSocket / SSE / Long Polling)
                                    │
                                    ▼
                        cafeflow-api (.NET 10 :8080)
                                    │
                                    ▼
                         mssql (SQL Server 2022 :1433)
                          [volume: mssql-data]
```

Nginx serves the frontend and proxies API/SignalR traffic on the same origin, avoiding browser CORS issues in Docker deployments.

---

## Project Structure

```text
.
├── CafeFlow.Api/              # ASP.NET Core Web API, controllers, SignalR hub, Dockerfile
├── CafeFlow.Database/         # EF Core DbContext, entities, database configuration
├── CafeFlow.Frontend/         # Angular 17 UI, Dockerfile, nginx.conf, Playwright E2E tests
├── CafeFlow.Api.Tests/        # xUnit integration smoke tests
├── CafeFlow.Specs/            # Product vision, specs, API contracts, task breakdown
├── CafeFlow.Backend/          # Legacy placeholder project (.csproj only)
├── spec-kit/                  # Bundled Spec Kit toolkit (not part of app runtime)
├── .dockerignore              # Root build context exclusions for CafeFlow.Api
├── .env.example               # Environment variable template for Docker Compose
└── docker-compose.yml         # Multi-container Docker Compose configuration
```

---

## Docker Deployment

### 1. Prerequisites

- **Docker Engine** and **Docker Compose v2+**
- **Memory**: Minimum **4 GB RAM** recommended (Angular production build, .NET publish, and SQL Server 2022 run together). On a 2 GB host, add 2–4 GB swap or build images sequentially.

### 2. Clone the Repository

```bash
git clone <your-repo-url>
cd <repo-directory>
```

### 3. Configure Environment Variables

Copy `.env.example` to `.env` and set strong values before starting Compose.

**Linux / macOS:**
```bash
cp .env.example .env
```

**Windows (PowerShell):**
```powershell
Copy-Item .env.example .env
```

Edit `.env`:

| Variable | Required | Description |
|----------|----------|-------------|
| `MSSQL_SA_PASSWORD` | Yes | SQL Server `sa` password (min 8 chars: uppercase, lowercase, digit, symbol) |
| `JWT_KEY` | Yes | Secret key for signing JWT tokens (at least **32 characters**) |
| `ALLOWED_ORIGINS_FRONTEND` | No | Default: `http://localhost:4200` (comma-separated origins supported) |
| `ALLOWED_ORIGINS_QR` | No | Default: `http://localhost:4200` |
| `ALLOWED_ORIGINS_LOCAL` | No | Default: `http://127.0.0.1:4200` (set empty `ALLOWED_ORIGINS_LOCAL=` in production) |

> Docker Compose fails fast if `MSSQL_SA_PASSWORD` or `JWT_KEY` is missing. Never commit `.env` to Git (it is already listed in `.gitignore`).

### 4. Validate, Build, and Start

```bash
docker compose config
docker compose up --build -d
```

**On low-RAM hosts**, build services one at a time to reduce peak memory usage:

```bash
docker compose build cafeflow-api
docker compose build cafeflow-frontend
docker compose up -d
```

### 5. Verify Deployment

```bash
docker compose ps
curl http://localhost:8080/api/health
```

Expected status:
- `cafeflow-mssql` → `healthy`
- `cafeflow-api` → `healthy` (returns `{"status":"healthy",...}`)
- `cafeflow-frontend` → `Up` (starts automatically after `cafeflow-api` is healthy)

### 6. Access URLs

| Service | URL |
|---------|-----|
| **Web Application** | `http://localhost:4200` (or `http://<server-ip>:4200`) |
| **API Health Check** | `http://localhost:8080/api/health` |
| **Swagger UI** | `http://localhost:8080/swagger` |
| **SQL Server** | `localhost:1433` |

### 7. Common Docker Operations

```bash
# Follow API logs
docker compose logs -f cafeflow-api

# Follow all service logs
docker compose logs -f

# Rebuild and restart after code changes
docker compose up --build -d

# Stop containers (preserves SQL Server data volume)
docker compose down

# Stop containers and DELETE SQL Server data volume (destructive)
docker compose down -v
```

### 8. Production Deployment Notes

- **Firewall / Ports**: On a cloud VM/VPS, keep ports `1433` (SQL Server) and `8080` (API) closed publicly; expose only `80`/`443` through a reverse proxy.
- **HTTPS / TLS**: Place Nginx + Certbot, Caddy, or Traefik in front of `cafeflow-frontend` (and ensure WebSocket `Upgrade` headers are forwarded for `/notificationHub`).
- **Port 80 Direct Access**: If not using an outer reverse proxy, change `cafeflow-frontend` ports in `docker-compose.yml` from `"4200:80"` to `"80:80"`.
- **CORS**: Same-origin requests through Nginx do not require CORS. For external cross-origin clients, set `ALLOWED_ORIGINS_*` in `.env` (wildcard `*` is rejected when credentials are enabled).
- **Database & Scaling Caveats**:
  - Startup uses `EnsureCreatedAsync()` rather than EF Core migrations.
  - Order/Invoice/Payment numbering (`CafeFlowSequences`) uses in-memory counters that reset when the API restarts.
  - Run a **single** `cafeflow-api` replica (no SignalR Redis backplane is configured).
- **Security**: Restrict or disable Swagger UI for public production deployments, change/remove seeded demo accounts, and manage secrets via a secret manager where available.

---

## Demo Accounts

Seeded automatically on first startup (for demo/testing only — do not keep in production):

| Role | Email | Password |
|------|-------|----------|
| Owner | `owner@cafeflow.local` | `CafeFlow123!` |
| Waiter | `waiter@cafeflow.local` | `CafeFlow123!` |
| Kitchen | `kitchen@cafeflow.local` | `CafeFlow123!` |
| Cashier | `cashier@cafeflow.local` | `CafeFlow123!` |

---

## Local Development (Without Docker)

By default, `CafeFlow.Api/appsettings.json` sets `UseInMemoryDatabase: true`.

1. **Start the API** (`http://localhost:5173`):
   ```powershell
   $env:Jwt__Key = "local-dev-secret-key-at-least-32-characters-long"
   dotnet run --project CafeFlow.Api --launch-profile CafeFlow.Api
   ```
2. **Start the Frontend** (`http://localhost:4200`):
   ```powershell
   cd CafeFlow.Frontend
   npm install
   npm start
   ```
3. **Run Tests**:
   ```powershell
   # Backend integration tests
   dotnet test CafeFlow.Api.Tests/CafeFlow.Api.Tests.csproj

   # Frontend E2E tests (Playwright)
   cd CafeFlow.Frontend
   npm run e2e
   ```

---