using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Tasks;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{taskId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.CrmAccess);
        group.MapPut("/{taskId:guid}", Update).RequireAuthorization(AuthPolicies.CrmAccess);
        group.MapDelete("/{taskId:guid}", Delete).RequireAuthorization(AuthPolicies.ManagerAccess);

        app.MapGet("/api/customers/{customerId:guid}/tasks", ListForCustomer)
            .RequireAuthorization(AuthPolicies.AnyMember);
        return app;
    }

    private static async Task<IResult> List(
        string? status,
        Guid? customerId,
        AppDbContext db,
        CancellationToken ct)
    {
        var query = db.CrmTasks.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status == status.Trim());
        if (customerId is { } cid)
            query = query.Where(t => t.CustomerId == cid);

        var items = await (
            from t in query
            join c in db.Customers.AsNoTracking() on t.CustomerId equals c.Id
            orderby t.Status == TaskStatuses.Open ? 0 : 1, t.DueDate, t.CreatedAt
            select ToResponse(t, c.Name)
        ).ToListAsync(ct);

        return Results.Ok(items);
    }

    private static async Task<IResult> ListForCustomer(
        Guid customerId,
        AppDbContext db,
        CancellationToken ct)
    {
        var exists = await db.Customers.AsNoTracking().AnyAsync(c => c.Id == customerId, ct);
        if (!exists)
            return CustomerNotFound();

        var items = await (
            from t in db.CrmTasks.AsNoTracking().Where(t => t.CustomerId == customerId)
            join c in db.Customers.AsNoTracking() on t.CustomerId equals c.Id
            orderby t.Status == TaskStatuses.Open ? 0 : 1, t.DueDate, t.CreatedAt
            select ToResponse(t, c.Name)
        ).ToListAsync(ct);

        return Results.Ok(items);
    }

    private static async Task<IResult> Get(Guid taskId, AppDbContext db, CancellationToken ct)
    {
        var row = await (
            from t in db.CrmTasks.AsNoTracking().Where(t => t.Id == taskId)
            join c in db.Customers.AsNoTracking() on t.CustomerId equals c.Id
            select new { Task = t, CustomerName = c.Name }
        ).FirstOrDefaultAsync(ct);

        return row is null ? NotFound() : Results.Ok(ToResponse(row.Task, row.CustomerName));
    }

    private static async Task<IResult> Create(
        CreateFollowUpTaskRequest request,
        IValidator<CreateFollowUpTaskRequest> validator,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        if (customer is null)
            return CustomerNotFound();

        var now = DateTimeOffset.UtcNow;
        var task = new CrmTask
        {
            OrganizationId = tenant.RequireOrganizationId(),
            CustomerId = customer.Id,
            Title = request.Title.Trim(),
            Notes = NormalizeOptional(request.Notes),
            DueDate = request.DueDate,
            Status = TaskStatuses.Open,
            CreatedByUserId = tenant.RequireUserId(),
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.CrmTasks.Add(task);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/tasks/{task.Id}", ToResponse(task, customer.Name));
    }

    private static async Task<IResult> Update(
        Guid taskId,
        UpdateFollowUpTaskRequest request,
        IValidator<UpdateFollowUpTaskRequest> validator,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var task = await db.CrmTasks.FirstOrDefaultAsync(t => t.Id == taskId, ct);
        if (task is null)
            return NotFound();

        var customerName = await db.Customers.AsNoTracking()
            .Where(c => c.Id == task.CustomerId)
            .Select(c => c.Name)
            .FirstAsync(ct);

        var status = request.Status.Trim();
        task.Title = request.Title.Trim();
        task.Notes = NormalizeOptional(request.Notes);
        task.DueDate = request.DueDate;
        task.Status = status;
        task.UpdatedAt = DateTimeOffset.UtcNow;
        task.CompletedAt = status == TaskStatuses.Completed
            ? task.CompletedAt ?? DateTimeOffset.UtcNow
            : null;

        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(task, customerName));
    }

    private static async Task<IResult> Delete(Guid taskId, AppDbContext db, CancellationToken ct)
    {
        var task = await db.CrmTasks.FirstOrDefaultAsync(t => t.Id == taskId, ct);
        if (task is null)
            return NotFound();

        db.CrmTasks.Remove(task);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static FollowUpTaskResponse ToResponse(CrmTask t, string customerName) =>
        new(
            t.Id,
            t.CustomerId,
            customerName,
            t.Title,
            t.Notes,
            t.DueDate,
            t.Status,
            t.CreatedByUserId,
            t.CreatedAt,
            t.UpdatedAt,
            t.CompletedAt);

    private static IResult NotFound() =>
        DomainError.NotFound("task.not_found", "Task was not found.").ToHttpResult();

    private static IResult CustomerNotFound() =>
        DomainError.NotFound("customer.not_found", "Customer was not found.").ToHttpResult();
}
