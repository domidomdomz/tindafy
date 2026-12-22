using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Tasks;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Reports;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports").RequireAuthorization(AuthPolicies.ReportsAccess);
        group.MapGet("/dashboard", GetDashboard);
        group.MapGet("/sales", GetSales);
        group.MapGet("/inventory", GetInventory);
        return app;
    }

    private static async Task<IResult> GetDashboard(
        Guid? branchId,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orgId, ct);
        if (org is null)
            return DomainError.NotFound("org.not_found", "Organization was not found.").ToHttpResult();
        var today = ReportPeriod.Resolve(ReportPeriod.Day, clock.UtcNow, null, null);
        var asOf = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var warnUntil = asOf.AddDays(org.ExpiryWarnWithinDays);

        var salesQuery = db.Sales.AsNoTracking()
            .Where(s => s.Status == SaleStatuses.Completed
                        && s.CompletedAt >= today.FromUtc
                        && s.CompletedAt < today.ToUtcExclusive);
        if (branchId is { } bid)
            salesQuery = salesQuery.Where(s => s.BranchId == bid);

        var salesTotal = await salesQuery.SumAsync(s => (decimal?)s.GrandTotal, ct) ?? 0m;
        var ticketCount = await salesQuery.CountAsync(ct);

        var stockQuery =
            from s in db.StockItems.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            where p.TrackStock && p.IsActive && s.QuantityOnHand <= org.LowStockDefaultThreshold
            select s;
        if (branchId is { } stockBranch)
            stockQuery = stockQuery.Where(s => s.BranchId == stockBranch);
        var lowStockCount = await stockQuery.CountAsync(ct);

        var nearQuery = db.Lots.AsNoTracking()
            .Where(l => l.Quantity > 0m && l.ExpiryDate <= warnUntil);
        if (branchId is { } lotBranch)
            nearQuery = nearQuery.Where(l => l.BranchId == lotBranch);
        var nearExpiryCount = await nearQuery.CountAsync(ct);

        var openTaskCount = await db.CrmTasks.AsNoTracking()
            .CountAsync(t => t.Status == TaskStatuses.Open, ct);

        return Results.Ok(new DashboardKpiResponse(
            branchId,
            salesTotal,
            ticketCount,
            lowStockCount,
            nearExpiryCount,
            openTaskCount));
    }

    private static async Task<IResult> GetSales(
        string? period,
        DateOnly? from,
        DateOnly? to,
        Guid? branchId,
        Guid? cashierUserId,
        Guid? productId,
        IValidator<SalesReportQuery> validator,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var query = new SalesReportQuery(period ?? string.Empty, from, to, branchId, cashierUserId, productId);
        if (await EndpointHelpers.ValidationError(validator, query, ct) is { } problem)
            return problem;

        var range = ReportPeriod.Resolve(query.Period, clock.UtcNow, query.From, query.To);

        var sales = db.Sales.AsNoTracking()
            .Where(s => s.Status == SaleStatuses.Completed
                        && s.CompletedAt >= range.FromUtc
                        && s.CompletedAt < range.ToUtcExclusive);

        if (branchId is { } bid)
            sales = sales.Where(s => s.BranchId == bid);
        if (cashierUserId is { } cid)
            sales = sales.Where(s => s.CashierUserId == cid);
        if (productId is { } pid)
        {
            sales = sales.Where(s =>
                db.SaleLines.Any(l => l.SaleId == s.Id && l.ProductId == pid));
        }

        var rows = await sales
            .OrderByDescending(s => s.CompletedAt)
            .ThenByDescending(s => s.Id)
            .Select(s => new SalesReportSaleRow(
                s.Id,
                s.CompletedAt,
                s.BranchId,
                s.CashierUserId,
                s.GrandTotal,
                s.Status))
            .ToListAsync(ct);

        var total = rows.Sum(r => r.GrandTotal);
        return Results.Ok(new SalesReportResponse(
            branchId,
            query.Period.Trim().ToLowerInvariant(),
            range.FromUtc,
            range.ToUtcExclusive,
            total,
            rows.Count,
            rows));
    }

    private static async Task<IResult> GetInventory(
        Guid? branchId,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orgId, ct);
        if (org is null)
            return DomainError.NotFound("org.not_found", "Organization was not found.").ToHttpResult();
        var asOf = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var warnUntil = asOf.AddDays(org.ExpiryWarnWithinDays);
        var threshold = org.LowStockDefaultThreshold;

        var onHandQuery =
            from s in db.StockItems.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            select new { Stock = s, Product = p };
        if (branchId is { } bid)
            onHandQuery = onHandQuery.Where(x => x.Stock.BranchId == bid);

        var onHand = await onHandQuery
            .OrderBy(x => x.Product.Name)
            .ThenBy(x => x.Stock.BranchId)
            .Select(x => new InventoryOnHandRow(
                x.Stock.Id,
                x.Stock.BranchId,
                x.Stock.ProductId,
                x.Stock.ProductVariantId,
                x.Product.Name,
                x.Product.Sku,
                x.Stock.QuantityOnHand))
            .ToListAsync(ct);

        var lowStockQuery =
            from s in db.StockItems.AsNoTracking()
            join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
            where p.TrackStock && p.IsActive && s.QuantityOnHand <= threshold
            select new { Stock = s, Product = p };
        if (branchId is { } lowBranch)
            lowStockQuery = lowStockQuery.Where(x => x.Stock.BranchId == lowBranch);

        var lowStock = await lowStockQuery
            .OrderBy(x => x.Stock.QuantityOnHand)
            .ThenBy(x => x.Product.Name)
            .Select(x => new InventoryLowStockRow(
                x.Stock.BranchId,
                x.Stock.ProductId,
                x.Stock.ProductVariantId,
                x.Product.Name,
                x.Product.Sku,
                x.Stock.QuantityOnHand,
                threshold))
            .ToListAsync(ct);

        var nearQuery =
            from lot in db.Lots.AsNoTracking()
            join p in db.Products.AsNoTracking() on lot.ProductId equals p.Id
            where lot.Quantity > 0m && lot.ExpiryDate <= warnUntil
            select new { Lot = lot, Product = p };
        if (branchId is { } nearBranch)
            nearQuery = nearQuery.Where(x => x.Lot.BranchId == nearBranch);

        var nearExpiry = await nearQuery
            .OrderBy(x => x.Lot.ExpiryDate)
            .ThenBy(x => x.Lot.LotCode)
            .ThenBy(x => x.Lot.Id)
            .Select(x => new InventoryNearExpiryRow(
                x.Lot.Id,
                x.Lot.BranchId,
                x.Lot.ProductId,
                x.Lot.ProductVariantId,
                x.Product.Name,
                x.Product.Sku,
                x.Lot.LotCode,
                x.Lot.ExpiryDate,
                x.Lot.Quantity))
            .ToListAsync(ct);

        var openStatuses = new[]
        {
            PurchaseOrderStatuses.Ordered,
            PurchaseOrderStatuses.PartiallyReceived,
        };
        var openPoQuery =
            from po in db.PurchaseOrders.AsNoTracking()
            join supplier in db.Suppliers.AsNoTracking() on po.SupplierId equals supplier.Id
            where openStatuses.Contains(po.Status)
            select new { Po = po, SupplierName = supplier.Name };
        if (branchId is { } poBranch)
            openPoQuery = openPoQuery.Where(x => x.Po.BranchId == poBranch);

        var openPos = await openPoQuery
            .OrderByDescending(x => x.Po.OrderedAt)
            .ThenBy(x => x.Po.Number)
            .Select(x => new InventoryOpenPoRow(
                x.Po.Id,
                x.Po.BranchId,
                x.Po.SupplierId,
                x.SupplierName,
                x.Po.Number,
                x.Po.Status,
                x.Po.ExpectedDate,
                x.Po.OrderedAt))
            .ToListAsync(ct);

        return Results.Ok(new InventoryReportResponse(
            branchId,
            onHand,
            lowStock,
            nearExpiry,
            openPos));
    }
}
