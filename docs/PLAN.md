# Tindafy Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Tick a step only after its verification passes.

**Goal:** Build **Tindafy**, a mobile-first, multi-tenant Philippines-first retail CRM + POS (multi-branch inventory with lots/FEFO expiry, suppliers + purchase-order goods receipt, online + offline checkout sync, customers/loyalty/tasks, sales reports, resettable pharmacy-flavored demo) with a high `is-agentic.com` score on $0 free-tier infrastructure.

**Architecture:** Modular monolith with vertical slices on `.NET 10 LTS` (ASP.NET Core Minimal APIs, EF Core 10 + Npgsql on PostgreSQL 16, pure `Domain/Pos/` core, `OrganizationId` global query filters, branch-scoped stock/sales, `NetArchTest` slice guardrails). Mobile-first Next.js App Router frontend with prerendered public showcase on Vercel, `middleware.ts` for `Accept: text/markdown` and true HTTP 404s, and `/api/*` rewrite proxy to Koyeb for first-party `HttpOnly` cookies. Offline checkout uses a PWA-cached catalog/stock snapshot + IndexedDB sale queue synced via idempotent `POST /api/sales/sync`.

**Tech Stack:** `.NET 10 SDK` (`net10.0`), ASP.NET Core Minimal APIs, EF Core 10 + Npgsql, ASP.NET Core Identity + JWT Cookies, FluentValidation, Serilog, xUnit, Testcontainers (`PostgreSql`), NetArchTest; Next.js (App Router), TypeScript, Tailwind CSS, `openapi-typescript`, Vitest, Playwright; Docker Compose (PostgreSQL 16 + Mailpit); Vercel, Koyeb/Cloud Run/Render, Neon, Cloudflare R2, Resend, Sentry (optional).

Spec: [`docs/SPEC.md`](SPEC.md)

## Phase Map

| Phase | Outcome | Cursor Plan | Task Granularity |
| :--- | :--- | :--- | :--- |
| 1. Foundation, Tenancy, Auth, Org/Branches & Next shell | Runnable repo, Docker Postgres 16 + Mailpit, `.NET 10` API skeleton, tenant isolation, Cookie JWT, register-org, org/branch settings, Next.js mobile shell | [phase_1_foundation_tenancy_auth_org.plan.md](../.cursor/plans/phase_1_foundation_tenancy_auth_org.plan.md) | Full bite-sized steps with code (below) |
| 2. Catalog, Inventory & Purchasing | Products/variants, suppliers, POs + goods receipt, stock/lots, transfers, adjustments, low-stock & near-expiry | [phase_2_catalog_inventory.plan.md](../.cursor/plans/phase_2_catalog_inventory.plan.md) | Task-level; expand to bite-sized steps before starting |
| 3. Online POS | Checkout, manual payments, operational receipts, void | [phase_3_online_pos.plan.md](../.cursor/plans/phase_3_online_pos.plan.md) | Task-level; expand before starting |
| 4. Offline Checkout Sync | PWA cache, IndexedDB queue, sync API, accept/reject UX | [phase_4_offline_checkout_sync.plan.md](../.cursor/plans/phase_4_offline_checkout_sync.plan.md) | Task-level; expand before starting |
| 5. Retail CRM, Reports & Audit | Customers, loyalty, tasks, dashboards/reports, audit log | [phase_5_crm_reports_audit.plan.md](../.cursor/plans/phase_5_crm_reports_audit.plan.md) | Task-level; expand before starting |
| 6. Demo, Agentic Showcase, E2E & Deploy | Demo sandbox, public pages, middleware, Playwright, CI, free-tier deploy | [phase_6_demo_agentic_e2e_deploy.plan.md](../.cursor/plans/phase_6_demo_agentic_e2e_deploy.plan.md) | Task-level; expand before starting |

Phases 2–6 build on types and patterns from Phase 1. Expand each later phase into bite-sized TDD steps right before executing so snippets match the codebase.

## Global Constraints

