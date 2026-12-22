using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Persistence.Seeding;

public sealed class DemoOrgSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    IClock clock)
{
    private static readonly SemaphoreSlim Mutex = new(1, 1);

    public async Task EnsureSeededAsync(bool forceReset = false, CancellationToken cancellationToken = default)
    {
        await Mutex.WaitAsync(cancellationToken);
        try
        {
            var orgId = DemoSeedConstants.OrganizationId;
            var exists = await db.Organizations.IgnoreQueryFilters()
                .AnyAsync(o => o.Id == orgId, cancellationToken);

            if (exists && !forceReset)
                return;

            if (exists && forceReset)
                await WipeSnapshotAsync(orgId, cancellationToken);

            if (!exists)
                await CreateOrgStructureAsync(cancellationToken);
            else
                await ResetOrgSettingsAsync(orgId, cancellationToken);

            await SeedSnapshotAsync(cancellationToken);
        }
        finally
        {
            Mutex.Release();
        }
    }

    private async Task CreateOrgStructureAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var org = new Organization
        {
            Id = DemoSeedConstants.OrganizationId,
            Name = DemoSeedConstants.OrganizationName,
            CurrencyCode = "PHP",
            Address = "123 Recto Ave, Manila",
            TaxLabel = "VAT",
            TaxPercent = 12m,
            AccentColorHex = "#1B6B43",
            LowStockDefaultThreshold = 5,
            ExpiryWarnWithinDays = 30,
            LoyaltyEnabled = true,
            LoyaltyPointsPerCurrencyUnit = 1m,
            LoyaltyCurrencyPerPoint = 0.01m,
            AllowCashierSameDayVoid = false,
            PurchaseOrderPrefix = "PO-",
            UpdateProductCostOnReceive = true,
            IsDemo = true,
            ReceiptHeader = "Tindafy Demo Botika — operational receipt (not BIR-certified)",
            ReceiptFooter = "Thank you! OTC/sundries demo — not a licensed pharmacy system.",
            CreatedAt = now,
            UpdatedAt = now,
        };

        var branches = new[]
        {
            new Branch
            {
                Id = DemoSeedConstants.MainBranchId,
                OrganizationId = org.Id,
                Name = "Main",
                Code = "MAIN",
                IsActive = true,
            },
            new Branch
            {
                Id = DemoSeedConstants.QuiapoBranchId,
                OrganizationId = org.Id,
                Name = "Quiapo",
                Code = "QUI",
                IsActive = true,
            },
            new Branch
            {
                Id = DemoSeedConstants.CubaoBranchId,
                OrganizationId = org.Id,
                Name = "Cubao",
                Code = "CUB",
                IsActive = true,
            },
        };

        db.Organizations.Add(org);
        db.Branches.AddRange(branches);
        await db.SaveChangesAsync(ct);

        foreach (var (role, account) in DemoSeedConstants.RoleAccounts)
            await EnsureUserAsync(account.UserId, account.Email, role, ct);

