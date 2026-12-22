using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.OrgSettings;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/org/users").RequireAuthorization(AuthPolicies.OwnerOnly);
        group.MapGet("", List);
        group.MapPost("", Create);
        group.MapPatch("/{userId:guid}", Update);
        return app;
    }

    private static async Task<IResult> List(AppDbContext db, CancellationToken ct)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync(ct);
        var memberships = (await db.UserBranches.AsNoTracking().ToListAsync(ct))
            .GroupBy(ub => ub.UserId)
            .ToDictionary(g => g.Key, g => g.Select(ub => ub.BranchId).ToArray());

        return Results.Ok(users.Select(u =>
            ToResponse(u, memberships.TryGetValue(u.Id, out var ids) ? ids : [])));
    }

    private static async Task<IResult> Create(
        CreateUserRequest request,
        IValidator<CreateUserRequest> validator,
        UserManager<AppUser> userManager,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        if (tenant.IsDemo)
            return DomainError.Forbidden("demo.read_only", "Demo accounts cannot be modified.").ToHttpResult();

        var orgId = tenant.RequireOrganizationId();
        var branchIds = (request.BranchIds ?? []).Distinct().ToArray();
        if (!await BranchesExist(db, branchIds, ct))
            return BranchNotFound();

        var email = request.Email.Trim();
        var normalized = userManager.NormalizeEmail(email);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == normalized, ct))
            return EmailTaken();

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            OrganizationId = orgId,
            Role = request.Role,
            IsActive = true,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            if (created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                return EmailTaken();

            return DomainError.Validation(
                "User creation failed.",
                new Dictionary<string, string[]> { ["Password"] = created.Errors.Select(e => e.Description).ToArray() })
                .ToHttpResult();
        }

        foreach (var branchId in branchIds)
            db.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branchId, OrganizationId = orgId });

        audit.Write(
            orgId,
            tenant.RequireUserId(),
            "org.user.create",
            nameof(AppUser),
            user.Id,
            $"Role {user.Role}; email {email}",
            clock.UtcNow);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Results.Created($"/api/org/users/{user.Id}", ToResponse(user, branchIds));
    }

    private static async Task<IResult> Update(
        Guid userId,
        UpdateUserRequest request,
        IValidator<UpdateUserRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return DomainError.NotFound("user.not_found", "User was not found.").ToHttpResult();

        if (tenant.IsDemo)
            return DomainError.Forbidden("demo.read_only", "Demo accounts cannot be modified.").ToHttpResult();

        if (user.Role == AuthPolicies.Owner
            && (request.Role is not null || request.IsActive == false))
        {
            return DomainError.Conflict("user.owner_protected", "The owner's role and status cannot be changed.")
                .ToHttpResult();
        }

        var orgId = tenant.RequireOrganizationId();
        Guid[]? newBranchIds = request.BranchIds?.Distinct().ToArray();
        if (newBranchIds is not null && !await BranchesExist(db, newBranchIds, ct))
            return BranchNotFound();

        if (request.Role is not null) user.Role = request.Role;
        if (request.IsActive is { } active) user.IsActive = active;

        if (newBranchIds is not null)
        {
            var existing = await db.UserBranches.Where(ub => ub.UserId == userId).ToListAsync(ct);
            db.UserBranches.RemoveRange(existing.Where(ub => !newBranchIds.Contains(ub.BranchId)));
            var have = existing.Select(ub => ub.BranchId).ToHashSet();
            foreach (var branchId in newBranchIds.Where(id => !have.Contains(id)))
                db.UserBranches.Add(new UserBranch { UserId = userId, BranchId = branchId, OrganizationId = orgId });
        }

        audit.Write(
            orgId,
            tenant.RequireUserId(),
            "org.user.update",
            nameof(AppUser),
            user.Id,
            $"Role {user.Role}; active={user.IsActive}",
            clock.UtcNow);

        await db.SaveChangesAsync(ct);

        var assigned = await db.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId).Select(ub => ub.BranchId).ToArrayAsync(ct);
        return Results.Ok(ToResponse(user, assigned));
    }

    private static async Task<bool> BranchesExist(AppDbContext db, Guid[] ids, CancellationToken ct) =>
        ids.Length == 0 || await db.Branches.CountAsync(b => ids.Contains(b.Id), ct) == ids.Length;

    private static OrgUserResponse ToResponse(AppUser u, Guid[] branchIds) =>
        new(u.Id, u.Email ?? "", u.Role, u.IsActive, branchIds);

    private static IResult BranchNotFound() =>
        DomainError.NotFound("branch.not_found", "One or more branches were not found.").ToHttpResult();

    private static IResult EmailTaken() =>
        DomainError.Conflict("auth.email_taken", "An account with this email already exists.").ToHttpResult();
}
