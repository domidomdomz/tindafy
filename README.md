# Tindafy

Mobile-first, multi-tenant retail CRM + POS for small Philippine shops: multi-branch inventory, suppliers/purchase orders, online + offline checkout, customers/loyalty, and sales reports.

**Positioning:** Operational POS + inventory + retail CRM — **not** a licensed pharmacy system and **not** BIR-certified OR/SI invoicing. Free-tier hosts that sleep are fine for portfolio demos and trials; a paying shop’s live POS should plan for an always-warm API tier.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`10.0.x`)
- [Node.js](https://nodejs.org/) `>= 22` and npm `10+`
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (PostgreSQL 16 + Mailpit)
- `dotnet-ef` tool (once): `dotnet tool install --global dotnet-ef --version 10.0.2`

## Local setup

From the repo root:

```powershell
Copy-Item .env.example .env
docker compose up -d
```

Wait until Postgres is healthy (`docker compose ps`). Mailpit UI is at http://localhost:8025.

Point the API at local Postgres (JWT defaults already live in `appsettings.json`; override via env when needed):

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=tindafy;Username=tindafy;Password=Tindafy_Dev_2026"
```

Apply EF Core migrations (same shell / env):

```powershell
dotnet ef database update --project backend/src/Tindafy.Api --startup-project backend/src/Tindafy.Api
```

### Run the API (`:5080`)

```powershell
dotnet run --project backend/src/Tindafy.Api --launch-profile http
```

- Health: http://localhost:5080/api/health
- Ready (DB): http://localhost:5080/api/health/ready

### Run the frontend (`:3000`)

In a second terminal:

```powershell
npm --prefix frontend install
npm --prefix frontend run dev
```

Open http://localhost:3000. In development, Next.js rewrites `/api/*` to `http://localhost:5080` so auth cookies stay first-party.

| Service   | URL                         |
| --------- | --------------------------- |
| Frontend  | http://localhost:3000       |
| API       | http://localhost:5080       |
| Postgres  | `localhost:5432`            |
| Mailpit   | http://localhost:8025       |

Register an org at `/register`, then use the workspace shell (login, settings, branch switcher).

## Tests

```powershell
dotnet test backend/Tindafy.sln
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
```

## Docs for agents & contributors

- [`AGENTS.md`](AGENTS.md) — stack, vertical-slice rules, money/tenant/branch constraints
- [`docs/SPEC.md`](docs/SPEC.md) — product & technical specification
- [`docs/PLAN.md`](docs/PLAN.md) — phased implementation plan
- [`docs/QA-CHECKLIST.md`](docs/QA-CHECKLIST.md) — QA checklist
