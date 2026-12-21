# Task 1.2 Report: Common Abstractions

## Summary

Implemented tenancy (`ITenantOwned`, `ITenantContext`, `HttpTenantContext`), time (`IClock`, `SystemClock`), error/result types (`DomainError`, `Result<T>`, `ProblemDetailsExtensions.ToHttpResult`), and `AuthPolicies` role/policy constants under `backend/src/Tindafy.Api/Common/`. Registered minimal DI in `Program.cs` for `IHttpContextAccessor`, `ITenantContext`, and `IClock`.

## TDD Evidence

### RED (Step 2)

Command: `dotnet test backend\tests\Tindafy.UnitTests`

```
C:\Users\Domz\source\repos\domidomdomz\tindafy\backend\tests\Tindafy.UnitTests\Common\ResultTests.cs(1,15): error CS0234: The type or namespace name 'Api' does not exist in the namespace 'Tindafy' (are you missing an assembly reference?)
```

Failure reason: `Tindafy.Api.Common.Errors` types not yet implemented (expected).

### GREEN (Step 4)

Command: `dotnet test backend\tests\Tindafy.UnitTests`

```
Passed!  - Failed: 0, Passed: 3, Skipped: 0, Total: 3
```

Command: `dotnet test backend\Tindafy.sln`

```
UnitTests: Passed 3/3
ArchTests: Passed 1/1
IntegrationTests: Passed 1/1
```

Build: 0 compiler warnings (nullable / warnings-as-errors satisfied).

## Files Created

| Path | Purpose |
|------|---------|
| `Common/Tenancy/ITenantOwned.cs` | `Guid OrganizationId` marker for tenant-owned entities |
| `Common/Tenancy/ITenantContext.cs` | Tenant/user/role/demo/branch accessors + `Require*` |
| `Common/Tenancy/HttpTenantContext.cs` | Reads JWT claims via `IHttpContextAccessor` |
| `Common/Time/IClock.cs` | Testable UTC clock abstraction |
| `Common/Time/SystemClock.cs` | `DateTimeOffset.UtcNow` implementation |
| `Common/Errors/DomainError.cs` | RFC 7807-oriented error record + factories |
| `Common/Errors/Result.cs` | `Result<T>` success/failure |
| `Common/Errors/ProblemDetailsExtensions.cs` | Maps to `Results.Problem` with `code` / `errors` extensions |
| `Common/Auth/AuthPolicies.cs` | Role and policy name constants |
| `tests/.../Common/ResultTests.cs` | TDD tests (verbatim from brief) |

## Files Modified

| Path | Change |
|------|--------|
| `Program.cs` | `AddHttpContextAccessor`, `ITenantContext` → `HttpTenantContext`, `IClock` → `SystemClock` |

## Design Notes

- **Claims:** `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`; invalid/missing GUIDs treated as null; `Require*` throws `InvalidOperationException` with claim name in message.
- **ProblemDetails:** `extensions["code"]` always set; `extensions["errors"]` included when `FieldErrors` is non-null.
- **AuthPolicies:** Policy constants match SPEC names; XML summaries document role membership for Task 1.4 wiring.
- **Out of scope:** `AddAuthorization` policy registration, `AppDbContext`, auth endpoints (later tasks).

## Self-Review

- [x] Matches brief signatures and `ResultTests` expectations
- [x] No scope creep beyond Common + minimal DI
- [x] Nullable/reference types compile with warnings as errors
- [ ] **Follow-up:** Unit tests for `HttpTenantContext` and `ToHttpResult` extension mapping (not required by brief; consider in Task 1.4+)

## Commit

`ba69d78` — `feat: add tenancy, clock, auth policies, and RFC 7807 Result abstractions`