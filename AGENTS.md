# AGENTS.md — Tindafy

Guidance for humans and coding agents working in this repo.

## Positioning (do not blur)

Tindafy is operational POS + inventory + retail CRM for small Philippine shops.

- **Not** a licensed pharmacy system (no Rx, controlled substances, or clinical workflows).
- **Not** BIR-certified OR/SI invoicing — v1 issues **operational receipts** only.
- Default currency is **PHP**.
- Free-tier cold starts are acceptable for demos/trials; call out always-warm hosting for live POS.

## Stack

| Layer | Choice |
| ----- | ------ |
| API | `.NET 10` (`net10.0`), ASP.NET Core Minimal APIs, EF Core 10 + Npgsql |
| DB | PostgreSQL 16 |
| Auth | ASP.NET Identity + JWT in `HttpOnly` cookies (`tindafy_access` / `tindafy_refresh`), `SameSite=Lax`, `Secure` in production |
| Frontend | Next.js App Router, TypeScript, Tailwind; `/api/*` same-origin proxy to the API |
| Local deps | Docker Compose: Postgres `5432`, Mailpit `1025` / UI `8025` |
| Ports | API `http://localhost:5080`, Next `http://localhost:3000` |

Build props (`backend/Directory.Build.props`): nullable enabled, warnings as errors.

## Vertical slices

- New features live under `backend/src/Tindafy.Api/Features/<Name>/` (endpoints, validators, handlers co-located).
- Pure sale/tax/stock/sync math belongs in `Domain/Pos/` — **zero** EF and **zero** ASP.NET references there.
- Shared cross-cutting code stays in `Common/` (tenancy, errors, time, auth policies, storage/email seams).
- Persistence entities/configurations/migrations live under `Persistence/`.
- Prefer ArchTests / NetArchTest to keep slice boundaries honest as the codebase grows.
- Frontend workspace UI under `frontend/app/(workspace)/`; public marketing/auth routes stay separate. See also `frontend/AGENTS.md` for Next.js version-specific rules.

## Money, tenancy & branches

- Money: C# `decimal`, PostgreSQL `numeric(19,4)`. Quantities: `numeric(14,3)`. Never `float`/`double` for money or qty.
- Display money with `MidpointRounding.AwayFromZero` to 2 decimal places; store full precision.
- Timestamps: UTC `timestamptz`. Primary keys: `uuid`.
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`) with EF global query filters and SaveChanges tenant guards.
- Cross-tenant lookups return **404**, never `403`.
- Branch-scoped mutations require an active `BranchId` the user is assigned to. Stock and sales are per branch.
- Roles: `Owner`, `Manager`, `Cashier`, `Inventory` with fixed policies in `Common/Auth`.

## Errors & auth

- Errors use RFC 7807 `ProblemDetails` (`400`, `401`, `403`, `404`, `409`, `422`).
- Prefer `Result<T>` / `DomainError` mapped via `ToHttpResult()` over ad-hoc status codes.
- Cookie JWT + Next `/api` proxy keeps cookies first-party; do not move auth to localStorage.
- Claims: `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`.

## Commands agents should use

```powershell
# Infra
Copy-Item .env.example .env   # if missing
docker compose up -d
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=tindafy;Username=tindafy;Password=Tindafy_Dev_2026"

dotnet ef database update --project backend/src/Tindafy.Api --startup-project backend/src/Tindafy.Api
dotnet run --project backend/src/Tindafy.Api --launch-profile http
npm --prefix frontend run dev

# Verify
dotnet test backend/Tindafy.sln
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
# E2E (API :5080 + Postgres required; starts Next unless PLAYWRIGHT_SKIP_WEBSERVER=1)
npm --prefix frontend run test:e2e
docker build -f backend/Dockerfile -t tindafy-api .
```

Use Conventional Commits (`feat:`, `fix:`, `test:`, `docs:`, `chore:`, `refactor:`). Spec and plan: `docs/SPEC.md`, `docs/PLAN.md`.
