# Task 1.2: Common Abstractions (`ITenantContext`, `IClock`, `Result<T>`, RFC 7807)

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

Also implement:
- `IClock` / `SystemClock` under `Common/Time`
- Wire DI registrations if needed for abstractions that will be used soon (`IHttpContextAccessor`, `ITenantContext` → `HttpTenantContext`, `IClock` → `SystemClock`) — only if the plan/example implies it; prefer minimal scope matching the plan files list. Auth policy *registration* may wait for Task 1.4; this task needs the `AuthPolicies` constants class.

- [ ] **Step 4: Run unit tests to verify pass**

Run: `dotnet test backend\Tindafy.sln`  
Expected: PASS.

- [ ] **Step 5: Commit**

```powershell
git add backend\src\Tindafy.Api\Common backend\tests\Tindafy.UnitTests\Common
git commit -m "feat: add tenancy, clock, auth policies, and RFC 7807 Result abstractions"
```

## Spec constraints that bind this task
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`); cross-tenant lookups return **404**, never `403`.
- Errors use RFC 7807 `ProblemDetails`.
- `ITenantContext` derives `OrganizationId`, `UserId`, `Role`, `IsDemo`, and active `BranchId` strictly from verified JWT cookie claims — never from client headers/route params/body as authority.
- Claims include: `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`.
- Roles: Owner, Manager, Cashier, Inventory. Policies include `OwnerOnly` and the access policies listed above.
- `.NET 10`, `net10.0`, nullable enabled, warnings as errors.
- Default currency `PHP` (not needed in this task's code, but do not contradict).

## Verify
`dotnet test backend/tests/Tindafy.UnitTests` passes; then `dotnet test backend/Tindafy.sln` passes with 0 warnings.
