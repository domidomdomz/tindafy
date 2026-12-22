using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Purchasing;

public static class PurchaseOrderEndpoints
{
    public static IEndpointRouteBuilder MapPurchaseOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/purchase-orders");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{purchaseOrderId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPut("/{purchaseOrderId:guid}", Update).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPost("/{purchaseOrderId:guid}/order", PlaceOrder).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPost("/{purchaseOrderId:guid}/cancel", Cancel).RequireAuthorization(AuthPolicies.InventoryAccess);
        return app;
    }

    private static async Task<IResult> List(
        string? status,
        Guid? supplierId,
        Guid? branchId,
        AppDbContext db,
        CancellationToken ct)
    {
        var query = db.PurchaseOrders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(po => po.Status == status.Trim());
        if (supplierId is { } sid)
            query = query.Where(po => po.SupplierId == sid);
        if (branchId is { } bid)
            query = query.Where(po => po.BranchId == bid);

        var items = await query
            .OrderByDescending(po => po.CreatedAt)
            .ThenByDescending(po => po.Number)
            .Select(po => new PurchaseOrderSummaryResponse(
                po.Id,
                po.Number,
                po.Status,
                po.SupplierId,
                po.BranchId,
                po.ExpectedDate,
                po.CreatedAt,
                po.UpdatedAt,
                po.Lines.Count))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> Get(Guid purchaseOrderId, AppDbContext db, CancellationToken ct)
    {
        var po = await db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Lines.OrderBy(l => l.LineNumber))
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        return po is null ? NotFound() : Results.Ok(ToResponse(po));
    }

    private static async Task<IResult> Create(
        CreatePurchaseOrderRequest request,
        IValidator<CreatePurchaseOrderRequest> validator,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var orgId = tenant.RequireOrganizationId();
        if (await ResolveRefsError(db, request.SupplierId, request.BranchId, request.Lines!, ct) is { } refsError)
            return refsError;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var year = clock.UtcNow.UtcDateTime.Year;
        var sequence = await NextSequenceAsync(db, orgId, year, ct);
        var number = PurchaseOrderNumbering.Format(
            string.IsNullOrWhiteSpace(org.PurchaseOrderPrefix)
                ? PurchaseOrderNumbering.DefaultPrefix
                : org.PurchaseOrderPrefix,
            year,
            sequence);

        var now = clock.UtcNow;
        var po = new PurchaseOrder
        {
            OrganizationId = orgId,
            SupplierId = request.SupplierId,
            BranchId = request.BranchId,
            Number = number,
            Status = PurchaseOrderStatuses.Draft,
            ExpectedDate = request.ExpectedDate,
            Notes = NormalizeOptional(request.Notes),
            CreatedAt = now,
            UpdatedAt = now,
            Lines = BuildLines(orgId, request.Lines!),
        };

        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Results.Created($"/api/purchase-orders/{po.Id}", ToResponse(po));
    }

    private static async Task<IResult> Update(
        Guid purchaseOrderId,
        UpdatePurchaseOrderRequest request,
        IValidator<UpdatePurchaseOrderRequest> validator,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var po = await db.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        if (po is null)
            return NotFound();

        if (!PurchaseOrderTransitions.CanEditLines(po.Status))
        {
            return DomainError.Unprocessable(
                    "po.lines_locked",
                    "Only draft purchase orders can be edited.")
                .ToHttpResult();
        }

        if (await ResolveRefsError(db, request.SupplierId, request.BranchId, request.Lines!, ct) is { } refsError)
            return refsError;

        po.SupplierId = request.SupplierId;
        po.BranchId = request.BranchId;
        po.ExpectedDate = request.ExpectedDate;
        po.Notes = NormalizeOptional(request.Notes);
        po.UpdatedAt = clock.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.PurchaseOrderLines
            .Where(l => l.PurchaseOrderId == po.Id)
            .ExecuteDeleteAsync(ct);

        foreach (var line in BuildLines(po.OrganizationId, request.Lines!))
        {
            line.PurchaseOrderId = po.Id;
            db.PurchaseOrderLines.Add(line);
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }

        var fresh = await db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Lines.OrderBy(l => l.LineNumber))
            .SingleAsync(p => p.Id == po.Id, ct);
        return Results.Ok(ToResponse(fresh));
    }

    private static async Task<IResult> PlaceOrder(
        Guid purchaseOrderId,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        var po = await db.PurchaseOrders
            .Include(p => p.Lines.OrderBy(l => l.LineNumber))
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        if (po is null)
            return NotFound();

        var transition = PurchaseOrderTransitions.PlaceOrder(po.Status);
        if (!transition.IsSuccess)
            return transition.Error!.ToHttpResult();

        var now = clock.UtcNow;
        po.Status = transition.Value!;
        po.OrderedAt = now;
        po.UpdatedAt = now;

        audit.Write(
            tenant.RequireOrganizationId(),
            tenant.RequireUserId(),
            "po.place_order",
            nameof(PurchaseOrder),
            po.Id,
            $"Number {po.Number}",
            now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }

        return Results.Ok(ToResponse(po));
    }

    private static async Task<IResult> Cancel(
        Guid purchaseOrderId,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        var po = await db.PurchaseOrders
            .Include(p => p.Lines.OrderBy(l => l.LineNumber))
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        if (po is null)
            return NotFound();

        var totalReceived = po.Lines.Sum(l => l.ReceivedQty);
        var transition = PurchaseOrderTransitions.Cancel(po.Status, totalReceived);
        if (!transition.IsSuccess)
            return transition.Error!.ToHttpResult();

        var now = clock.UtcNow;
        po.Status = transition.Value!;
        po.CancelledAt = now;
        po.UpdatedAt = now;

        audit.Write(
            tenant.RequireOrganizationId(),
            tenant.RequireUserId(),
            "po.cancel",
            nameof(PurchaseOrder),
            po.Id,
            $"Number {po.Number}",
            now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }

        return Results.Ok(ToResponse(po));
    }

    private static async Task<int> NextSequenceAsync(
        AppDbContext db,
        Guid organizationId,
        int year,
        CancellationToken ct)
    {
        var counter = await db.PurchaseOrderCounters
            .FirstOrDefaultAsync(c => c.OrganizationId == organizationId && c.Year == year, ct);
        if (counter is null)
        {
            counter = new PurchaseOrderCounter
            {
                OrganizationId = organizationId,
                Year = year,
                LastValue = 1,
            };
            db.PurchaseOrderCounters.Add(counter);
            return 1;
        }

        counter.LastValue += 1;
        return counter.LastValue;
    }

    private static async Task<IResult?> ResolveRefsError(
        AppDbContext db,
        Guid supplierId,
        Guid branchId,
        IReadOnlyList<PurchaseOrderLineRequest> lines,
        CancellationToken ct)
    {
        var supplier = await db.Suppliers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == supplierId, ct);
        if (supplier is null)
        {
            return DomainError.NotFound("supplier.not_found", "Supplier was not found.").ToHttpResult();
        }

        if (!supplier.IsActive)
        {
            return DomainError.Unprocessable(
                    "supplier.inactive",
                    "Cannot use an inactive supplier on a purchase order.")
                .ToHttpResult();
        }

        var branchExists = await db.Branches.AsNoTracking()
            .AnyAsync(b => b.Id == branchId && b.IsActive, ct);
        if (!branchExists)
        {
            return DomainError.NotFound("branch.not_found", "Branch was not found.").ToHttpResult();
        }

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.IsActive })
            .ToListAsync(ct);
        if (products.Count != productIds.Count)
        {
            return DomainError.NotFound("product.not_found", "One or more products were not found.")
                .ToHttpResult();
        }

        if (products.Any(p => !p.IsActive))
        {
            return DomainError.Unprocessable(
                    "product.inactive",
                    "Cannot add inactive products to a purchase order.")
                .ToHttpResult();
        }

        var variantIds = lines.Where(l => l.ProductVariantId is not null)
            .Select(l => l.ProductVariantId!.Value)
            .Distinct()
            .ToList();
        if (variantIds.Count == 0)
            return null;

        var variants = await db.ProductVariants.AsNoTracking()
            .Where(v => variantIds.Contains(v.Id))
            .Select(v => new { v.Id, v.ProductId, v.IsActive })
            .ToListAsync(ct);
        if (variants.Count != variantIds.Count)
        {
            return DomainError.NotFound("product_variant.not_found", "One or more product variants were not found.")
                .ToHttpResult();
        }

        foreach (var line in lines.Where(l => l.ProductVariantId is not null))
        {
            var variant = variants.First(v => v.Id == line.ProductVariantId);
            if (variant.ProductId != line.ProductId)
            {
                return DomainError.Validation(
                        "Product variant does not belong to the specified product.",
                        new Dictionary<string, string[]>
                        {
                            ["ProductVariantId"] = ["Variant must belong to the line product."],
                        })
                    .ToHttpResult();
            }

            if (!variant.IsActive)
            {
                return DomainError.Unprocessable(
                        "product_variant.inactive",
                        "Cannot add inactive product variants to a purchase order.")
                    .ToHttpResult();
            }
        }

        return null;
    }

    private static List<PurchaseOrderLine> BuildLines(
        Guid organizationId,
        IReadOnlyList<PurchaseOrderLineRequest> lines)
    {
        var result = new List<PurchaseOrderLine>(lines.Count);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            result.Add(new PurchaseOrderLine
            {
                OrganizationId = organizationId,
                LineNumber = i + 1,
                ProductId = line.ProductId,
                ProductVariantId = line.ProductVariantId,
                OrderedQty = line.OrderedQty,
                UnitCost = line.UnitCost,
                ReceivedQty = 0m,
            });
        }

        return result;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PurchaseOrderResponse ToResponse(PurchaseOrder po) =>
        new(
            po.Id,
            po.Number,
            po.Status,
            po.SupplierId,
            po.BranchId,
            po.ExpectedDate,
            po.Notes,
            po.OrderedAt,
            po.CancelledAt,
            po.ClosedShortAt,
            po.CreatedAt,
            po.UpdatedAt,
            po.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new PurchaseOrderLineResponse(
                    l.Id,
                    l.LineNumber,
                    l.ProductId,
                    l.ProductVariantId,
                    l.OrderedQty,
                    l.UnitCost,
                    l.ReceivedQty))
                .ToList());

    private static IResult NotFound() =>
        DomainError.NotFound("po.not_found", "Purchase order was not found.").ToHttpResult();

    private static IResult ConcurrencyConflict() =>
        DomainError.Conflict(
                "po.concurrency",
                "Purchase order was modified by another request. Retry the operation.")
            .ToHttpResult();
}
