# Task 1.3 Report

Status: DONE_WITH_CONCERNS

## RED
Docker Desktop engine was down; started `Docker Desktop.exe`, engine came up (server 28.0.1).
1. Tests written first -> `dotnet test backend\tests\Tindafy.IntegrationTests` -> CS0234 `Tindafy.Api.Persistence` does not exist (compile failure).
2. After entities/DbContext/health implemented but BEFORE migration: `Failed: 2, Passed: 2, Total: 4` (tenancy tests failed with Npgsql errors - tables missing).

## GREEN
After `dotnet ef migrations add InitialPhase1 --project backend\src\Tindafy.Api --output-dir Persistence\Migrations`:
- Integration: `Passed! Failed: 0, Passed: 4, Total: 4`
- Solution: Arch 1, Unit 3, Integration 4 - all passed.

## Implementation
- Entities, configurations, `AppDbContext` (filters `OrganizationId == CurrentOrganizationId`, so absent org returns no rows; SaveChanges stamps Added, rejects Modified/Deleted cross-tenant or with no tenant; Added without tenant requires explicit OrgId, for registration/seeding).
- `Features/Health/HealthEndpoints.cs` (`/api/health`, `/api/health/ready` via CanConnectAsync); Program wires Npgsql + AddIdentityCore.
- Tests: PostgresFixture (postgres:16-alpine), TindafyWebAppFactory (mutable ITenantContext, Migrate on host creation), HealthTests (4 tests incl. cross-tenant read/write). UnitTest1.cs in IntegrationTests deleted.

## Concerns
- Pinned SDK is 10.0.100-preview.5; its shared framework lacks Identity 10.0.2 types (IdentityUserPasskey, IUserPasskeyStore). Added explicit PackageReferences Microsoft.Extensions.Identity.Core/Stores 10.0.2 (NoWarn NU1510) in Api csproj. Also updated global dotnet-ef 9.0.7 -> 10.0.2.
- Identity stores (AppUser) are tenant-filtered, so Task 1.4 login must resolve users with IgnoreQueryFilters() before tenant is known.
- Testcontainers 4.17 parameterless PostgreSqlBuilder is obsolete; used image constructor.

## Fix round 1

**Changed**
- `AppDbContext`: query filter now applied generically to every root entity assignable to `ITenantOwned` (loop over `builder.Model.GetEntityTypes()` + generic `ApplyTenantFilter<T>`).
- `AppDbContext`: removed the parameterless `SaveChangesAsync` override; now overrides `SaveChangesAsync(bool, CancellationToken)` (the overload EF runs) and `SaveChanges(bool)`, each calling `EnforceTenantRules` once. Parameterless wrappers delegate to these (no double enforcement).
- New `TenancyModelTests`: asserts every `ITenantOwned` entity has a query filter; asserts `SaveChangesAsync(true)` enforces tenant rules.
- Readiness `SELECT 1` minor skipped (out of scope).

**Commands**
- `dotnet test backend\tests\Tindafy.IntegrationTests`
- `dotnet test backend\Tindafy.sln`

**Output**
```
IntegrationTests: Passed! - Failed: 0, Passed: 6, Skipped: 0, Total: 6 - Tindafy.IntegrationTests.dll (net10.0)
Sln: Passed! - Failed: 0, Passed: 1, Total: 1 - Tindafy.ArchTests.dll
Sln: Passed! - Failed: 0, Passed: 3, Total: 3 - Tindafy.UnitTests.dll
Sln: Passed! - Failed: 0, Passed: 6, Total: 6 - Tindafy.IntegrationTests.dll
```
