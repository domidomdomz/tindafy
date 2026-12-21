# Review Package: Task 1.2
BASE: deb4b287035c8907433130e72f8cd63072a8f15d
HEAD: ba69d78e7f6b17079e8998e931f2e6661a640e1b

## Commits
ba69d78 feat: add tenancy, clock, auth policies, and RFC 7807 Result abstractions


## Diff stat
 .../src/Tindafy.Api/Common/Auth/AuthPolicies.cs    | 33 +++++++++++++++++++
 .../src/Tindafy.Api/Common/Errors/DomainError.cs   | 19 +++++++++++
 .../Common/Errors/ProblemDetailsExtensions.cs      | 29 +++++++++++++++++
 backend/src/Tindafy.Api/Common/Errors/Result.cs    | 26 +++++++++++++++
 .../Common/Tenancy/HttpTenantContext.cs            | 38 ++++++++++++++++++++++
 .../Tindafy.Api/Common/Tenancy/ITenantContext.cs   | 13 ++++++++
 .../src/Tindafy.Api/Common/Tenancy/ITenantOwned.cs |  6 ++++
 backend/src/Tindafy.Api/Common/Time/IClock.cs      |  6 ++++
 backend/src/Tindafy.Api/Common/Time/SystemClock.cs |  6 ++++
 backend/src/Tindafy.Api/Program.cs                 |  7 ++++
 .../tests/Tindafy.UnitTests/Common/ResultTests.cs  | 24 ++++++++++++++
 11 files changed, 207 insertions(+)


