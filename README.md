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

### Running the migration against Neon

Use this for the hosted Neon database instead of local Docker Postgres. The steps are the same as above; only the connection string and a few precautions change.

1. In the Neon console, create a project and a database named `tindafy`. Copy the **direct** connection string, not the `-pooler` host. The migrator holds one long transaction and streams large `COPY` data, which the pooled endpoint isn't suited for.

2. Convert the Neon URI to the Npgsql format used by the API and the migrator. Replace the placeholders with the values from the Neon console:

   ```text
   Host=<endpoint>.<region>.aws.neon.tech;Database=tindafy;Username=<user>;Password=<password>;SSL Mode=Require;Command Timeout=0
   ```

   `Command Timeout=0` stops Npgsql from timing out during the long import.

3. Set the string for the current shell only, so it doesn't end up in a file or in your shell history:

   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=...;Database=tindafy;Username=...;Password=...;SSL Mode=Require;Command Timeout=0"
   ```

   This overrides the local connection string in this shell. Open a new shell to go back to local Postgres.

4. Apply EF Core migrations to Neon:

   ```powershell
   dotnet ef database update --project backend/src/Tindafy.Api --startup-project backend/src/Tindafy.Api
   ```

5. Check the size before importing everything. Run the first branch, then check the database size in the Neon SQL editor:

   ```sql
   SELECT pg_size_pretty(pg_database_size('tindafy'));
   ```

   Compare the result with the current storage limit on Neon's free tier. If the first branch already takes a large share, stop and decide whether to upgrade before importing the rest.

6. Run the migrator for each branch. Without `--pg`, it uses the `ConnectionStrings__DefaultConnection` value set in step 3:

   ```powershell
   # First branch: creates the organization
   dotnet run --project backend/tools/Tindafy.LegacyMigrator -- `
     --sql "C:\path\to\branch.sql" `
     --org-name "Your Store Name" --create-org `
     --branch-code MAIN --branch-name "Main Branch"

   # Later branches: use the organization ID printed by the first run
   dotnet run --project backend/tools/Tindafy.LegacyMigrator -- `
     --sql "C:\path\to\branch2.sql" `
     --org-id <guid-from-first-run> `
     --branch-code NORTH --branch-name "North Branch"
   ```

7. Verify the counts in the Neon SQL editor. For example:

   ```sql
   SELECT COUNT(*) FROM "Sales" WHERE "BranchId" = '<branch-guid>';
   ```

   Compare the numbers with the `MIGRATION COMPLETE` summary the tool prints.

If the connection drops or Neon's compute suspends during a run, the transaction rolls back and no partial data is written. Rerun the same command. Don't rerun a branch that already printed `MIGRATION COMPLETE` unless you know why; the `--force` flag bypasses the guard that blocks a second import.

## Tests

```powershell
dotnet test backend/Tindafy.sln
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
```

### Playwright E2E (390px + 1280px)

With Postgres up, migrations applied, and the API listening on `:5080`:

```powershell
npm --prefix frontend exec playwright install chromium   # once
npm --prefix frontend run test:e2e
```

Projects cover mobile `390×844` and desktop `1280×800`. The suite starts Next.js itself unless `PLAYWRIGHT_SKIP_WEBSERVER=1` (when `:3000` is already running).

### Agentic smoke (local)

With the frontend on `:3000`:

```powershell
powershell -File scripts/verify-agentic.ps1
```

After Vercel is live, record a public score with `npx is-agentic <host> --json` (see [`docs/DEPLOY.md`](docs/DEPLOY.md)).

### API container

```powershell
docker build -f backend/Dockerfile -t tindafy-api .
```

The image listens on `8080`, runs EF migrations when `Database__MigrateOnStartup=true` (default in the image), and seeds the demo org when `Demo__SeedOnStartup=true`. Point `ConnectionStrings__DefaultConnection` and `Cors__AllowedOrigins__0` at your Neon DB and Vercel origin.

## Free-tier production deploy

Step-by-step Neon → Render → Vercel → R2/Resend, cold-start expectations, and `is-agentic.com` scan: [`docs/DEPLOY.md`](docs/DEPLOY.md).

Set `TINDAFY_API_ORIGIN` on Vercel (Render API origin, no trailing slash) and `NEXT_PUBLIC_SITE_URL` to the public site URL. The workspace shows a non-blocking **Waking demo server…** banner when `/api` calls exceed ~2.5s.

## Docs for agents & contributors

- [`AGENTS.md`](AGENTS.md) — stack, vertical-slice rules, money/tenant/branch constraints
- [`docs/SPEC.md`](docs/SPEC.md) — product & technical specification
- [`docs/PLAN.md`](docs/PLAN.md) — phased implementation plan
- [`docs/DEPLOY.md`](docs/DEPLOY.md) — free-tier hosting runbook
- [`docs/QA-CHECKLIST.md`](docs/QA-CHECKLIST.md) — QA checklist