- `.NET 10 SDK` (`10.0.x`), `net10.0`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in `backend/Directory.Build.props`.
- Classic solution file at `backend/Tindafy.sln` (`dotnet new sln --format sln`).
- Node.js `>= 22.0.0`, npm `10+`, Docker Desktop for local Postgres 16 + Mailpit.
- Money: C# `decimal`, PostgreSQL `numeric(19,4)`. Quantities: `numeric(14,3)`. Timestamps: UTC `timestamptz`. Primary keys: `uuid`. Never use `float`/`double` for money or qty.
- Display money rounds with `MidpointRounding.AwayFromZero` to 2 decimal places; store with full `numeric(19,4)`.
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`) with EF Global Query Filter and `SaveChangesAsync` tenant stamping/guard. Cross-tenant access returns **404**, never `403`.
- Branch-scoped mutations require an active `BranchId` the user is assigned to. Stock and sales are per branch.
- Default currency `PHP`. Operational receipts only — not BIR OR/SI. No Rx / controlled-substance workflows.
- Offline v1 = checkout only (no PO/purchasing offline). Sync is idempotent by client `SaleId`. Server on-hand at accept time is source of truth.
- Inbound stock primary path: Supplier → Purchase Order → Goods Receipt (`PoReceive`). `Adjust` is for corrections only. No over-receive; cancel only if zero received.
- Errors follow RFC 7807 `ProblemDetails`: `400`, `401`, `403`, `404`, `409`, `422`.
- Auth uses `HttpOnly`, `SameSite=Lax`, `Secure` (prod) JWT access + rotating refresh cookies; Next proxies `/api/*` so cookies stay first-party.
- Production email uses HTTPS REST (Resend) behind `IEmailSender`. Demo orgs route to `DemoEmailMessages`.
- Never write uploads to local disk in production; use `IFileStorage` (local in dev, R2 in prod).
- Local URLs: API `http://localhost:5080`, Next `http://localhost:3000`, Postgres `localhost:5432`, Mailpit UI `http://localhost:8025`.
- Every task must pass `dotnet test backend/Tindafy.sln` (and frontend typecheck/lint/test once scaffolded) before Conventional Commits (`feat:`, `test:`, `chore:`, `docs:`, `fix:`).
- Positioning copy: *not a licensed pharmacy system; not BIR-certified invoicing.*

---

# Phase 1: Foundation, Tenancy, Auth, Org/Branches & Next Shell

## Phase 1 File Structure

```text
tindafy/
  .gitignore
  .env.example
  docker-compose.yml
  README.md
  AGENTS.md
  backend/
    Directory.Build.props
    Tindafy.sln
    src/Tindafy.Api/
      Tindafy.Api.csproj
      Program.cs
      appsettings.json
      appsettings.Development.json
      Common/
        Tenancy/ITenantOwned.cs
        Tenancy/ITenantContext.cs
        Tenancy/HttpTenantContext.cs
        Time/IClock.cs
        Time/SystemClock.cs
        Errors/DomainError.cs
        Errors/Result.cs
        Errors/ProblemDetailsExtensions.cs
        Auth/AuthPolicies.cs
      Persistence/
        AppDbContext.cs
        Entities/Organization.cs
        Entities/Branch.cs
        Entities/AppUser.cs
        Entities/UserBranch.cs
        Entities/RefreshToken.cs
        Configurations/
        Migrations/
      Features/
        Health/HealthEndpoints.cs
        Auth/AuthEndpoints.cs
        Auth/AuthContracts.cs
        Auth/JwtTokenService.cs
        Auth/RegisterOrgValidator.cs
        Auth/LoginValidator.cs
        OrgSettings/OrgSettingsEndpoints.cs
        OrgSettings/OrgSettingsContracts.cs
        OrgSettings/UpdateOrgSettingsValidator.cs
        OrgSettings/BranchEndpoints.cs
    tests/
      Tindafy.UnitTests/
      Tindafy.IntegrationTests/
        Infrastructure/PostgresFixture.cs
        Infrastructure/TindafyWebAppFactory.cs
        Features/HealthTests.cs
        Features/AuthTests.cs
        Features/OrgSettingsTests.cs
      Tindafy.ArchTests/
        SliceBoundaryTests.cs
  frontend/
    package.json
    next.config.ts
    middleware.ts          # stub ok in Phase 1; full agentic behavior in Phase 6
    vercel.json
    src/ or app/           # Next.js App Router layout
```

---

### Task 1.1: Repo Hygiene, Docker Compose & `.NET 10` Solution Skeleton

**Files:**
- Create: `.gitignore`, `.env.example`, `docker-compose.yml`, `backend/Directory.Build.props`, `backend/Tindafy.sln`, `backend/src/Tindafy.Api/`, `backend/tests/Tindafy.UnitTests/`, `backend/tests/Tindafy.IntegrationTests/`, `backend/tests/Tindafy.ArchTests/`

**Interfaces:**
- Consumes: nothing
- Produces: runnable PostgreSQL 16 + Mailpit containers, buildable `backend/Tindafy.sln` with `net10.0` + warnings-as-errors, and `GET /api/health`.

- [ ] **Step 1: Create `.gitignore`, `.env.example`, and `docker-compose.yml`**

Create `.gitignore`:
```gitignore
# .NET
bin/
obj/
*.user
*.suo
TestResults/

# Node / Next.js
node_modules/
frontend/.next/
frontend/out/
frontend/.vercel/

# Secrets & local uploads
.env
*.local
uploads/
```

Create `.env.example`:
```env
POSTGRES_DB=tindafy
POSTGRES_USER=tindafy
POSTGRES_PASSWORD=Tindafy_Dev_2026
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=tindafy;Username=tindafy;Password=Tindafy_Dev_2026
Jwt__Issuer=tindafy
Jwt__Audience=tindafy-web
Jwt__SigningKey=CHANGE_ME_DEV_ONLY_MIN_32_CHARS_LONG_KEY_123456
Cors__AllowedOrigins__0=http://localhost:3000
Storage__Driver=local
Storage__LocalPath=uploads
Email__Driver=smtp
Email__SmtpHost=localhost
Email__SmtpPort=1025
Email__FromAddress=noreply@tindafy.local
```

Create `docker-compose.yml`:
```yaml
services:
  postgres:
    image: postgres:16-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: ${POSTGRES_DB:-tindafy}
      POSTGRES_USER: ${POSTGRES_USER:-tindafy}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:-Tindafy_Dev_2026}
    ports:
      - "5432:5432"
    volumes:
      - tindafy_pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ${POSTGRES_USER:-tindafy} -d ${POSTGRES_DB:-tindafy}"]
      interval: 5s
      timeout: 5s
      retries: 10

  mailpit:
    image: axllent/mailpit:latest
    restart: unless-stopped
    ports:
      - "1025:1025"
      - "8025:8025"

volumes:
  tindafy_pgdata:
```

- [ ] **Step 2: Create `backend/Directory.Build.props` and scaffold the `.NET 10` solution and test projects**

Create `backend/Directory.Build.props`:
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest</AnalysisLevel>
  </PropertyGroup>
</Project>
```

Run from `C:\Users\Domz\source\repos\domidomdomz\tindafy`:
```powershell
New-Item -ItemType Directory -Path backend\src, backend\tests -Force | Out-Null
dotnet new sln -n Tindafy -o backend --format sln
dotnet new webapi -n Tindafy.Api -o backend\src\Tindafy.Api --use-minimal-apis --no-https
dotnet new xunit -n Tindafy.UnitTests -o backend\tests\Tindafy.UnitTests
dotnet new xunit -n Tindafy.IntegrationTests -o backend\tests\Tindafy.IntegrationTests
dotnet new xunit -n Tindafy.ArchTests -o backend\tests\Tindafy.ArchTests

dotnet sln backend\Tindafy.sln add backend\src\Tindafy.Api\Tindafy.Api.csproj
dotnet sln backend\Tindafy.sln add backend\tests\Tindafy.UnitTests\Tindafy.UnitTests.csproj
dotnet sln backend\Tindafy.sln add backend\tests\Tindafy.IntegrationTests\Tindafy.IntegrationTests.csproj
dotnet sln backend\Tindafy.sln add backend\tests\Tindafy.ArchTests\Tindafy.ArchTests.csproj

dotnet add backend\tests\Tindafy.UnitTests\Tindafy.UnitTests.csproj reference backend\src\Tindafy.Api\Tindafy.Api.csproj
dotnet add backend\tests\Tindafy.IntegrationTests\Tindafy.IntegrationTests.csproj reference backend\src\Tindafy.Api\Tindafy.Api.csproj
dotnet add backend\tests\Tindafy.ArchTests\Tindafy.ArchTests.csproj reference backend\src\Tindafy.Api\Tindafy.Api.csproj
```

- [ ] **Step 3: Install Phase 1 NuGet packages**

```powershell
dotnet add backend\src\Tindafy.Api package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add backend\src\Tindafy.Api package Microsoft.EntityFrameworkCore.Design
dotnet add backend\src\Tindafy.Api package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add backend\src\Tindafy.Api package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add backend\src\Tindafy.Api package FluentValidation.DependencyInjectionExtensions
dotnet add backend\src\Tindafy.Api package Serilog.AspNetCore

dotnet add backend\tests\Tindafy.IntegrationTests package Microsoft.AspNetCore.Mvc.Testing
dotnet add backend\tests\Tindafy.IntegrationTests package Testcontainers.PostgreSql
dotnet add backend\tests\Tindafy.ArchTests package NetArchTest.Rules
```

- [ ] **Step 4: Add `public partial class Program;`, implement `GET /api/health`, verify build & tests**

Replace default template noise with a minimal health endpoint returning `{ "status": "ok" }`. Keep `public partial class Program;` for WebApplicationFactory.

Run:
```powershell
docker compose up -d
dotnet test backend\Tindafy.sln
```
Expected: Postgres 16 + Mailpit healthy; solution builds with 0 warnings; default/xUnit tests pass.

- [ ] **Step 5: Commit**

```powershell
git add .gitignore .env.example docker-compose.yml backend
git commit -m "chore: scaffold Tindafy .NET 10 solution and Docker Postgres/Mailpit"
```

---

### Task 1.2: Common Abstractions (`ITenantContext`, `IClock`, `Result<T>`, RFC 7807)

**Files:**
- Create: `backend/src/Tindafy.Api/Common/Tenancy/{ITenantOwned,ITenantContext,HttpTenantContext}.cs`
- Create: `backend/src/Tindafy.Api/Common/Time/{IClock,SystemClock}.cs`
- Create: `backend/src/Tindafy.Api/Common/Errors/{DomainError,Result,ProblemDetailsExtensions}.cs`
- Create: `backend/src/Tindafy.Api/Common/Auth/AuthPolicies.cs`
- Test: `backend/tests/Tindafy.UnitTests/Common/ResultTests.cs`

**Interfaces:**
- Consumes: `IHttpContextAccessor`
- Produces: `ITenantOwned` (`Guid OrganizationId`), `ITenantContext` (`OrganizationId`, `UserId`, `Role`, `IsDemo`, `BranchId?`, `RequireOrganizationId()`, `RequireUserId()`, `RequireBranchId()`), `IClock`, `Result<T>`, `DomainError`, `ToHttpResult()`, role/policy constants.

- [ ] **Step 1: Write failing unit tests in `ResultTests.cs`**

```csharp
using Tindafy.Api.Common.Errors;

namespace Tindafy.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_holds_value_and_is_marked_successful()
    {
        var result = Result<int>.Success(42);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_holds_domain_error_with_expected_status_code()
    {
        var result = Result<int>.Failure(DomainError.Conflict("stock.insufficient", "Not enough stock."));
        Assert.False(result.IsSuccess);
        Assert.Equal(409, result.Error!.StatusCode);
        Assert.Equal("stock.insufficient", result.Error.Code);
    }
}
```

- [ ] **Step 2: Run unit tests to verify failure**

Run: `dotnet test backend\tests\Tindafy.UnitTests`  
Expected: FAIL (`DomainError` / `Result<T>` missing).

- [ ] **Step 3: Implement Common abstractions**

```csharp
namespace Tindafy.Api.Common.Tenancy;

public interface ITenantOwned
{
    Guid OrganizationId { get; set; }
}

public interface ITenantContext
{
    Guid? OrganizationId { get; }
    Guid? UserId { get; }
    string? Role { get; }
    bool IsDemo { get; }
    Guid? BranchId { get; }
    Guid RequireOrganizationId();
    Guid RequireUserId();
    Guid RequireBranchId();
}
```

```csharp
namespace Tindafy.Api.Common.Errors;

public sealed record DomainError(
    int StatusCode,
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static DomainError Validation(string message, IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(400, "validation_error", message, fieldErrors);

    public static DomainError Forbidden(string code, string message) => new(403, code, message);
    public static DomainError NotFound(string code, string message) => new(404, code, message);
    public static DomainError Conflict(string code, string message) => new(409, code, message);
    public static DomainError Unprocessable(string code, string message) => new(422, code, message);
}

public sealed class Result<T>
{
    private Result(T value) { IsSuccess = true; Value = value; }
    private Result(DomainError error) { IsSuccess = false; Error = error; }

    public bool IsSuccess { get; }
    public T? Value { get; }
    public DomainError? Error { get; }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(DomainError error) => new(error);
}
```

Implement `ProblemDetailsExtensions.ToHttpResult()` mapping to `Results.Problem(...)` with `extensions["code"]` and `extensions["errors"]`.  
Implement `AuthPolicies` constants: roles `Owner`, `Manager`, `Cashier`, `Inventory`; policies `OwnerOnly`, `ManagerAccess`, `PosAccess`, `InventoryAccess`, `CrmAccess`, `ReportsAccess`, `AnyMember`.  
Implement `HttpTenantContext` reading claims: `org_id`, `uid`, `role`, `is_demo`, `branch_id`.

- [ ] **Step 4: Run unit tests to verify pass**

Run: `dotnet test backend\Tindafy.sln`  
Expected: PASS.

- [ ] **Step 5: Commit**

```powershell
git add backend\src\Tindafy.Api\Common backend\tests\Tindafy.UnitTests\Common
git commit -m "feat: add tenancy, clock, auth policies, and RFC 7807 Result abstractions"
```

---

### Task 1.3: `AppDbContext`, Multi-Tenant Filters, Entities & Initial Migration

**Files:**
- Create: `Persistence/Entities/{Organization,Branch,AppUser,UserBranch,RefreshToken}.cs`
- Create: `Persistence/Configurations/*`, `Persistence/AppDbContext.cs`
- Create: `Features/Health/HealthEndpoints.cs`
- Create: `tests/.../Infrastructure/{PostgresFixture,TindafyWebAppFactory}.cs`
- Test: `Features/HealthTests.cs`

**Interfaces:**
- Consumes: `ITenantContext`, `ITenantOwned`, `IClock`
- Produces: `AppDbContext` with global filters, SaveChanges tenant guards, `GET /api/health/ready`

- [ ] **Step 1: Write failing integration tests**

`HealthTests`: `GET /api/health` → `200 { status: "ok" }`; `GET /api/health/ready` → `200` against Testcontainers Postgres 16.  
Add a tenancy smoke test: querying `Branches` as Org B never returns Org A rows.

- [ ] **Step 2: Run integration tests — expect FAIL**

Run: `dotnet test backend\tests\Tindafy.IntegrationTests`

- [ ] **Step 3: Implement entities + `AppDbContext`**

`Organization` fields (minimum): `Id`, `Name`, `CurrencyCode` default `"PHP"`, `TaxLabel`, `TaxPercent`, `AccentColorHex`, `LowStockDefaultThreshold`, `ExpiryWarnWithinDays`, `LoyaltyEnabled`, `AllowCashierSameDayVoid` default `false`, `IsDemo`, receipt header/footer, timestamps.  
`Branch`: `OrganizationId`, `Name`, `Code`, `IsActive`.  
`AppUser`: Identity user with `OrganizationId`, `Role`, `IsActive`.  
`UserBranch`: `UserId`, `BranchId`, `OrganizationId`.  
`RefreshToken`: hashed token, family, expiry, revoked flag.

`AppDbContext` rules:
- Inherits `IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`.
- Apply all `IEntityTypeConfiguration<>`.
- Global query filter on all `ITenantOwned`: `e.OrganizationId == _tenantContext.OrganizationId` when org present.
- `SaveChangesAsync` stamps `OrganizationId` on Added; rejects Modified/Deleted with mismatched org.

- [ ] **Step 4: Migration + full test suite**

```powershell
dotnet ef migrations add InitialPhase1 --project backend\src\Tindafy.Api --output-dir Persistence\Migrations
dotnet test backend\Tindafy.sln
```
Expected: PASS against Testcontainers.

- [ ] **Step 5: Commit**

```powershell
git add backend\src\Tindafy.Api\Persistence backend\src\Tindafy.Api\Features\Health backend\src\Tindafy.Api\Program.cs backend\tests\Tindafy.IntegrationTests
git commit -m "feat: add AppDbContext with tenant filters, initial migration, and health endpoints"
```

---

### Task 1.4: Cookie JWT Auth & Self-Service Org Sign-Up (`Features/Auth`)

**Files:**
- Create: `Features/Auth/{AuthContracts,JwtTokenService,RegisterOrgValidator,LoginValidator,AuthEndpoints}.cs`
- Test: `Features/AuthTests.cs`

**Interfaces:**
- Produces:
  - `POST /api/auth/register-org` → org + default branch + Owner; sets `tindafy_access` & `tindafy_refresh` HttpOnly cookies
  - `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/auth/me`
  - `POST /api/auth/select-branch` (sets/refreshes access token with `branch_id` claim after membership check)

- [ ] **Step 1: Write failing Auth integration tests**
  - `RegisterOrg_creates_org_default_branch_and_sets_httponly_cookies`
  - `RegisterOrg_rejects_duplicate_email_with_409`
  - `Login_returns_401_for_invalid_password`
  - `Refresh_rotates_token_and_rejects_reused_token`
  - `SelectBranch_rejects_unassigned_branch_with_403_or_404`
  - `Me_returns_401_when_unauthenticated_and_200_when_authenticated`

- [ ] **Step 2: Run filtered tests — expect FAIL**

Run: `dotnet test backend\tests\Tindafy.IntegrationTests --filter AuthTests`

- [ ] **Step 3: Implement Auth feature**

JWT cookie extraction via `OnMessageReceived`; CSRF origin middleware; rate limits on login/register.  
Claims include `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`.  
Register seeds currency `PHP` and one default branch named `Main`.

- [ ] **Step 4: `dotnet test backend\Tindafy.sln` — expect PASS**

- [ ] **Step 5: Commit**

```powershell
git commit -m "feat: add cookie JWT auth, refresh rotation, org registration, and branch select"
```

---

### Task 1.5: Org Settings, Branches & User Management (`Features/OrgSettings`)

**Files:**
- Create: `Features/OrgSettings/{OrgSettingsContracts,UpdateOrgSettingsValidator,OrgSettingsEndpoints,BranchEndpoints}.cs`
- Test: `Features/OrgSettingsTests.cs`

**Interfaces:**
- `GET/PUT /api/org/settings` (`AnyMember` / `OwnerOnly`)
- `GET/POST/PUT /api/org/branches` (Owner writes; members list assigned/all per role)
- `GET/POST/PATCH /api/org/users` (`OwnerOnly`; block mutating demo accounts when `IsDemo`)

- [ ] **Step 1: Failing integration tests** — branding update, non-owner `403`, cross-tenant branch `404`, create Manager user + login, assign user to branch

- [ ] **Step 2: Run — expect FAIL**

- [ ] **Step 3: Implement endpoints + validators**

- [ ] **Step 4: Full backend tests PASS**

- [ ] **Step 5: Commit**

```powershell
git commit -m "feat: add org settings, branches, and user management"
```

---

### Task 1.6: Next.js Mobile-First App Shell, Auth Flows & Org Settings UI

**Files:**
- Create: `frontend/` via `create-next-app` (TypeScript, App Router, Tailwind, ESLint)
- Create: auth client (cookie-based `credentials: 'include'`), route guards, workspace shell (390px bottom tabs), login/register/org settings/branch switcher
- Create: `frontend/vercel.json` rewrite `/api/:path*` → backend (placeholder URL for local via `next.config` rewrites to `http://localhost:5080`)

**Interfaces:**
- Consumes: `/api/auth/*`, `/api/org/*`
- Produces: Mobile shell tabs **Dashboard**, **POS**, **Stock**, **Customers**, **More**; desktop sidebar; login & register-org; settings with accent color preview

- [ ] **Step 1: Scaffold Next.js app**

```powershell
npx create-next-app@latest frontend --typescript --tailwind --eslint --app --src-dir --import-alias "@/*" --turbopack --yes
```

Configure rewrites so `/api/*` proxies to `http://localhost:5080` in development.

- [ ] **Step 2: Auth helpers + unit tests (Vitest)** — parse RFC 7807 errors; session `me` loader

- [ ] **Step 3: Build shell, login, register, settings, branch switcher pages under `app/(workspace)/app/**` and public auth routes

- [ ] **Step 4: Verify**

```powershell
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
```
Expected: PASS; 390px layout usable.

- [ ] **Step 5: Commit**

```powershell
git commit -m "feat: scaffold Next.js mobile-first workspace, auth flows, and org settings UI"
```

---

### Task 1.7: `README.md` + `AGENTS.md`

**Files:**
- Create: `README.md`, `AGENTS.md`

- [ ] **Step 1: Write local setup README** (prereqs, docker compose, ef migrations, run API `:5080`, run Next `:3000`, test commands) and `AGENTS.md` (stack, slice rules, money/tenant/branch constraints, positioning disclaimer)

- [ ] **Step 2: Verify commands from a clean shell**

- [ ] **Step 3: Commit**

```powershell
git commit -m "docs: add README and AGENTS guide for Tindafy"
```

---

# Phase 2: Catalog, Inventory & Purchasing *(Expand before executing)*

- **Task 2.1 — Products & Variants (`Features/Products`):** CRUD, SKU/barcode search, `TrackStock` / `TrackExpiry`, prices/cost, cross-tenant `404` tests.
- **Task 2.2 — Stock Items, Adjustments & Movements (`Features/Inventory`):** Per-branch `StockItem`, `Adjust` movements ledger, concurrency on stock rows; movement types include `PoReceive` (written by Purchasing).
- **Task 2.3 — Lots & FEFO (`Domain/Pos` + Inventory):** Lot entity, FEFO allocation pure functions TDD’d, near-expiry query by `ExpiryWarnWithinDays`.
- **Task 2.4 — Suppliers (`Features/Suppliers`):** Supplier master CRUD/search, soft-deactivate when referenced, cross-tenant `404` tests.
- **Task 2.5 — Purchase Orders (`Features/Purchasing` + `Domain/Pos`):** Draft PO with lines (`OrderedQty`, `UnitCost`); sequential `PO-YYYY-####`; `Draft` → `Ordered` (lock lines); cancel rules; `xmin` concurrency; unit tests for status transitions.
- **Task 2.6 — Goods Receipt against PO:** Partial/full receive; no over-receive (`422`); lot/expiry required when `TrackExpiry`; atomic stock/`PoReceive` movements; status `PartiallyReceived` / `Received`; optional `CloseShort`; optional product cost update via `UpdateProductCostOnReceive`.
- **Task 2.7 — Branch Transfers:** Transfer out/in atomic across two branches with lot support.
- **Task 2.8 — Mobile Catalog / Stock / Purchasing UI:** Product list/detail, suppliers, PO create/order/receive/close-short, adjust forms, low-stock & near-expiry & open-PO lists.

---

# Phase 3: Online POS *(Expand before executing)*

- **Task 3.1 — `Domain/Pos` sale/tax math (TDD):** Line totals, tax, payment sum validation, void reversal helpers.
- **Task 3.2 — Sales vertical slice:** Create completed sale with stock/lot decrement in one transaction; snapshot line fields.
- **Task 3.3 — Manual payments & operational receipt payload:** Cash/GCash/Card/BankTransfer/Other; receipt DTO for print/share.
- **Task 3.4 — Void rules:** Owner/Manager; optional same-day cashier void via `AllowCashierSameDayVoid`.
- **Task 3.5 — Mobile POS UI:** Cart, barcode/search, pay sheet, receipt screen.

---

# Phase 4: Offline Checkout Sync *(Expand before executing)*

- **Task 4.1 — Snapshot API:** Branch-scoped catalog + stock (+ lot summary) for PWA cache, with `snapshotVersion` / timestamp.
- **Task 4.2 — Sync endpoint:** `POST /api/sales/sync` idempotent by client `SaleId`; per-item accept/reject; `SaleSyncBatches` audit.
- **Task 4.3 — Conflict tests:** Insufficient stock, duplicate `SaleId`, unknown SKU, inactive branch.
- **Task 4.4 — Frontend offline queue:** IndexedDB + service worker/PWA; pending badge; retry/discard UX.
- **Task 4.5 — Integration E2E happy path offline→online** (Playwright with offline emulation can wait until Phase 6 if needed; unit/integration required here).

---

# Phase 5: Retail CRM, Reports & Audit *(Expand before executing)*

- **Task 5.1 — Customers:** CRUD + search; attach optional customer on sale.
- **Task 5.2 — Loyalty:** Simple earn/redeem ledger when `LoyaltyEnabled`.
- **Task 5.3 — Tasks:** Follow-up tasks linked to customers; non-medical copy.
- **Task 5.4 — Reports:** Dashboard KPIs; sales by day/week/month/custom; inventory low-stock/near-expiry; open POs by supplier/branch; branch rollup.
- **Task 5.5 — Audit log:** `IAuditWriter` on voids, stock adjusts, settings, user/branch changes; Owner-only UI.

---

# Phase 6: Demo, Agentic Showcase, E2E & Free-Tier Deploy *(Expand before executing)*

- **Task 6.1 — Demo org seeder + one-click role login + reset**
- **Task 6.2 — Prerendered public pages + `/developers`**
- **Task 6.3 — `middleware.ts` markdown negotiation, real 404s, `llms.txt`, api-catalog, openapi export**
- **Task 6.4 — Playwright E2E (390px + 1280px) core journeys including sync**
- **Task 6.5 — CI, Dockerfile, Neon/R2/Resend/Koyeb/Vercel deploy, `docs/QA-CHECKLIST.md`, `is-agentic.com` scan**

---

## Plan Self-Review

1. **Spec coverage:** Goals 1–7, out-of-scope seams, roles, tenancy/branches, catalog/inventory, suppliers/POs/goods receipt, online POS, offline sync, CRM, reports, agentic, free-tier, phases 1–6 each map to plan phases/tasks.
2. **Placeholders:** Phase 1 steps include concrete files, commands, and code. Phases 2–6 are intentionally task-level (LexBill pattern) and must be expanded before execution.
3. **Type consistency:** Tenant key is `OrganizationId` (not `FirmId`); cookies `tindafy_access` / `tindafy_refresh`; frontend port `3000`; roles Owner/Manager/Cashier/Inventory.