## Full diff
```diff
diff --git a/backend/src/Tindafy.Api/Common/Auth/AuthPolicies.cs b/backend/src/Tindafy.Api/Common/Auth/AuthPolicies.cs
new file mode 100644
index 0000000..cc83ad7
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Auth/AuthPolicies.cs
@@ -0,0 +1,33 @@
+namespace Tindafy.Api.Common.Auth;
+
+/// <summary>
+/// Role names and authorization policy names for ASP.NET Core <c>AddAuthorization</c> (wired in Task 1.4).
+/// </summary>
+public static class AuthPolicies
+{
+    public const string Owner = "Owner";
+    public const string Manager = "Manager";
+    public const string Cashier = "Cashier";
+    public const string Inventory = "Inventory";
+
+    /// <summary>Owner only.</summary>
+    public const string OwnerOnly = "OwnerOnly";
+
+    /// <summary>Owner, Manager.</summary>
+    public const string ManagerAccess = "ManagerAccess";
+
+    /// <summary>Owner, Manager, Cashier.</summary>
+    public const string PosAccess = "PosAccess";
+
+    /// <summary>Owner, Manager, Inventory.</summary>
+    public const string InventoryAccess = "InventoryAccess";
+
+    /// <summary>Owner, Manager, Cashier.</summary>
+    public const string CrmAccess = "CrmAccess";
+
+    /// <summary>Owner, Manager.</summary>
+    public const string ReportsAccess = "ReportsAccess";
+
+    /// <summary>Owner, Manager, Cashier, Inventory.</summary>
+    public const string AnyMember = "AnyMember";
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Errors/DomainError.cs b/backend/src/Tindafy.Api/Common/Errors/DomainError.cs
new file mode 100644
index 0000000..a2fe65b
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Errors/DomainError.cs
@@ -0,0 +1,19 @@
+namespace Tindafy.Api.Common.Errors;
+
+public sealed record DomainError(
+    int StatusCode,
+    string Code,
+    string Message,
+    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
+{
+    public static DomainError Validation(string message, IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
+        new(400, "validation_error", message, fieldErrors);
+
+    public static DomainError Forbidden(string code, string message) => new(403, code, message);
+
+    public static DomainError NotFound(string code, string message) => new(404, code, message);
+
+    public static DomainError Conflict(string code, string message) => new(409, code, message);
+
+    public static DomainError Unprocessable(string code, string message) => new(422, code, message);
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Errors/ProblemDetailsExtensions.cs b/backend/src/Tindafy.Api/Common/Errors/ProblemDetailsExtensions.cs
new file mode 100644
index 0000000..967c50d
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Errors/ProblemDetailsExtensions.cs
@@ -0,0 +1,29 @@
+namespace Tindafy.Api.Common.Errors;
+
+public static class ProblemDetailsExtensions
+{
+    public static IResult ToHttpResult(this DomainError error)
+    {
+        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
+
+        if (error.FieldErrors is not null)
+        {
+            extensions["errors"] = error.FieldErrors;
+        }
+
+        return Results.Problem(
+            detail: error.Message,
+            statusCode: error.StatusCode,
+            extensions: extensions);
+    }
+
+    public static IResult ToHttpResult<T>(this Result<T> result)
+    {
+        if (result.IsSuccess)
+        {
+            throw new InvalidOperationException("Cannot convert a successful result to an HTTP error response.");
+        }
+
+        return result.Error!.ToHttpResult();
+    }
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Errors/Result.cs b/backend/src/Tindafy.Api/Common/Errors/Result.cs
new file mode 100644
index 0000000..6738723
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Errors/Result.cs
@@ -0,0 +1,26 @@
+namespace Tindafy.Api.Common.Errors;
+
+public sealed class Result<T>
+{
+    private Result(T value)
+    {
+        IsSuccess = true;
+        Value = value;
+    }
+
+    private Result(DomainError error)
+    {
+        IsSuccess = false;
+        Error = error;
+    }
+
+    public bool IsSuccess { get; }
+
+    public T? Value { get; }
+
+    public DomainError? Error { get; }
+
+    public static Result<T> Success(T value) => new(value);
+
+    public static Result<T> Failure(DomainError error) => new(error);
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Tenancy/HttpTenantContext.cs b/backend/src/Tindafy.Api/Common/Tenancy/HttpTenantContext.cs
new file mode 100644
index 0000000..1e9209a
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Tenancy/HttpTenantContext.cs
@@ -0,0 +1,38 @@
+using System.Security.Claims;
+
+namespace Tindafy.Api.Common.Tenancy;
+
+public sealed class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
+{
+    public Guid? OrganizationId => GetGuidClaim("org_id");
+
+    public Guid? UserId => GetGuidClaim("uid");
+
+    public string? Role => GetClaimValue("role");
+
+    public bool IsDemo =>
+        bool.TryParse(GetClaimValue("is_demo"), out var isDemo) && isDemo;
+
+    public Guid? BranchId => GetGuidClaim("branch_id");
+
+    public Guid RequireOrganizationId() =>
+        OrganizationId
+        ?? throw new InvalidOperationException("Required claim 'org_id' is missing or invalid.");
+
+    public Guid RequireUserId() =>
+        UserId
+        ?? throw new InvalidOperationException("Required claim 'uid' is missing or invalid.");
+
+    public Guid RequireBranchId() =>
+        BranchId
+        ?? throw new InvalidOperationException("Required claim 'branch_id' is missing or invalid.");
+
+    private string? GetClaimValue(string claimType) =>
+        httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
+
+    private Guid? GetGuidClaim(string claimType)
+    {
+        var value = GetClaimValue(claimType);
+        return Guid.TryParse(value, out var guid) ? guid : null;
+    }
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Tenancy/ITenantContext.cs b/backend/src/Tindafy.Api/Common/Tenancy/ITenantContext.cs
new file mode 100644
index 0000000..279a73b
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Tenancy/ITenantContext.cs
@@ -0,0 +1,13 @@
+namespace Tindafy.Api.Common.Tenancy;
+
+public interface ITenantContext
+{
+    Guid? OrganizationId { get; }
+    Guid? UserId { get; }
+    string? Role { get; }
+    bool IsDemo { get; }
+    Guid? BranchId { get; }
+    Guid RequireOrganizationId();
+    Guid RequireUserId();
+    Guid RequireBranchId();
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Tenancy/ITenantOwned.cs b/backend/src/Tindafy.Api/Common/Tenancy/ITenantOwned.cs
new file mode 100644
index 0000000..81260c4
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Tenancy/ITenantOwned.cs
@@ -0,0 +1,6 @@
+namespace Tindafy.Api.Common.Tenancy;
+
+public interface ITenantOwned
+{
+    Guid OrganizationId { get; set; }
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Time/IClock.cs b/backend/src/Tindafy.Api/Common/Time/IClock.cs
new file mode 100644
index 0000000..42fc52c
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Time/IClock.cs
@@ -0,0 +1,6 @@
+namespace Tindafy.Api.Common.Time;
+
+public interface IClock
+{
+    DateTimeOffset UtcNow { get; }
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Common/Time/SystemClock.cs b/backend/src/Tindafy.Api/Common/Time/SystemClock.cs
new file mode 100644
index 0000000..0c50ff0
--- /dev/null
+++ b/backend/src/Tindafy.Api/Common/Time/SystemClock.cs
@@ -0,0 +1,6 @@
+namespace Tindafy.Api.Common.Time;
+
+public sealed class SystemClock : IClock
+{
+    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
+}
\ No newline at end of file
diff --git a/backend/src/Tindafy.Api/Program.cs b/backend/src/Tindafy.Api/Program.cs
index e470e68..bdf6014 100644
--- a/backend/src/Tindafy.Api/Program.cs
+++ b/backend/src/Tindafy.Api/Program.cs
@@ -1,9 +1,16 @@
+using Tindafy.Api.Common.Tenancy;
+using Tindafy.Api.Common.Time;
+
 var builder = WebApplication.CreateBuilder(args);
 
+builder.Services.AddHttpContextAccessor();
+builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
+builder.Services.AddSingleton<IClock, SystemClock>();
+
 var app = builder.Build();
 
 app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
 
 app.Run();
 
 public partial class Program;
\ No newline at end of file
diff --git a/backend/tests/Tindafy.UnitTests/Common/ResultTests.cs b/backend/tests/Tindafy.UnitTests/Common/ResultTests.cs
new file mode 100644
index 0000000..241f5f0
--- /dev/null
+++ b/backend/tests/Tindafy.UnitTests/Common/ResultTests.cs
@@ -0,0 +1,24 @@
+using Tindafy.Api.Common.Errors;
+
+namespace Tindafy.UnitTests.Common;
+
+public class ResultTests
+{
+    [Fact]
+    public void Success_holds_value_and_is_marked_successful()
+    {
+        var result = Result<int>.Success(42);
+        Assert.True(result.IsSuccess);
+        Assert.Equal(42, result.Value);
+        Assert.Null(result.Error);
+    }
+
+    [Fact]
+    public void Failure_holds_domain_error_with_expected_status_code()
+    {
+        var result = Result<int>.Failure(DomainError.Conflict("stock.insufficient", "Not enough stock."));
+        Assert.False(result.IsSuccess);
+        Assert.Equal(409, result.Error!.StatusCode);
+        Assert.Equal("stock.insufficient", result.Error.Code);
+    }
+}
\ No newline at end of file

```
