# Task 1.1 Brief (extracted from docs/PLAN.md)

## Global Constraints (binding)

## Global Constraints

- `.NET 10 SDK` (`10.0.x`), `net10.0`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in `backend/Directory.Build.props`.
- Classic solution file at `backend/Tindafy.sln` (`dotnet new sln --format sln`).
- Node.js `>= 22.0.0`, npm `10+`, Docker Desktop for local Postgres 16 + Mailpit.
- Money: C# `decimal`, PostgreSQL `numeric(19,4)`. Quantities: `numeric(14,3)`. Timestamps: UTC `timestamptz`. Primary keys: `uuid`. Never use `float`/`double` for money or qty.
- Display money rounds with `MidpointRounding.AwayFromZero` to 2 decimal places; store with full `numeric(19,4)`.
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`) with EF Global Query Filter and `SaveChangesAsync` tenant stamping/guard. Cross-tenant access returns **404**, never `403`.
- Branch-scoped mutations require an active `BranchId` the user is assigned to. Stock and sales are per branch.
- Default currency `PHP`. Operational receipts only — not BIR OR/SI. No Rx / controlled-substance workflows.
- Offline v1 = checkout only. Sync is idempotent by client `SaleId`. Server on-hand at accept time is source of truth.
- Errors follow RFC 7807 `ProblemDetails`: `400`, `401`, `403`, `404`, `409`, `422`.
- Auth uses `HttpOnly`, `SameSite=Lax`, `Secure` (prod) JWT access + rotating refresh cookies; Next proxies `/api/*` so cookies stay first-party.
- Production email uses HTTPS REST (Resend) behind `IEmailSender`. Demo orgs route to `DemoEmailMessages`.
- Never write uploads to local disk in production; use `IFileStorage` (local in dev, R2 in prod).
- Local URLs: API `http://localhost:5080`, Next `http://localhost:3000`, Postgres `localhost:5432`, Mailpit UI `http://localhost:8025`.
- Every task must pass `dotnet test backend/Tindafy.sln` (and frontend typecheck/lint/test once scaffolded) before Conventional Commits (`feat:`, `test:`, `chore:`, `docs:`, `fix:`).
- Positioning copy: *not a licensed pharmacy system; not BIR-certified invoicing.*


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

