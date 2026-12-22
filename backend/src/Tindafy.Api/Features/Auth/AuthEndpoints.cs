using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;

namespace Tindafy.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        group.MapPost("/register-org", RegisterOrg).RequireRateLimiting("auth");
        group.MapPost("/login", Login).RequireRateLimiting("auth");
        group.MapPost("/demo-login", DemoLogin).RequireRateLimiting("auth");
        group.MapPost("/refresh", Refresh);
        group.MapPost("/logout", Logout);
        group.MapGet("/me", Me).RequireAuthorization();
        group.MapPost("/select-branch", SelectBranch).RequireAuthorization();
        return app;
    }

    private static async Task<IResult> RegisterOrg(
        RegisterOrgRequest request,
        IValidator<RegisterOrgRequest> validator,
        UserManager<AppUser> userManager,
        AppDbContext db,
        JwtTokenService tokens,
        IClock clock,
        HttpContext http,
        CancellationToken ct)
    {
        if (await ValidationError(validator, request, ct) is { } problem)
            return problem;

        // A leftover access cookie must not stamp this new organization.
        DetachTenant(http);

        var email = request.Email.Trim();
        var normalized = userManager.NormalizeEmail(email);
        var taken = await db.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.NormalizedEmail == normalized, ct);
        if (taken)
            return EmailTaken();

        var org = new Organization
        {
            Name = request.OrganizationName.Trim(),
            CurrencyCode = "PHP",
        };
        var branch = new Branch
        {
            OrganizationId = org.Id,
            Name = "Main",
            Code = "MAIN",
        };
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            OrganizationId = org.Id,
            Role = AuthPolicies.Owner,
            IsActive = true,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Organizations.Add(org);
        db.Branches.Add(branch);

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            if (created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                return EmailTaken();

            return DomainError.Validation(
                "Registration failed.",
                new Dictionary<string, string[]>
                {
                    ["Password"] = created.Errors.Select(e => e.Description).ToArray(),
                }).ToHttpResult();
        }

        var (refresh, refreshHash, refreshExpires) = tokens.CreateRefreshToken();
        db.UserBranches.Add(new UserBranch
        {
            UserId = user.Id,
            BranchId = branch.Id,
            OrganizationId = org.Id,
        });
        db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = org.Id,
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = Guid.NewGuid(),
            BranchId = null,
            CreatedAt = clock.UtcNow,
            ExpiresAt = refreshExpires,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return EmailTaken();
        }

        IssueCookies(http, tokens, user, org.IsDemo, branchId: null, refresh, refreshExpires);
        return Results.Created("/api/auth/me", Session(user, org.IsDemo, branchId: null));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        UserManager<AppUser> userManager,
        AppDbContext db,
        JwtTokenService tokens,
        IClock clock,
        HttpContext http,
        CancellationToken ct)
    {
        if (await ValidationError(validator, request, ct) is { } problem)
            return problem;

        // Login establishes a new session; ignore any access cookie already on the request.
        DetachTenant(http);

        var normalized = userManager.NormalizeEmail(request.Email.Trim());
        var user = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);

        if (user is null
            || !user.IsActive
            || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return InvalidCredentials();
        }

        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == user.OrganizationId, ct);
        if (org is null)
            return InvalidCredentials();

        var (refresh, refreshHash, refreshExpires) = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = user.OrganizationId,
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = Guid.NewGuid(),
            BranchId = null,
            CreatedAt = clock.UtcNow,
            ExpiresAt = refreshExpires,
        });
        await db.SaveChangesAsync(ct);

        IssueCookies(http, tokens, user, org.IsDemo, branchId: null, refresh, refreshExpires);
        return Results.Ok(Session(user, org.IsDemo, branchId: null));
    }

    private static async Task<IResult> DemoLogin(
        DemoLoginRequest request,
        IValidator<DemoLoginRequest> validator,
        AppDbContext db,
        JwtTokenService tokens,
        IClock clock,
        DemoOrgSeeder seeder,
        HttpContext http,
        CancellationToken ct)
    {
        if (await ValidationError(validator, request, ct) is { } problem)
            return problem;

        DetachTenant(http);
        await seeder.EnsureSeededAsync(cancellationToken: ct);

        var role = request.Role.Trim();
        if (!DemoSeedConstants.RoleAccounts.TryGetValue(role, out var account))
        {
            return DomainError.Validation(
                "Role must be Owner, Manager, Cashier, or Inventory.",
                new Dictionary<string, string[]>
                {
                    ["Role"] = ["Role must be Owner, Manager, Cashier, or Inventory."],
                }).ToHttpResult();
        }

        var user = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == account.UserId && u.IsActive, ct);
        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == DemoSeedConstants.OrganizationId && o.IsDemo, ct);
        if (user is null || org is null)
            return DomainError.NotFound("demo.not_ready", "Demo organization is not seeded yet.").ToHttpResult();

        var (refresh, refreshHash, refreshExpires) = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = user.OrganizationId,
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = Guid.NewGuid(),
            BranchId = DemoSeedConstants.MainBranchId,
            CreatedAt = clock.UtcNow,
            ExpiresAt = refreshExpires,
        });
        await db.SaveChangesAsync(ct);

        IssueCookies(http, tokens, user, isDemo: true, DemoSeedConstants.MainBranchId, refresh, refreshExpires);
        return Results.Ok(Session(user, isDemo: true, DemoSeedConstants.MainBranchId));
    }

    private static async Task<IResult> Refresh(
        HttpContext http,
        AppDbContext db,
        JwtTokenService tokens,
        IClock clock,
        CancellationToken ct)
    {
        if (!http.Request.Cookies.TryGetValue(JwtTokenService.RefreshCookie, out var raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return InvalidRefresh();
        }

        var existing = await db.RefreshTokens.IgnoreQueryFilters()
            .SingleOrDefaultAsync(t => t.TokenHash == tokens.Hash(raw), ct);
        if (existing is null)
            return InvalidRefresh();

        if (existing.IsRevoked || existing.ExpiresAt <= clock.UtcNow)
        {
            await RevokeFamily(db, existing.FamilyId, ct);
            return InvalidRefresh();
        }

        var user = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == existing.UserId, ct);
        if (user is null || !user.IsActive)
        {
            await RevokeFamily(db, existing.FamilyId, ct);
            return InvalidRefresh();
        }

        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == user.OrganizationId, ct);
        if (org is null)
            return InvalidRefresh();

        var branchId = existing.BranchId;
        DetachTenant(http);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var revoked = await db.RefreshTokens.IgnoreQueryFilters()
            .Where(t => t.Id == existing.Id && !t.IsRevoked)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true), ct);
        if (revoked == 0)
        {
            await RevokeFamily(db, existing.FamilyId, ct);
            await tx.CommitAsync(ct);
            return InvalidRefresh();
        }

        var (refresh, refreshHash, refreshExpires) = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            OrganizationId = user.OrganizationId,
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = existing.FamilyId,
            BranchId = branchId,
            CreatedAt = clock.UtcNow,
            ExpiresAt = refreshExpires,
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        IssueCookies(http, tokens, user, org.IsDemo, branchId, refresh, refreshExpires);
        return Results.Ok(Session(user, org.IsDemo, branchId));
    }

    private static async Task<IResult> Logout(
        HttpContext http,
        AppDbContext db,
        JwtTokenService tokens,
        CancellationToken ct)
    {
        if (http.Request.Cookies.TryGetValue(JwtTokenService.RefreshCookie, out var raw)
            && !string.IsNullOrWhiteSpace(raw))
        {
            var hash = tokens.Hash(raw);
            await db.RefreshTokens.IgnoreQueryFilters()
                .Where(t => t.TokenHash == hash)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true), ct);
        }

        tokens.ClearAuthCookies(http.Response);
        return Results.NoContent();
    }

    private static async Task<IResult> Me(ITenantContext tenant, AppDbContext db, CancellationToken ct)
    {
        if (tenant.UserId is null || tenant.OrganizationId is null || string.IsNullOrEmpty(tenant.Role))
            return Results.Unauthorized();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == tenant.UserId, ct);
        if (user is null || !user.IsActive)
            return Results.Unauthorized();

        return Results.Ok(Session(user, tenant.IsDemo, tenant.BranchId));
    }

    private static async Task<IResult> SelectBranch(
        SelectBranchRequest request,
        ITenantContext tenant,
        AppDbContext db,
        JwtTokenService tokens,
        HttpContext http,
        CancellationToken ct)
    {
        if (request.BranchId == Guid.Empty)
            return DomainError.Validation("Branch is required.").ToHttpResult();

        var branch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.IsActive, ct);
        if (branch is null)
            return DomainError.NotFound("branch.not_found", "Branch was not found.").ToHttpResult();

        var userId = tenant.RequireUserId();
        var assigned = await db.UserBranches.AsNoTracking()
            .AnyAsync(ub => ub.UserId == userId && ub.BranchId == branch.Id, ct);
        if (!assigned)
            return DomainError.Forbidden("branch.not_assigned", "You are not assigned to this branch.").ToHttpResult();

        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == userId, ct);
        var org = await db.Organizations.AsNoTracking().FirstAsync(o => o.Id == user.OrganizationId, ct);
        if (http.Request.Cookies.TryGetValue(JwtTokenService.RefreshCookie, out var raw)
            && !string.IsNullOrWhiteSpace(raw))
        {
            var hash = tokens.Hash(raw);
            await db.RefreshTokens.IgnoreQueryFilters()
                .Where(t => t.TokenHash == hash && t.UserId == userId && !t.IsRevoked)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.BranchId, branch.Id), ct);
        }

        var access = tokens.CreateAccessToken(user.Id, user.OrganizationId, user.Role, org.IsDemo, branch.Id);
        tokens.AppendAccessCookie(http.Response, access);
        return Results.Ok(Session(user, org.IsDemo, branch.Id));
    }

    private static void DetachTenant(HttpContext http) =>
        http.User = new ClaimsPrincipal(new ClaimsIdentity());

    private static async Task RevokeFamily(AppDbContext db, Guid familyId, CancellationToken ct) =>
        await db.RefreshTokens.IgnoreQueryFilters()
            .Where(t => t.FamilyId == familyId)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true), ct);

    private static void IssueCookies(
        HttpContext http,
        JwtTokenService tokens,
        AppUser user,
        bool isDemo,
        Guid? branchId,
        string refresh,
        DateTimeOffset refreshExpires)
    {
        var access = tokens.CreateAccessToken(user.Id, user.OrganizationId, user.Role, isDemo, branchId);
        tokens.AppendAccessCookie(http.Response, access);
        tokens.AppendRefreshCookie(http.Response, refresh, refreshExpires);
    }

    private static AuthSessionResponse Session(AppUser user, bool isDemo, Guid? branchId) =>
        new(user.Id, user.OrganizationId, user.Email ?? "", user.Role, isDemo, branchId);

    private static async Task<IResult?> ValidationError<T>(
        IValidator<T> validator,
        T request,
        CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        if (result.IsValid)
            return null;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return DomainError.Validation("One or more validation errors occurred.", errors).ToHttpResult();
    }

    private static IResult EmailTaken() =>
        DomainError.Conflict("auth.email_taken", "An account with this email already exists.").ToHttpResult();

    private static IResult InvalidCredentials() =>
        new DomainError(StatusCodes.Status401Unauthorized, "auth.invalid_credentials", "Invalid email or password.")
            .ToHttpResult();

    private static IResult InvalidRefresh() =>
        new DomainError(StatusCodes.Status401Unauthorized, "auth.invalid_refresh", "Refresh token is invalid.")
            .ToHttpResult();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgres
        && postgres.SqlState == PostgresErrorCodes.UniqueViolation;
}

public sealed class CsrfOriginMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete,
    };

    public async Task InvokeAsync(HttpContext context)
    {
        if (MutatingMethods.Contains(context.Request.Method) && !IsAllowedOrigin(context))
        {
            await Results.Problem(
                    detail: "Origin is not allowed.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Forbidden",
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = "csrf.origin_rejected",
                        ["message"] = "Origin is not allowed.",
                        ["resolution"] =
                            "Call mutating /api/* routes same-origin from the Vercel app, or add your origin to Cors:AllowedOrigins.",
                    })
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    private bool IsAllowedOrigin(HttpContext context)
    {
        var allowed = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (allowed.Length == 0)
            return false;

        var origin = context.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin))
            return allowed.Contains(origin, StringComparer.OrdinalIgnoreCase);

        var referer = context.Request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var uri))
        {
            var originFromReferer = $"{uri.Scheme}://{uri.Authority}";
            return allowed.Contains(originFromReferer, StringComparer.OrdinalIgnoreCase);
        }

        return false;
    }
}
