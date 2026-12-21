using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Payments;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Inventory;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Sales;

public static class SaleEndpoints
{
    public static IEndpointRouteBuilder MapSaleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sales");
        group.MapPost("", Complete).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapGet("/{saleId:guid}", GetById).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapGet("/{saleId:guid}/receipt", GetReceipt).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapPost("/{saleId:guid}/void", Void).RequireAuthorization(AuthPolicies.PosAccess);
        return app;
    }

    private static async Task<IResult> Complete(
        CompleteSaleRequest request,
        IValidator<CompleteSaleRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IPaymentProvider paymentProvider,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();
        var branchId = tenant.BranchId!.Value;

        var productIds = request.Lines!.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var variantIds = request.Lines!
            .Where(l => l.ProductVariantId is not null)
            .Select(l => l.ProductVariantId!.Value)
            .Distinct()
            .ToList();
        var variants = variantIds.Count == 0
            ? new Dictionary<Guid, ProductVariant>()
            : await db.ProductVariants
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, ct);

        var lineInputs = new List<SaleLineInput>(request.Lines!.Count);
        var resolvedLines = new List<(CompleteSaleLineRequest Request, Product Product, ProductVariant? Variant, string Name, string Sku, decimal UnitPrice)>(
            request.Lines.Count);

        foreach (var line in request.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                return DomainError.NotFound("product.not_found", "Product was not found.")
                    .ToHttpResult();
            }

            if (!product.IsActive)
            {
                return DomainError.Unprocessable(
                        "product.inactive",
                        "Cannot sell an inactive product.")
                    .ToHttpResult();
            }

            ProductVariant? variant = null;
            string name = product.Name;
            string sku = product.Sku;
            decimal unitPrice = product.Price;

            if (line.ProductVariantId is { } variantId)
            {
                if (!variants.TryGetValue(variantId, out variant)
                    || variant.ProductId != product.Id)
                {
                    return DomainError.NotFound("variant.not_found", "Product variant was not found.")
                        .ToHttpResult();
                }

                if (!variant.IsActive)
                {
                    return DomainError.Unprocessable(
                            "variant.inactive",
                            "Cannot sell an inactive product variant.")
                        .ToHttpResult();
                }

                name = $"{product.Name} — {variant.Name}";
                sku = variant.Sku;
                unitPrice = variant.Price;
            }

            lineInputs.Add(new SaleLineInput(line.Quantity, unitPrice, product.IsTaxable));
            resolvedLines.Add((line, product, variant, name, sku, unitPrice));
        }

        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var totalsResult = SaleCalculator.CalculateSale(lineInputs, org.TaxPercent);
        if (!totalsResult.IsSuccess)
            return totalsResult.Error!.ToHttpResult();

        var totals = totalsResult.Value!;
        var paymentInputs = request.Payments!
            .Select(p => new PaymentInput(p.Method.Trim(), p.Amount))
            .ToList();
        var paymentResult = PaymentValidation.Validate(paymentInputs, totals.GrandTotal);
        if (!paymentResult.IsSuccess)
            return paymentResult.Error!.ToHttpResult();

        var completedAt = clock.UtcNow;
        var sale = new Sale
        {
            OrganizationId = orgId,
            BranchId = branchId,
            CashierUserId = userId,
            Status = SaleStatuses.Completed,
            Subtotal = totals.Subtotal,
            TaxTotal = totals.TaxTotal,
            GrandTotal = totals.GrandTotal,
            TaxLabel = org.TaxLabel,
            TaxPercent = org.TaxPercent,
            CompletedAt = completedAt,
            CreatedAt = completedAt,
            UpdatedAt = completedAt,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Sales.Add(sale);

        for (var i = 0; i < resolvedLines.Count; i++)
        {
            var (lineReq, product, _, name, sku, unitPrice) = resolvedLines[i];
            var lineTotals = totals.Lines[i];

            sale.Lines.Add(new SaleLine
            {
                OrganizationId = orgId,
                LineNumber = i + 1,
                ProductId = product.Id,
                ProductVariantId = lineReq.ProductVariantId,
                ProductName = name,
                Sku = sku,
                Quantity = lineReq.Quantity,
                UnitPrice = unitPrice,
                IsTaxable = product.IsTaxable,
                LineSubtotal = lineTotals.LineSubtotal,
                TaxAmount = lineTotals.TaxAmount,
                LineTotal = lineTotals.LineTotal,
            });

            if (!product.TrackStock)
                continue;

            var stockError = await ApplySaleStockAsync(
                db,
                clock,
                orgId,
                branchId,
                userId,
                sale.Id,
                product,
                lineReq,
                ct);
            if (stockError is not null)
                return stockError.ToHttpResult();
        }

        foreach (var payment in paymentInputs)
        {
            sale.Payments.Add(new SalePayment
            {
                OrganizationId = orgId,
                Method = payment.Method,
                Amount = MoneyRounding.ToDisplay(payment.Amount),
            });
            await paymentProvider.RecordManualAsync(sale.Id, payment.Method, payment.Amount, ct);
        }

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "sale.complete",
            EntityType = nameof(Sale),
            EntityId = sale.Id,
            Details = $"Branch {branchId}; lines={sale.Lines.Count}; total={sale.GrandTotal}",
            CreatedAt = completedAt,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainError.Conflict(
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the sale.")
                .ToHttpResult();
        }

        return Results.Created($"/api/sales/{sale.Id}", ToResponse(sale));
    }

    private static async Task<IResult> GetById(
        Guid saleId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        _ = tenant.RequireOrganizationId();
        var sale = await db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        return sale is null
            ? DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult()
            : Results.Ok(ToResponse(sale));
    }

    private static async Task<IResult> GetReceipt(
        Guid saleId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var sale = await db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        if (sale is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        var organization = await db.Organizations.AsNoTracking()
            .SingleAsync(o => o.Id == orgId, ct);
        var branch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == sale.BranchId, ct);
        if (branch is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        var cashier = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == sale.CashierUserId, ct);
        var cashierEmail = cashier?.Email ?? string.Empty;

        return Results.Ok(OperationalReceiptMapper.FromSale(sale, organization, branch, cashierEmail));
    }

    private static async Task<IResult> Void(
        Guid saleId,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();
        var role = tenant.Role ?? string.Empty;
        var now = clock.UtcNow;

        var sale = await db.Sales
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        if (sale is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        if (sale.BranchId != tenant.BranchId!.Value)
        {
            return DomainError.Unprocessable(
                    "sale.wrong_branch",
                    "Switch to the sale's branch before voiding.")
                .ToHttpResult();
        }

        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var authError = VoidAuthorization.Authorize(
            role,
            userId,
            sale.CashierUserId,
            sale.CompletedAt,
            now,
            org.AllowCashierSameDayVoid);
        if (authError is not null)
            return authError.ToHttpResult();

        var statusResult = VoidReversal.MarkVoided(sale.Status);
        if (!statusResult.IsSuccess)
            return statusResult.Error!.ToHttpResult();

        var saleMovements = await db.StockMovements
            .Where(m => m.SaleId == sale.Id && m.Type == StockMovementType.Sale)
            .ToListAsync(ct);

        var saleEffects = saleMovements
            .Select(m => new SaleStockEffect(m.ProductId, m.ProductVariantId, m.LotId, m.QuantityDelta))
            .ToList();
        var restorationsResult = VoidReversal.BuildRestorations(saleEffects);
        if (!restorationsResult.IsSuccess)
            return restorationsResult.Error!.ToHttpResult();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var restoration in restorationsResult.Value!)
        {
            if (restoration.LotId is { } lotId)
            {
                var lot = await db.Lots.FirstOrDefaultAsync(
                    l => l.Id == lotId && l.BranchId == sale.BranchId, ct);
                if (lot is null)
                {
                    return DomainError.NotFound("lot.not_found", "Lot was not found.")
                        .ToHttpResult();
                }

                lot.Quantity += restoration.QuantityDelta;
                lot.UpdatedAt = now;
            }

            var (_, stockError) = await StockLedger.ApplyAsync(
                db,
                clock,
                orgId,
                sale.BranchId,
                userId,
                restoration.ProductId,
                restoration.ProductVariantId,
                restoration.QuantityDelta,
                StockMovementType.SaleVoid,
                reason: null,
                goodsReceiptId: null,
                saleId: sale.Id,
                lotId: restoration.LotId,
                stockTransferId: null,
                ct);
            if (stockError is not null)
                return stockError.ToHttpResult();
        }

        sale.Status = statusResult.Value!;
        sale.VoidedAt = now;
        sale.VoidedByUserId = userId;
        sale.UpdatedAt = now;

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "sale.void",
            EntityType = nameof(Sale),
            EntityId = sale.Id,
            Details = $"Branch {sale.BranchId}; total={sale.GrandTotal}",
            CreatedAt = now,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainError.Conflict(
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the void.")
                .ToHttpResult();
        }

        return Results.Ok(ToResponse(sale));
    }

    private static async Task<DomainError?> ApplySaleStockAsync(
        AppDbContext db,
        IClock clock,
        Guid organizationId,
        Guid branchId,
        Guid actorUserId,
        Guid saleId,
        Product product,
        CompleteSaleLineRequest line,
        CancellationToken ct)
    {
        if (product.TrackExpiry)
        {
            IReadOnlyList<LotAllocation> allocations;
            if (line.LotId is { } explicitLotId)
            {
                var lot = await db.Lots.FirstOrDefaultAsync(
                    l => l.Id == explicitLotId && l.BranchId == branchId, ct);
                if (lot is null)
                    return DomainError.NotFound("lot.not_found", "Lot was not found.");

                if (lot.ProductId != line.ProductId || lot.ProductVariantId != line.ProductVariantId)
                {
                    return DomainError.Unprocessable(
                        "sale.lot_mismatch",
                        "Lot does not match the sale line product.");
                }

                if (lot.Quantity < line.Quantity)
                {
                    return DomainError.Unprocessable(
                        "stock.insufficient",
                        "Lot quantity is insufficient for the sale.");
                }

                allocations = [new LotAllocation(lot.Id, line.Quantity)];
            }
            else
            {
                var available = await db.Lots
                    .Where(l => l.BranchId == branchId
                                && l.ProductId == line.ProductId
                                && l.ProductVariantId == line.ProductVariantId
                                && l.Quantity > 0m)
                    .Select(l => new LotQuantity(l.Id, l.ExpiryDate, l.Quantity))
                    .ToListAsync(ct);

                var allocate = FefoAllocator.Allocate(available, line.Quantity);
                if (!allocate.IsSuccess)
                    return allocate.Error!;

                allocations = allocate.Value!;
            }

            foreach (var allocation in allocations)
            {
                var lot = await db.Lots.FirstAsync(l => l.Id == allocation.LotId, ct);
                lot.Quantity -= allocation.Quantity;
                lot.UpdatedAt = clock.UtcNow;

                var (_, stockError) = await StockLedger.ApplyAsync(
                    db,
                    clock,
                    organizationId,
                    branchId,
                    actorUserId,
                    line.ProductId,
                    line.ProductVariantId,
                    -allocation.Quantity,
                    StockMovementType.Sale,
                    reason: null,
                    goodsReceiptId: null,
                    saleId: saleId,
                    lotId: allocation.LotId,
                    stockTransferId: null,
                    ct);
                if (stockError is not null)
                    return stockError;
            }

            return null;
        }

        var (_, error) = await StockLedger.ApplyAsync(
            db,
            clock,
            organizationId,
            branchId,
            actorUserId,
            line.ProductId,
            line.ProductVariantId,
            -line.Quantity,
            StockMovementType.Sale,
            reason: null,
            goodsReceiptId: null,
            saleId: saleId,
            lotId: null,
            stockTransferId: null,
            ct);
        return error;
    }

    private static SaleResponse ToResponse(Sale sale) =>
        new(
            sale.Id,
            sale.BranchId,
            sale.CashierUserId,
            sale.Status,
            sale.Subtotal,
            sale.TaxTotal,
            sale.GrandTotal,
            sale.TaxLabel,
            sale.TaxPercent,
            sale.CompletedAt,
            sale.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new SaleLineResponse(
                    l.Id,
                    l.LineNumber,
                    l.ProductId,
                    l.ProductVariantId,
                    l.ProductName,
                    l.Sku,
                    l.Quantity,
                    l.UnitPrice,
                    l.IsTaxable,
                    l.LineSubtotal,
                    l.TaxAmount,
                    l.LineTotal))
                .ToList(),
            sale.Payments
                .Select(p => new SalePaymentResponse(p.Id, p.Method, p.Amount))
                .ToList());

    private static IResult? RequireActiveBranch(ITenantContext tenant) =>
        tenant.BranchId is null
            ? DomainError.Validation(
                    "An active branch is required.",
                    new Dictionary<string, string[]>
                    {
                        ["BranchId"] = ["Select a branch before completing a sale."],
                    })
                .ToHttpResult()
            : null;
}
