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

## Migrating legacy POS data

`backend/tools/Tindafy.LegacyMigrator` imports a MySqlBackup.NET `.sql` dump from the old desktop POS into Tindafy. Run it once per branch against the same organization — products, users, and the legacy supplier are deduplicated across branches, while stock, sales, purchase orders, and adjustments stay branch-specific.

It reads the dump directly (no MySQL server needed) and writes everything in one PostgreSQL transaction, so a failure leaves the database unchanged. A branch that already has sales or purchase orders is refused unless `--force` is passed.

Apply migrations first (see above), then from the repo root:

```powershell
dotnet run --project backend/tools/Tindafy.LegacyMigrator -- `
  --sql "C:\path\to\branch.sql" `
  --org-name "Your Store Name" --create-org `
  --branch-code MAIN --branch-name "Main Branch"
```

On later branches, drop `--create-org` (or pass `--org-id <guid>` printed by the first run) and change the branch code and name:

```powershell
dotnet run --project backend/tools/Tindafy.LegacyMigrator -- `
  --sql "C:\path\to\branch2.sql" `
  --org-name "Your Store Name" `
  --branch-code NORTH --branch-name "North Branch"
```

| Flag | Required | Default | Purpose |
| --- | --- | --- | --- |
| `--sql` | yes | | Path to the `.sql` dump |
| `--branch-code` | yes | | Branch code, 1–20 characters; stored uppercase and unique per organization |
| `--branch-name` | | branch code | Display name for a newly created branch |
| `--org-id` | one of these | | Existing organization to import into |
| `--org-name` | one of these | | Match an organization by name, or name the one `--create-org` creates |
| `--create-org` | | off | Create the organization when `--org-name` does not match one |
| `--pg` | | `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `--tz` | | `Asia/Manila` | Time zone of the dump's naive datetimes, converted to UTC |
| `--lot-cutoff` | | today (PH time) | Purchase-order lines expiring on or after this date become lots |
| `--dry-run` | | off | Parse and report row counts without touching the database |
| `--force` | | off | Import even when the branch already has sales or purchase orders |

What carries over: products (category, unit of measure, minimum stock, notes), current stock, all sales with their lines and a cash payment, purchase orders with goods receipts, future-dated lots, inventory adjustments, and cashier accounts. Legacy password hashes are not portable, so migrated users cannot sign in until a password is set. The old POS had no supplier records, so every purchase order attaches to one shared "Legacy / Historical Supplier".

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