        foreach (var account in DemoSeedConstants.RoleAccounts.Values)
        {
            foreach (var branch in branches)
            {
                db.UserBranches.Add(new UserBranch
                {
                    UserId = account.UserId,
                    BranchId = branch.Id,
                    OrganizationId = org.Id,
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureUserAsync(Guid userId, string email, string role, CancellationToken ct)
    {
        var existing = await db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (existing is not null)
            return;

        var user = new AppUser
        {
            Id = userId,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            OrganizationId = DemoSeedConstants.OrganizationId,
            Role = role,
            IsActive = true,
        };

        var created = await userManager.CreateAsync(user, DemoSeedConstants.DemoPassword);
        if (!created.Succeeded)
            throw new InvalidOperationException(
                $"Failed to create demo user {email}: {string.Join("; ", created.Errors.Select(e => e.Description))}");
    }

    private async Task ResetOrgSettingsAsync(Guid orgId, CancellationToken ct)
    {
        var org = await db.Organizations.IgnoreQueryFilters().SingleAsync(o => o.Id == orgId, ct);
        org.Name = DemoSeedConstants.OrganizationName;
        org.CurrencyCode = "PHP";
        org.Address = "123 Recto Ave, Manila";
        org.TaxLabel = "VAT";
        org.TaxPercent = 12m;
        org.AccentColorHex = "#1B6B43";
        org.LowStockDefaultThreshold = 5;
        org.ExpiryWarnWithinDays = 30;
        org.LoyaltyEnabled = true;
        org.LoyaltyPointsPerCurrencyUnit = 1m;
        org.LoyaltyCurrencyPerPoint = 0.01m;
        org.AllowCashierSameDayVoid = false;
        org.PurchaseOrderPrefix = "PO-";
        org.UpdateProductCostOnReceive = true;
        org.IsDemo = true;
        org.ReceiptHeader = "Tindafy Demo Botika — operational receipt (not BIR-certified)";
        org.ReceiptFooter = "Thank you! OTC/sundries demo — not a licensed pharmacy system.";
        org.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private async Task WipeSnapshotAsync(Guid orgId, CancellationToken ct)
    {
        await db.SaleSyncBatchItems.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.SaleSyncBatches.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.LoyaltyLedgerEntries.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.StockMovements.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.SalePayments.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.SaleLines.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.Sales.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.CrmTasks.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.LoyaltyAccounts.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.Customers.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.StockTransferLines.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.StockTransfers.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.GoodsReceiptLines.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.GoodsReceipts.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.PurchaseOrderLines.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.PurchaseOrders.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.PurchaseOrderCounters.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.Lots.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.StockItems.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.ProductVariants.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.Products.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.Suppliers.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.AuditEntries.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.DemoEmailMessages.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
        await db.RefreshTokens.IgnoreQueryFilters().Where(x => x.OrganizationId == orgId).ExecuteDeleteAsync(ct);
    }

    private async Task SeedSnapshotAsync(CancellationToken ct)
    {
        var orgId = DemoSeedConstants.OrganizationId;
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var supplierPharma = new Supplier
        {
            Id = Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd1"),
            OrganizationId = orgId,
            Name = "MedSupply PH",
            Phone = "+63 2 8888 1000",
            Email = "orders@medsupply.ph",
            Address = "Makati CBD",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var supplierSundry = new Supplier
        {
            Id = Guid.Parse("dddddddd-dddd-dddd-dddd-ddddddddddd2"),
            OrganizationId = orgId,
            Name = "Daily Care Trading",
            Phone = "+63 2 8888 2000",
            Email = "sales@dailycare.ph",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Suppliers.AddRange(supplierPharma, supplierSundry);

        var biogesic = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee1", "Biogesic 500mg", "OTC-BIO-500", "OTC", 8.50m, 5.00m, trackExpiry: true);
        var neozep = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee2", "Neozep Forte", "OTC-NEO-F", "OTC", 10.00m, 6.00m, trackExpiry: true);
        var alcohol = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee3", "Alcohol 70% 500ml", "SUN-ALC-500", "Sundries", 65.00m, 40.00m, trackExpiry: false);
        var bandaid = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee4", "Band-Aid Assorted", "SUN-BA-01", "Sundries", 45.00m, 28.00m, trackExpiry: false);
        var ascor = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee5", "Ascorbic Acid 500mg", "OTC-ASC-500", "Vitamins", 6.00m, 3.50m, trackExpiry: true);
        var cotton = Product(orgId, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee6", "Cotton Balls 100s", "SUN-COT-100", "Sundries", 35.00m, 20.00m, trackExpiry: false);
        db.Products.AddRange(biogesic, neozep, alcohol, bandaid, ascor, cotton);

        var main = DemoSeedConstants.MainBranchId;
        var quiapo = DemoSeedConstants.QuiapoBranchId;
        var cubao = DemoSeedConstants.CubaoBranchId;

        var stock = new List<StockItem>();
        void AddStock(Guid productId, Guid branchId, decimal qty, string idSuffix)
        {
            stock.Add(new StockItem
            {
                Id = Guid.Parse($"ffffffff-ffff-ffff-ffff-ffffffffff{idSuffix}"),
                OrganizationId = orgId,
                BranchId = branchId,
                ProductId = productId,
                QuantityOnHand = qty,
                UpdatedAt = now,
            });
        }

        AddStock(biogesic.Id, main, 120m, "01");
        AddStock(biogesic.Id, quiapo, 40m, "02");
        AddStock(neozep.Id, main, 80m, "03");
        AddStock(alcohol.Id, main, 25m, "04");
        AddStock(alcohol.Id, cubao, 10m, "05");
        AddStock(bandaid.Id, main, 35m, "06");
        AddStock(ascor.Id, main, 200m, "07");
        AddStock(ascor.Id, quiapo, 50m, "08");
        AddStock(cotton.Id, main, 18m, "09");
        db.StockItems.AddRange(stock);

        var lotNear = new Lot
        {
            Id = Guid.Parse("12121212-1212-1212-1212-121212121201"),
            OrganizationId = orgId,
            BranchId = main,
            ProductId = biogesic.Id,
            LotCode = "BIO-NEAR",
            ExpiryDate = today.AddDays(20),
            Quantity = 40m,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var lotFar = new Lot
        {
            Id = Guid.Parse("12121212-1212-1212-1212-121212121202"),
            OrganizationId = orgId,
            BranchId = main,
            ProductId = biogesic.Id,
            LotCode = "BIO-FAR",
            ExpiryDate = today.AddMonths(14),
            Quantity = 80m,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var lotNeo = new Lot
        {
            Id = Guid.Parse("12121212-1212-1212-1212-121212121203"),
            OrganizationId = orgId,
            BranchId = main,
            ProductId = neozep.Id,
            LotCode = "NEO-A1",
            ExpiryDate = today.AddMonths(8),
            Quantity = 80m,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var lotAsc = new Lot
        {
            Id = Guid.Parse("12121212-1212-1212-1212-121212121204"),
            OrganizationId = orgId,
            BranchId = main,
            ProductId = ascor.Id,
            LotCode = "ASC-01",
            ExpiryDate = today.AddDays(45),
            Quantity = 200m,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Lots.AddRange(lotNear, lotFar, lotNeo, lotAsc);

        var poDraft = new PurchaseOrder
        {
            Id = Guid.Parse("13131313-1313-1313-1313-131313131301"),
            OrganizationId = orgId,
            SupplierId = supplierPharma.Id,
            BranchId = main,
            Number = "PO-2026-0001",
            Status = PurchaseOrderStatuses.Draft,
            ExpectedDate = today.AddDays(7),
            Notes = "Restock cold meds",
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now.AddDays(-2),
            Lines =
            [
                new PurchaseOrderLine
                {
                    Id = Guid.Parse("14141414-1414-1414-1414-141414141401"),
                    OrganizationId = orgId,
                    LineNumber = 1,
                    ProductId = neozep.Id,
                    OrderedQty = 100m,
                    UnitCost = 6.00m,
                },
            ],
        };
        var poOrdered = new PurchaseOrder
        {
            Id = Guid.Parse("13131313-1313-1313-1313-131313131302"),
            OrganizationId = orgId,
            SupplierId = supplierSundry.Id,
            BranchId = cubao,
            Number = "PO-2026-0002",
            Status = PurchaseOrderStatuses.Ordered,
            ExpectedDate = today.AddDays(3),
            OrderedAt = now.AddDays(-1),
            CreatedAt = now.AddDays(-3),
            UpdatedAt = now.AddDays(-1),
            Lines =
            [
                new PurchaseOrderLine
                {
                    Id = Guid.Parse("14141414-1414-1414-1414-141414141402"),
                    OrganizationId = orgId,
                    LineNumber = 1,
                    ProductId = alcohol.Id,
                    OrderedQty = 24m,
                    UnitCost = 40.00m,
                },
            ],
        };
        var poPartialLineId = Guid.Parse("14141414-1414-1414-1414-141414141403");
        var poPartial = new PurchaseOrder
        {
            Id = Guid.Parse("13131313-1313-1313-1313-131313131303"),
            OrganizationId = orgId,
            SupplierId = supplierPharma.Id,
            BranchId = main,
            Number = "PO-2026-0003",
            Status = PurchaseOrderStatuses.PartiallyReceived,
            ExpectedDate = today.AddDays(-2),
            OrderedAt = now.AddDays(-10),
            CreatedAt = now.AddDays(-12),
            UpdatedAt = now.AddDays(-5),
            Lines =
            [
                new PurchaseOrderLine
                {
                    Id = poPartialLineId,
                    OrganizationId = orgId,
                    LineNumber = 1,
                    ProductId = ascor.Id,
                    OrderedQty = 300m,
                    UnitCost = 3.50m,
                    ReceivedQty = 200m,
                },
            ],
        };
        db.PurchaseOrders.AddRange(poDraft, poOrdered, poPartial);
        db.PurchaseOrderCounters.Add(new PurchaseOrderCounter
        {
            OrganizationId = orgId,
            Year = now.Year,
            LastValue = 3,
        });

        var receipt = new GoodsReceipt
        {
            Id = Guid.Parse("15151515-1515-1515-1515-151515151501"),
            OrganizationId = orgId,
            PurchaseOrderId = poPartial.Id,
            BranchId = main,
            SupplierInvoiceRef = "DR-7781",
            ReceivedAt = now.AddDays(-5),
            ReceivedByUserId = DemoSeedConstants.InventoryUserId,
            CreatedAt = now.AddDays(-5),
            Lines =
            [
                new GoodsReceiptLine
                {
                    Id = Guid.Parse("16161616-1616-1616-1616-161616161601"),
                    OrganizationId = orgId,
                    PurchaseOrderLineId = poPartialLineId,
                    ProductId = ascor.Id,
                    Quantity = 200m,
                    UnitCost = 3.50m,
                    LotCode = "ASC-01",
                    ExpiryDate = lotAsc.ExpiryDate,
                    LotId = lotAsc.Id,
                },
            ],
        };
        db.GoodsReceipts.Add(receipt);

        db.StockMovements.Add(new StockMovement
        {
            Id = Guid.Parse("17171717-1717-1717-1717-171717171701"),
            OrganizationId = orgId,
            BranchId = main,
            StockItemId = stock.First(s => s.ProductId == ascor.Id && s.BranchId == main).Id,
            ProductId = ascor.Id,
            Type = StockMovementType.PoReceive,
            QuantityDelta = 200m,
            QuantityAfter = 200m,
            ActorUserId = DemoSeedConstants.InventoryUserId,
            GoodsReceiptId = receipt.Id,
            LotId = lotAsc.Id,
            CreatedAt = now.AddDays(-5),
        });

        var customer = new Customer
        {
            Id = Guid.Parse("18181818-1818-1818-1818-181818181801"),
            OrganizationId = orgId,
            Name = "Maria Santos",
            Phone = "+63 917 000 1111",
            Notes = "Regular Quiapo walk-in",
            IsActive = true,
            CreatedAt = now.AddDays(-30),
            UpdatedAt = now.AddDays(-1),
        };
        var customer2 = new Customer
        {
            Id = Guid.Parse("18181818-1818-1818-1818-181818181802"),
            OrganizationId = orgId,
            Name = "Juan Dela Cruz",
            Phone = "+63 918 000 2222",
            IsActive = true,
            CreatedAt = now.AddDays(-14),
            UpdatedAt = now.AddDays(-14),
        };
        db.Customers.AddRange(customer, customer2);

        var loyalty = new LoyaltyAccount
        {
            Id = Guid.Parse("19191919-1919-1919-1919-191919191901"),
            OrganizationId = orgId,
            CustomerId = customer.Id,
            Balance = 120m,
            CreatedAt = now.AddDays(-20),
            UpdatedAt = now.AddDays(-1),
        };
        db.LoyaltyAccounts.Add(loyalty);
        db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
        {
            Id = Guid.Parse("1a1a1a1a-1a1a-1a1a-1a1a-1a1a1a1a1a01"),
            OrganizationId = orgId,
            LoyaltyAccountId = loyalty.Id,
            CustomerId = customer.Id,
            EntryType = "Earn",
            Points = 120m,
            BalanceAfter = 120m,
            Note = "Opening demo balance",
            CreatedByUserId = DemoSeedConstants.OwnerUserId,
            CreatedAt = now.AddDays(-20),
        });

        db.CrmTasks.AddRange(
            new CrmTask
            {
                Id = Guid.Parse("1b1b1b1b-1b1b-1b1b-1b1b-1b1b1b1b1b01"),
                OrganizationId = orgId,
                CustomerId = customer.Id,
                Title = "Follow up on vitamin restock preference",
                Notes = "Prefers Ascorbic Acid 500mg",
                DueDate = today.AddDays(2),
                Status = "Open",
                CreatedByUserId = DemoSeedConstants.ManagerUserId,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1),
            },
            new CrmTask
            {
                Id = Guid.Parse("1b1b1b1b-1b1b-1b1b-1b1b-1b1b1b1b1b02"),
                OrganizationId = orgId,
                CustomerId = customer2.Id,
                Title = "Invite to loyalty program",
                DueDate = today.AddDays(-1),
                Status = "Open",
                CreatedByUserId = DemoSeedConstants.CashierUserId,
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3),
            });

        var saleCompletedAt = now.AddDays(-1);
        var saleId = Guid.Parse("1c1c1c1c-1c1c-1c1c-1c1c-1c1c1c1c1c01");
        var lineSubtotal = 17.00m;
        var taxAmount = Math.Round(lineSubtotal * 0.12m, 2, MidpointRounding.AwayFromZero);
        var lineTotal = lineSubtotal + taxAmount;
        var sale = new Sale
        {
            Id = saleId,
            OrganizationId = orgId,
            BranchId = main,
            CashierUserId = DemoSeedConstants.CashierUserId,
            CustomerId = customer.Id,
            Status = SaleStatuses.Completed,
            Subtotal = lineSubtotal,
            TaxTotal = taxAmount,
            GrandTotal = lineTotal,
            TaxLabel = "VAT",
            TaxPercent = 12m,
            CompletedAt = saleCompletedAt,
            CreatedAt = saleCompletedAt,
            UpdatedAt = saleCompletedAt,
            Lines =
            [
                new SaleLine
                {
                    Id = Guid.Parse("1d1d1d1d-1d1d-1d1d-1d1d-1d1d1d1d1d01"),
                    OrganizationId = orgId,
                    LineNumber = 1,
                    ProductId = biogesic.Id,
                    ProductName = biogesic.Name,
                    Sku = biogesic.Sku,
                    Quantity = 2m,
                    UnitPrice = 8.50m,
                    IsTaxable = true,
                    LineSubtotal = lineSubtotal,
                    TaxAmount = taxAmount,
                    LineTotal = lineTotal,
                },
            ],
            Payments =
            [
                new SalePayment
                {
                    Id = Guid.Parse("1e1e1e1e-1e1e-1e1e-1e1e-1e1e1e1e1e01"),
                    OrganizationId = orgId,
                    Method = "Cash",
                    Amount = lineTotal,
                },
            ],
        };
        db.Sales.Add(sale);

        var biogesicMain = stock.First(s => s.ProductId == biogesic.Id && s.BranchId == main);
        db.StockMovements.Add(new StockMovement
        {
            Id = Guid.Parse("17171717-1717-1717-1717-171717171702"),
            OrganizationId = orgId,
            BranchId = main,
            StockItemId = biogesicMain.Id,
            ProductId = biogesic.Id,
            Type = StockMovementType.Sale,
            QuantityDelta = -2m,
            QuantityAfter = 118m,
            ActorUserId = DemoSeedConstants.CashierUserId,
            SaleId = saleId,
            LotId = lotNear.Id,
            CreatedAt = saleCompletedAt,
        });
        lotNear.Quantity = 38m;
        biogesicMain.QuantityOnHand = 118m;

        await db.SaveChangesAsync(ct);
    }

    private static Product Product(
        Guid orgId,
        string id,
        string name,
        string sku,
        string category,
        decimal price,
        decimal cost,
        bool trackExpiry) =>
        new()
        {
            Id = Guid.Parse(id),
            OrganizationId = orgId,
            Name = name,
            Sku = sku,
            Category = category,
            UnitOfMeasure = "pc",
            Price = price,
            Cost = cost,
            TrackStock = true,
            TrackExpiry = trackExpiry,
            IsTaxable = true,
            IsActive = true,
            MinimumStock = 10m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
}
