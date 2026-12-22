using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Payments;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Inventory;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Sales;

internal static class SaleCompleter
{
    public static async Task<Result<Sale>> CompleteAsync(
        AppDbContext db,
        IClock clock,
        IPaymentProvider paymentProvider,
        Guid organizationId,
        Guid branchId,
        Guid cashierUserId,
        Guid saleId,
        DateTimeOffset completedAt,
        Guid? customerId,
        IReadOnlyList<CompleteSaleLineRequest> lines,
        IReadOnlyList<CompleteSalePaymentRequest> payments,
        string auditAction,
        CancellationToken ct)
    {
        if (customerId is { } linkedCustomerId)
        {
            var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == linkedCustomerId, ct);
            if (customer is null)
            {
                return Result<Sale>.Failure(
                    DomainError.NotFound("customer.not_found", "Customer was not found."));
            }

            if (!customer.IsActive)
            {
                return Result<Sale>.Failure(
                    DomainError.Unprocessable(
                        "customer.inactive",
                        "Cannot link an inactive customer to a sale."));
            }
        }

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var variantIds = lines
            .Where(l => l.ProductVariantId is not null)
            .Select(l => l.ProductVariantId!.Value)
            .Distinct()
            .ToList();
        var variants = variantIds.Count == 0
            ? new Dictionary<Guid, ProductVariant>()
            : await db.ProductVariants
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, ct);

        var lineInputs = new List<SaleLineInput>(lines.Count);
        var resolvedLines = new List<(CompleteSaleLineRequest Request, Product Product, string Name, string Sku, decimal UnitPrice)>(
            lines.Count);

        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                return Result<Sale>.Failure(
                    DomainError.NotFound("product.not_found", "Product was not found."));
            }

            if (!product.IsActive)
            {
                return Result<Sale>.Failure(
                    DomainError.Unprocessable(
                        "product.inactive",
                        "Cannot sell an inactive product."));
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
                    return Result<Sale>.Failure(
                        DomainError.NotFound("variant.not_found", "Product variant was not found."));
                }

                if (!variant.IsActive)
                {
                    return Result<Sale>.Failure(
                        DomainError.Unprocessable(
                            "variant.inactive",
                            "Cannot sell an inactive product variant."));
                }

                name = $"{product.Name} — {variant.Name}";
                sku = variant.Sku;
                unitPrice = variant.Price;
            }

            lineInputs.Add(new SaleLineInput(line.Quantity, unitPrice, product.IsTaxable));
            resolvedLines.Add((line, product, name, sku, unitPrice));
        }

        var org = await db.Organizations.SingleAsync(o => o.Id == organizationId, ct);
        var totalsResult = SaleCalculator.CalculateSale(lineInputs, org.TaxPercent);
        if (!totalsResult.IsSuccess)
            return Result<Sale>.Failure(totalsResult.Error!);

        var totals = totalsResult.Value!;
        var paymentInputs = payments
            .Select(p => new PaymentInput(p.Method.Trim(), p.Amount))
            .ToList();
        var paymentResult = PaymentValidation.Validate(paymentInputs, totals.GrandTotal);
        if (!paymentResult.IsSuccess)
            return Result<Sale>.Failure(paymentResult.Error!);

        var now = clock.UtcNow;
        var sale = new Sale
        {
            Id = saleId,
            OrganizationId = organizationId,
            BranchId = branchId,
            CashierUserId = cashierUserId,
            CustomerId = customerId,
            Status = SaleStatuses.Completed,
            Subtotal = totals.Subtotal,
            TaxTotal = totals.TaxTotal,
            GrandTotal = totals.GrandTotal,
            TaxLabel = org.TaxLabel,
            TaxPercent = org.TaxPercent,
            CompletedAt = completedAt,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Sales.Add(sale);

        for (var i = 0; i < resolvedLines.Count; i++)
        {
            var (lineReq, product, name, sku, unitPrice) = resolvedLines[i];
            var lineTotals = totals.Lines[i];

            sale.Lines.Add(new SaleLine
            {
                OrganizationId = organizationId,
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
                organizationId,
                branchId,
                cashierUserId,
                sale.Id,
                product,
                lineReq,
                ct);
            if (stockError is not null)
                return Result<Sale>.Failure(stockError);
        }

        foreach (var payment in paymentInputs)
        {
            sale.Payments.Add(new SalePayment
            {
                OrganizationId = organizationId,
                Method = payment.Method,
                Amount = MoneyRounding.ToDisplay(payment.Amount),
            });
            await paymentProvider.RecordManualAsync(sale.Id, payment.Method, payment.Amount, ct);
        }

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = organizationId,
            ActorUserId = cashierUserId,
            Action = auditAction,
            EntityType = nameof(Sale),
            EntityId = sale.Id,
            Details = $"Branch {branchId}; lines={sale.Lines.Count}; total={sale.GrandTotal}",
            CreatedAt = now,
        });

        return Result<Sale>.Success(sale);
    }

    public static async Task<DomainError?> ApplySaleStockAsync(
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
}
