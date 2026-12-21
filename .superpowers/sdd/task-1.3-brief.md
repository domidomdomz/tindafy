# Task 1.3: `AppDbContext`, Multi-Tenant Filters, Entities & Initial Migration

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

## Spec Constraints (binding)

- Default currency `PHP`.
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`); cross-tenant lookups return **404**, never `403`.
- `.NET 10` / `net10.0`, nullable enabled, warnings as errors.
- Errors use RFC 7807 `ProblemDetails` (already in Common).
- Health: `GET /api/health`, `GET /api/health/ready` (DB `SELECT 1`).
- Packages already referenced: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.2, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.0, Testcontainers.PostgreSql 4.17.0, Mvc.Testing 10.0.2.
- Connection string env pattern: `ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=tindafy;Username=tindafy;Password=Tindafy_Dev_2026`
- Paths are under `backend/src/Tindafy.Api/` unless noted as tests.
