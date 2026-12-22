using System.Diagnostics;
using Npgsql;
using NpgsqlTypes;

namespace Tindafy.LegacyMigrator;

public sealed record MigrationOptions(
    string SqlFilePath,
    string PgConnectionString,
    Guid? OrganizationId,
    string? OrganizationName,
    bool CreateOrganization,
    string BranchCode,
    string BranchName,
    TimeZoneInfo SourceTimeZone,
    DateOnly LotCutoffDate,
    bool DryRun,
    bool Force);

public sealed class MigrationRunner
{
    private static readonly HashSet<string> TargetTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "securitysystemuser",
        "securitysystemrole",
        "securitysystemuserusers_securitysystemroleroles",
        "productcategory",
        "uom",
        "product",
        "stocksummary",
        "purchaseditem",
        "purchaseditemdetails",
        "solditem",
        "solditemdetails",
        "inventoryadjustment",
        "inventoryadjustmentdetails",
    };

    private sealed record LegacyUser(Guid Oid, string UserName, bool IsActive, bool IsDeleted);
    private sealed record LegacyProduct(
        long Id, string Name, string? Barcode, string? Category, string? Uom,
        decimal Cost, decimal Price, decimal? MinStock, string? Notes,
        bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
    private sealed record LegacyPo(long Id, DateTimeOffset Date, string? Remarks, bool IsVoid, Guid? CreatedBy, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
    private sealed record LegacyPoLine(long PoId, long ProductId, decimal Qty, decimal Cost, DateOnly? ExpiryDate);
    private sealed record LegacySale(long Id, DateTimeOffset Date, Guid? CreatedBy, bool IsVoid, Guid? VoidBy, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
    private sealed record LegacySaleLine(long SaleId, long ProductId, decimal Qty, decimal Price, decimal DiscountPct, bool IsVoid);
    private sealed record LegacyAdj(long Id, DateTimeOffset Date, Guid? CreatedBy, bool IsIncrease, string? Remarks, bool IsVoid);
    private sealed record LegacyAdjLine(long AdjId, long ProductId, decimal Qty);

    public static async Task RunAsync(MigrationOptions opt, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"Reading MySQL dump: {opt.SqlFilePath}");

        var categories = new Dictionary<long, string>();
        var uoms = new Dictionary<long, string>();
        var adminRoleIds = new HashSet<Guid>();
        var adminUserIds = new HashSet<Guid>();
        var legacyUsers = new List<LegacyUser>();
        var legacyProducts = new List<LegacyProduct>();
        var stockByLegacyProd = new Dictionary<long, decimal>();
        var legacyPos = new Dictionary<long, LegacyPo>();
        var legacyPoLines = new List<LegacyPoLine>();
        var legacySales = new Dictionary<long, LegacySale>();
        var legacySaleLines = new List<LegacySaleLine>();
        var legacyAdjs = new Dictionary<long, LegacyAdj>();
        var legacyAdjLines = new List<LegacyAdjLine>();

        var nowUtc = DateTimeOffset.UtcNow;

        foreach (var (table, v) in MysqlDumpReader.ReadRows(opt.SqlFilePath, TargetTables))
        {
            switch (table)
            {
                case "productcategory":
                    if (v.Length >= 6 && !string.IsNullOrWhiteSpace(v[5]))
                        categories[MysqlDumpReader.ParseLong(v[4])] = v[5]!.Trim();
                    break;

                case "uom":
                    if (v.Length >= 2 && !string.IsNullOrWhiteSpace(v[1]))
                        uoms[MysqlDumpReader.ParseLong(v[0])] = v[1]!.Trim();
                    break;

                case "securitysystemrole":
                    if (v.Length >= 6 && MysqlDumpReader.ParseBit(v[5]) && MysqlDumpReader.ParseGuid(v[0]) is { } roleId)
                        adminRoleIds.Add(roleId);
                    break;

                case "securitysystemuserusers_securitysystemroleroles":
                    // (Roles, Users, OID, OptimisticLockField)
                    if (v.Length >= 2 && MysqlDumpReader.ParseGuid(v[0]) is { } rId && MysqlDumpReader.ParseGuid(v[1]) is { } uId)
                    {
                        if (adminRoleIds.Contains(rId))
                            adminUserIds.Add(uId);
                    }
                    break;

                case "securitysystemuser":
                    if (v.Length >= 7 && MysqlDumpReader.ParseGuid(v[0]) is { } oid)
                    {
                        var uname = string.IsNullOrWhiteSpace(v[3]) ? $"legacy-{oid:N}"[..16] : v[3]!.Trim();
                        var active = MysqlDumpReader.ParseBit(v[4]);
                        var deleted = v[6] is not null;
                        legacyUsers.Add(new LegacyUser(oid, uname, active, deleted));
                    }
                    break;

                case "product":
                    if (v.Length >= 14)
                    {
                        var pid = MysqlDumpReader.ParseLong(v[4]);
                        var catId = MysqlDumpReader.ParseLong(v[5]);
                        var uomId = MysqlDumpReader.ParseLong(v[8]);
                        var name = string.IsNullOrWhiteSpace(v[6]) ? $"Legacy Product {pid}" : v[6]!.Trim();
                        var barcode = string.IsNullOrWhiteSpace(v[7]) ? null : v[7]!.Trim();
                        var cost = Math.Max(0m, Math.Round(MysqlDumpReader.ParseDecimal(v[10]), 4, MidpointRounding.AwayFromZero));
                        var price = Math.Max(0m, Math.Round(MysqlDumpReader.ParseDecimal(v[11]), 4, MidpointRounding.AwayFromZero));
                        decimal? minStock = v[12] is not null ? Math.Max(0m, Math.Round(MysqlDumpReader.ParseDecimal(v[12]), 3, MidpointRounding.AwayFromZero)) : null;
                        var notes = string.IsNullOrWhiteSpace(v[13]) ? null : Truncate(v[13]!.Trim(), 500);
                        var created = MysqlDumpReader.ParseLocalDateTime(v[1], opt.SourceTimeZone) ?? nowUtc;
                        var updated = MysqlDumpReader.ParseLocalDateTime(v[3], opt.SourceTimeZone) ?? created;
                        legacyProducts.Add(new LegacyProduct(
                            pid, Truncate(name, 200), barcode is null ? null : Truncate(barcode, 64),
                            categories.GetValueOrDefault(catId),
                            uoms.GetValueOrDefault(uomId),
                            cost, price, minStock, notes,
                            MysqlDumpReader.ParseBit(v[0]), created, updated));
                    }
                    break;

                case "stocksummary":
                    if (v.Length >= 3)
                    {
                        var pid = MysqlDumpReader.ParseLong(v[1]);
                        var qty = Math.Round(MysqlDumpReader.ParseDecimal(v[2]), 3, MidpointRounding.AwayFromZero);
                        stockByLegacyProd[pid] = qty;
                    }
                    break;

                case "purchaseditem":
                    if (v.Length >= 7)
                    {
                        var poId = MysqlDumpReader.ParseLong(v[3]);
                        var created = MysqlDumpReader.ParseLocalDateTime(v[0], opt.SourceTimeZone) ?? nowUtc;
                        var updated = MysqlDumpReader.ParseLocalDateTime(v[2], opt.SourceTimeZone) ?? created;
                        var date = MysqlDumpReader.ParseLocalDateTime(v[4], opt.SourceTimeZone) ?? created;
                        var remarks = string.IsNullOrWhiteSpace(v[5]) ? null : Truncate(v[5]!.Trim(), 2000);
                        legacyPos[poId] = new LegacyPo(poId, date, remarks, MysqlDumpReader.ParseBit(v[6]), MysqlDumpReader.ParseGuid(v[1]), created, updated);
                    }
                    break;

                case "purchaseditemdetails":
                    if (v.Length >= 7)
                    {
                        var poId = MysqlDumpReader.ParseLong(v[1]);
                        var prodId = MysqlDumpReader.ParseLong(v[3]);
                        var qty = Math.Round(MysqlDumpReader.ParseDecimal(v[4]), 3, MidpointRounding.AwayFromZero);
                        var cost = Math.Max(0m, Math.Round(MysqlDumpReader.ParseDecimal(v[5]), 4, MidpointRounding.AwayFromZero));
                        var exp = MysqlDumpReader.ParseDateOnly(v[6]);
                        if (poId > 0 && prodId > 0)
                            legacyPoLines.Add(new LegacyPoLine(poId, prodId, qty, cost, exp));
                    }
                    break;

                case "solditem":
                    if (v.Length >= 10)
                    {
                        var saleId = MysqlDumpReader.ParseLong(v[3]);
                        var created = MysqlDumpReader.ParseLocalDateTime(v[0], opt.SourceTimeZone) ?? nowUtc;
                        var updated = MysqlDumpReader.ParseLocalDateTime(v[2], opt.SourceTimeZone) ?? created;
                        var date = MysqlDumpReader.ParseLocalDateTime(v[4], opt.SourceTimeZone) ?? created;
                        legacySales[saleId] = new LegacySale(
                            saleId, date, MysqlDumpReader.ParseGuid(v[1]),
                            MysqlDumpReader.ParseBit(v[7]), MysqlDumpReader.ParseGuid(v[9]),
                            created, updated);
                    }
                    break;

                case "solditemdetails":
                    if (v.Length >= 13)
                    {
                        var saleId = MysqlDumpReader.ParseLong(v[1]);
                        var prodId = MysqlDumpReader.ParseLong(v[3]);
                        var qty = Math.Round(MysqlDumpReader.ParseDecimal(v[4]), 3, MidpointRounding.AwayFromZero);
                        var price = Math.Max(0m, Math.Round(MysqlDumpReader.ParseDecimal(v[6]), 4, MidpointRounding.AwayFromZero));
                        var disc = Math.Clamp(MysqlDumpReader.ParseDecimal(v[12]), 0m, 100m);
                        var isVoid = MysqlDumpReader.ParseBit(v[9]);
                        if (saleId > 0 && prodId > 0)
                            legacySaleLines.Add(new LegacySaleLine(saleId, prodId, qty, price, disc, isVoid));
                    }
                    break;

                case "inventoryadjustment":
                    if (v.Length >= 11)
                    {
                        var adjId = MysqlDumpReader.ParseLong(v[3]);
                        var created = MysqlDumpReader.ParseLocalDateTime(v[0], opt.SourceTimeZone) ?? nowUtc;
                        var date = MysqlDumpReader.ParseLocalDateTime(v[4], opt.SourceTimeZone) ?? created;
                        var remarks = string.IsNullOrWhiteSpace(v[9]) ? null : Truncate(v[9]!.Trim(), 500);
                        legacyAdjs[adjId] = new LegacyAdj(
                            adjId, date, MysqlDumpReader.ParseGuid(v[1]),
                            MysqlDumpReader.ParseBit(v[7]), remarks, MysqlDumpReader.ParseBit(v[10]));
                    }
                    break;

                case "inventoryadjustmentdetails":
                    if (v.Length >= 5)
                    {
                        var adjId = MysqlDumpReader.ParseLong(v[1]);
                        var prodId = MysqlDumpReader.ParseLong(v[3]);
                        var qty = Math.Round(MysqlDumpReader.ParseDecimal(v[4]), 3, MidpointRounding.AwayFromZero);
                        if (adjId > 0 && prodId > 0)
                            legacyAdjLines.Add(new LegacyAdjLine(adjId, prodId, qty));
                    }
                    break;
            }
        }

        Console.WriteLine($"Parsed dump in {sw.Elapsed.TotalSeconds:F1}s: " +
            $"{legacyUsers.Count} users, {legacyProducts.Count} products, {stockByLegacyProd.Count} stock rows, " +
            $"{legacyPos.Count} POs ({legacyPoLines.Count} lines), {legacySales.Count} sales ({legacySaleLines.Count} lines), " +
            $"{legacyAdjs.Count} adjustments ({legacyAdjLines.Count} lines).");

        if (opt.DryRun)
        {
            Console.WriteLine("Dry-run complete. No database changes made.");
            return;
        }

        await using var conn = new NpgsqlConnection(opt.PgConnectionString);
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // 1. Resolve or create Organization
        var orgId = await ResolveOrganizationAsync(conn, tx, opt, nowUtc, ct);

        // 2. Resolve or create Branch
        var branchId = await ResolveBranchAsync(conn, tx, orgId, opt, ct);

        // Guard against accidental double-import into the same branch
        if (!opt.Force)
        {
            await using var checkCmd = new NpgsqlCommand(
                "SELECT (SELECT COUNT(*) FROM \"Sales\" WHERE \"BranchId\" = @b) + (SELECT COUNT(*) FROM \"PurchaseOrders\" WHERE \"BranchId\" = @b)",
                conn, tx);
            checkCmd.Parameters.AddWithValue("b", branchId);
            var existingCount = Convert.ToInt64(await checkCmd.ExecuteScalarAsync(ct));
            if (existingCount > 0)
                throw new InvalidOperationException(
                    $"Branch '{opt.BranchCode}' already contains {existingCount:N0} sales/POs. Pass --force to import anyway.");
        }

        // 3. Users (AspNetUsers + UserBranches)
        var (userMap, fallbackUserId, usersCreated, usersReused) =
            await MigrateUsersAsync(conn, tx, orgId, branchId, legacyUsers, adminUserIds, ct);

        // 4. Products (deduplicated per Organization across branches by Barcode or normalized Name)
        var futureLotProdIds = legacyPoLines
            .Where(l => l.ExpiryDate.HasValue && l.ExpiryDate.Value >= opt.LotCutoffDate && legacyPos.TryGetValue(l.PoId, out var po) && !po.IsVoid)
            .Select(l => l.ProductId)
            .ToHashSet();

        var (prodMap, prodInfo, prodsCreated, prodsReused) =
            await MigrateProductsAsync(conn, tx, orgId, opt.BranchCode, legacyProducts, futureLotProdIds, ct);

        // 5. StockItems (per Branch)
        var stockItemByProd = await MigrateStockItemsAsync(conn, tx, orgId, branchId, prodMap, stockByLegacyProd, nowUtc, ct);

        // 6. Supplier ("Legacy / Historical Supplier" per Org)
        var supplierId = await ResolveLegacySupplierAsync(conn, tx, orgId, nowUtc, ct);

        // 7. PurchaseOrders + Lines + GoodsReceipts + Lines + Future Lots
        var (poCount, poLineCount, grCount, lotCount) = await MigratePurchaseOrdersAsync(
            conn, tx, orgId, branchId, opt.BranchCode, supplierId, fallbackUserId, userMap, prodMap,
            legacyPos, legacyPoLines, opt.LotCutoffDate, nowUtc, ct);

        // 8. Sales + SaleLines + SalePayments
        var (saleCount, voidSaleCount, saleLineCount, excludedVoidLines, totalRevenue) = await MigrateSalesAsync(
            conn, tx, orgId, branchId, fallbackUserId, userMap, prodMap, prodInfo,
            legacySales, legacySaleLines, ct);

        // 9. StockMovements (from InventoryAdjustments)
        var adjMovementCount = await MigrateAdjustmentsAsync(
            conn, tx, orgId, branchId, fallbackUserId, userMap, prodMap, stockItemByProd,
            legacyAdjs, legacyAdjLines, ct);

        await tx.CommitAsync(ct);

        Console.WriteLine();
        Console.WriteLine("=== MIGRATION COMPLETE ===");
        Console.WriteLine($"OrganizationId : {orgId}");
        Console.WriteLine($"Branch         : {opt.BranchCode} ({opt.BranchName}) [{branchId}]");
        Console.WriteLine($"Users          : {usersCreated:N0} created, {usersReused:N0} reused");
        Console.WriteLine($"Products       : {prodsCreated:N0} created, {prodsReused:N0} matched existing");
        Console.WriteLine($"StockItems     : {stockItemByProd.Count:N0}");
        Console.WriteLine($"PurchaseOrders : {poCount:N0} ({poLineCount:N0} lines), {grCount:N0} goods receipts, {lotCount:N0} future lots");
        Console.WriteLine($"Sales          : {saleCount:N0} ({voidSaleCount:N0} voided), {saleLineCount:N0} lines ({excludedVoidLines:N0} line-voids excluded)");
        Console.WriteLine($"Live Revenue   : PHP {totalRevenue:N2}");
        Console.WriteLine($"Adjustments    : {adjMovementCount:N0} stock movements");
        Console.WriteLine($"Total time     : {sw.Elapsed.TotalSeconds:F1}s");
    }

    private static async Task<Guid> ResolveOrganizationAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, MigrationOptions opt, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (opt.OrganizationId is { } id)
        {
            await using var cmd = new NpgsqlCommand("SELECT \"Id\" FROM \"Organizations\" WHERE \"Id\" = @id", conn, tx);
            cmd.Parameters.AddWithValue("id", id);
            if (await cmd.ExecuteScalarAsync(ct) is Guid found)
                return found;
            throw new InvalidOperationException($"Organization {id} not found.");
        }

        if (!string.IsNullOrWhiteSpace(opt.OrganizationName))
        {
            await using var cmd = new NpgsqlCommand("SELECT \"Id\" FROM \"Organizations\" WHERE \"Name\" = @n LIMIT 1", conn, tx);
            cmd.Parameters.AddWithValue("n", opt.OrganizationName.Trim());
            if (await cmd.ExecuteScalarAsync(ct) is Guid found)
                return found;

            if (!opt.CreateOrganization)
                throw new InvalidOperationException($"Organization '{opt.OrganizationName}' not found. Pass --create-org to create it.");

            var newId = Guid.NewGuid();
            await using var ins = new NpgsqlCommand(
                """
                INSERT INTO "Organizations"
                  ("Id","Name","CurrencyCode","TaxLabel","TaxPercent","AccentColorHex",
                   "LowStockDefaultThreshold","ExpiryWarnWithinDays","LoyaltyEnabled",
                   "LoyaltyPointsPerCurrencyUnit","LoyaltyCurrencyPerPoint",
                   "AllowCashierSameDayVoid","PurchaseOrderPrefix","UpdateProductCostOnReceive",
                   "IsDemo","CreatedAt","UpdatedAt")
                VALUES
                  (@id,@name,'PHP','VAT',0,'#4F46E5',5,30,false,1,0.01,false,'PO-',true,false,@now,@now)
                """, conn, tx);
            ins.Parameters.AddWithValue("id", newId);
            ins.Parameters.AddWithValue("name", opt.OrganizationName.Trim());
            ins.Parameters.AddWithValue("now", nowUtc);
            await ins.ExecuteNonQueryAsync(ct);
            return newId;
        }

        // Default: use the single existing non-demo organization if there is exactly one
        await using var singleCmd = new NpgsqlCommand("SELECT \"Id\" FROM \"Organizations\" WHERE NOT \"IsDemo\" ORDER BY \"CreatedAt\" LIMIT 2", conn, tx);
        var ids = new List<Guid>();
        await using (var r = await singleCmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct)) ids.Add(r.GetGuid(0));
        }
        if (ids.Count == 1) return ids[0];
        throw new InvalidOperationException("Specify --org-id or --org-name (multiple or zero non-demo organizations found).");
    }

    private static async Task<Guid> ResolveBranchAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, MigrationOptions opt, CancellationToken ct)
    {
        var code = opt.BranchCode.Trim().ToUpperInvariant();
        await using var cmd = new NpgsqlCommand(
            "SELECT \"Id\" FROM \"Branches\" WHERE \"OrganizationId\" = @o AND \"Code\" = @c", conn, tx);
        cmd.Parameters.AddWithValue("o", orgId);
        cmd.Parameters.AddWithValue("c", code);
        if (await cmd.ExecuteScalarAsync(ct) is Guid existing)
            return existing;

        var newId = Guid.NewGuid();
        await using var ins = new NpgsqlCommand(
            "INSERT INTO \"Branches\" (\"Id\",\"OrganizationId\",\"Name\",\"Code\",\"IsActive\") VALUES (@id,@o,@n,@c,true)",
            conn, tx);
        ins.Parameters.AddWithValue("id", newId);
        ins.Parameters.AddWithValue("o", orgId);
        ins.Parameters.AddWithValue("n", opt.BranchName.Trim());
        ins.Parameters.AddWithValue("c", code);
        await ins.ExecuteNonQueryAsync(ct);
        return newId;
    }

    private static async Task<(Dictionary<Guid, Guid> Map, Guid FallbackUserId, int Created, int Reused)> MigrateUsersAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, Guid branchId,
        List<LegacyUser> legacyUsers, HashSet<Guid> adminUserIds, CancellationToken ct)
    {
        var existingById = new HashSet<Guid>();
        var existingByNormName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        await using (var cmd = new NpgsqlCommand("SELECT \"Id\", \"NormalizedUserName\" FROM \"AspNetUsers\"", conn, tx))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                var id = r.GetGuid(0);
                existingById.Add(id);
                if (!r.IsDBNull(1))
                    existingByNormName[r.GetString(1)] = id;
            }
        }

        var map = new Dictionary<Guid, Guid>();
        var branchUserIds = new HashSet<Guid>();
        int created = 0, reused = 0;

        foreach (var u in legacyUsers)
        {
            if (existingById.Contains(u.Oid))
            {
                map[u.Oid] = u.Oid;
                branchUserIds.Add(u.Oid);
                reused++;
                continue;
            }

            var normUser = u.UserName.ToUpperInvariant();
            if (existingByNormName.TryGetValue(normUser, out var existingId))
            {
                map[u.Oid] = existingId;
                branchUserIds.Add(existingId);
                reused++;
                continue;
            }

            var email = $"{SanitizeEmailLocal(u.UserName)}.{u.Oid.ToString("N")[..6]}@legacy.tindafy.local";
            var role = adminUserIds.Contains(u.Oid) ? "Manager" : "Cashier";
            var isActive = u.IsActive && !u.IsDeleted;

            await InsertAppUserAsync(conn, tx, u.Oid, orgId, u.UserName, email, role, isActive, ct);
            existingById.Add(u.Oid);
            existingByNormName[normUser] = u.Oid;
            map[u.Oid] = u.Oid;
            branchUserIds.Add(u.Oid);
            created++;
        }

        // Ensure fallback system user exists
        const string fallbackName = "legacy-system";
        Guid fallbackId;
        if (existingByNormName.TryGetValue(fallbackName.ToUpperInvariant(), out var existingFallback))
        {
            fallbackId = existingFallback;
        }
        else
        {
            fallbackId = Guid.NewGuid();
            await InsertAppUserAsync(conn, tx, fallbackId, orgId, fallbackName, "legacy-system@legacy.tindafy.local", "Cashier", false, ct);
            created++;
        }
        branchUserIds.Add(fallbackId);

        // Assign all users to this branch (ignore duplicates)
        foreach (var uid in branchUserIds)
        {
            await using var ub = new NpgsqlCommand(
                "INSERT INTO \"UserBranches\" (\"UserId\",\"BranchId\",\"OrganizationId\") VALUES (@u,@b,@o) ON CONFLICT DO NOTHING",
                conn, tx);
            ub.Parameters.AddWithValue("u", uid);
            ub.Parameters.AddWithValue("b", branchId);
            ub.Parameters.AddWithValue("o", orgId);
            await ub.ExecuteNonQueryAsync(ct);
        }

        return (map, fallbackId, created, reused);
    }

    private static async Task InsertAppUserAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid id, Guid orgId,
        string userName, string email, string role, bool isActive, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO "AspNetUsers"
              ("Id","OrganizationId","Role","IsActive","UserName","NormalizedUserName",
               "Email","NormalizedEmail","EmailConfirmed","SecurityStamp","ConcurrencyStamp",
               "PhoneNumberConfirmed","TwoFactorEnabled","LockoutEnabled","AccessFailedCount")
            VALUES
              (@id,@org,@role,@active,@un,@nun,@em,@nem,false,@ss,@cs,false,false,true,0)
            """, conn, tx);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("org", orgId);
        cmd.Parameters.AddWithValue("role", role);
        cmd.Parameters.AddWithValue("active", isActive);
        cmd.Parameters.AddWithValue("un", userName);
        cmd.Parameters.AddWithValue("nun", userName.ToUpperInvariant());
        cmd.Parameters.AddWithValue("em", email);
        cmd.Parameters.AddWithValue("nem", email.ToUpperInvariant());
        cmd.Parameters.AddWithValue("ss", Guid.NewGuid().ToString("N"));
        cmd.Parameters.AddWithValue("cs", Guid.NewGuid().ToString("N"));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<(Dictionary<long, Guid> Map, Dictionary<Guid, (string Name, string Sku)> Info, int Created, int Reused)>
        MigrateProductsAsync(
            NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, string branchCode,
            List<LegacyProduct> legacyProducts, HashSet<long> futureLotProdIds, CancellationToken ct)
    {
        var byBarcode = new Dictionary<string, (Guid Id, string Name, string Sku)>(StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, (Guid Id, string Name, string Sku)>(StringComparer.OrdinalIgnoreCase);
        var usedSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        await using (var cmd = new NpgsqlCommand(
            "SELECT \"Id\",\"Name\",\"Sku\",\"Barcode\" FROM \"Products\" WHERE \"OrganizationId\" = @o", conn, tx))
        {
            cmd.Parameters.AddWithValue("o", orgId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var id = r.GetGuid(0);
                var name = r.GetString(1);
                var sku = r.GetString(2);
                var bc = r.IsDBNull(3) ? null : r.GetString(3);
                usedSkus.Add(sku);
                byName.TryAdd(name.Trim(), (id, name, sku));
                if (!string.IsNullOrWhiteSpace(bc))
                    byBarcode.TryAdd(bc.Trim(), (id, name, sku));
            }
        }

        var map = new Dictionary<long, Guid>();
        var info = new Dictionary<Guid, (string Name, string Sku)>();
        var toInsert = new List<(Guid Id, string Sku, LegacyProduct P, bool TrackExpiry)>();
        var codePrefix = branchCode.Trim().ToUpperInvariant();
        int created = 0, reused = 0;

        foreach (var p in legacyProducts)
        {
            if (p.Barcode is not null && byBarcode.TryGetValue(p.Barcode, out var matchedBc))
            {
                map[p.Id] = matchedBc.Id;
                info[matchedBc.Id] = (matchedBc.Name, matchedBc.Sku);
                reused++;
                continue;
            }
            if (byName.TryGetValue(p.Name, out var matchedName))
            {
                map[p.Id] = matchedName.Id;
                info[matchedName.Id] = (matchedName.Name, matchedName.Sku);
                reused++;
                continue;
            }

            var newId = Guid.NewGuid();
            var sku = $"LEG-{codePrefix}-{p.Id:D5}";
            var suffix = 1;
            while (!usedSkus.Add(sku))
                sku = $"LEG-{codePrefix}-{p.Id:D5}-{suffix++}";

            var barcode = p.Barcode is not null && !byBarcode.ContainsKey(p.Barcode) ? p.Barcode : null;
            var trackExpiry = futureLotProdIds.Contains(p.Id);

            map[p.Id] = newId;
            info[newId] = (p.Name, sku);
            byName.TryAdd(p.Name, (newId, p.Name, sku));
            if (barcode is not null)
                byBarcode.TryAdd(barcode, (newId, p.Name, sku));

            toInsert.Add((newId, sku, p with { Barcode = barcode }, trackExpiry));
            created++;
        }

        if (toInsert.Count > 0)
        {
            await using var writer = await conn.BeginBinaryImportAsync(
                """
                COPY "Products"
                  ("Id","OrganizationId","Name","Sku","Barcode","Category","UnitOfMeasure",
                   "MinimumStock","Notes","Price","Cost","TrackStock","TrackExpiry",
                   "IsTaxable","IsActive","CreatedAt","UpdatedAt")
                FROM STDIN (FORMAT BINARY)
                """, ct);

            foreach (var (id, sku, p, trackExpiry) in toInsert)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(id, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(p.Name, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(sku, NpgsqlDbType.Varchar, ct);
                await WriteNullableVarcharAsync(writer, p.Barcode, ct);
                await WriteNullableVarcharAsync(writer, p.Category, ct);
                await WriteNullableVarcharAsync(writer, p.Uom, ct);
                if (p.MinStock.HasValue) await writer.WriteAsync(p.MinStock.Value, NpgsqlDbType.Numeric, ct);
                else await writer.WriteNullAsync(ct);
                await WriteNullableVarcharAsync(writer, p.Notes, ct);
                await writer.WriteAsync(p.Price, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(p.Cost, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(true, NpgsqlDbType.Boolean, ct);
                await writer.WriteAsync(trackExpiry, NpgsqlDbType.Boolean, ct);
                await writer.WriteAsync(false, NpgsqlDbType.Boolean, ct);
                await writer.WriteAsync(p.IsActive, NpgsqlDbType.Boolean, ct);
                await writer.WriteAsync(p.CreatedAt, NpgsqlDbType.TimestampTz, ct);
                await writer.WriteAsync(p.UpdatedAt, NpgsqlDbType.TimestampTz, ct);
            }
            await writer.CompleteAsync(ct);
        }

        return (map, info, created, reused);
    }

    private static async Task<Dictionary<Guid, Guid>> MigrateStockItemsAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, Guid branchId,
        Dictionary<long, Guid> prodMap, Dictionary<long, decimal> stockByLegacyProd,
        DateTimeOffset nowUtc, CancellationToken ct)
    {
        var stockItemByProd = new Dictionary<Guid, Guid>();

        await using var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "StockItems"
              ("Id","OrganizationId","BranchId","ProductId","ProductVariantId","QuantityOnHand","UpdatedAt")
            FROM STDIN (FORMAT BINARY)
            """, ct);

        // Ensure every product in this branch has a StockItem (using stocksummary qty, defaulting to 0)
        var qtyByGuid = new Dictionary<Guid, decimal>();
        foreach (var (legacyProdId, qty) in stockByLegacyProd)
        {
            if (prodMap.TryGetValue(legacyProdId, out var prodGuid))
                qtyByGuid[prodGuid] = qtyByGuid.GetValueOrDefault(prodGuid) + qty;
        }
        foreach (var prodGuid in prodMap.Values)
            qtyByGuid.TryAdd(prodGuid, 0m);

        foreach (var (prodGuid, qty) in qtyByGuid)
        {
            var stockItemId = Guid.NewGuid();
            stockItemByProd[prodGuid] = stockItemId;
            await writer.StartRowAsync(ct);
            await writer.WriteAsync(stockItemId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(prodGuid, NpgsqlDbType.Uuid, ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteAsync(qty, NpgsqlDbType.Numeric, ct);
            await writer.WriteAsync(nowUtc, NpgsqlDbType.TimestampTz, ct);
        }

        await writer.CompleteAsync(ct);
        return stockItemByProd;
    }

    private static async Task<Guid> ResolveLegacySupplierAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        const string name = "Legacy / Historical Supplier";
        await using var cmd = new NpgsqlCommand(
            "SELECT \"Id\" FROM \"Suppliers\" WHERE \"OrganizationId\" = @o AND \"Name\" = @n LIMIT 1", conn, tx);
        cmd.Parameters.AddWithValue("o", orgId);
        cmd.Parameters.AddWithValue("n", name);
        if (await cmd.ExecuteScalarAsync(ct) is Guid existing)
            return existing;

        var id = Guid.NewGuid();
        await using var ins = new NpgsqlCommand(
            """
            INSERT INTO "Suppliers" ("Id","OrganizationId","Name","Notes","IsActive","CreatedAt","UpdatedAt")
            VALUES (@id,@o,@n,'Auto-created for migrated historical purchase orders',true,@now,@now)
            """, conn, tx);
        ins.Parameters.AddWithValue("id", id);
        ins.Parameters.AddWithValue("o", orgId);
        ins.Parameters.AddWithValue("n", name);
        ins.Parameters.AddWithValue("now", nowUtc);
        await ins.ExecuteNonQueryAsync(ct);
        return id;
    }

    private static async Task<(int PoCount, int PoLineCount, int GrCount, int LotCount)> MigratePurchaseOrdersAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, Guid branchId, string branchCode,
        Guid supplierId, Guid fallbackUserId, Dictionary<Guid, Guid> userMap, Dictionary<long, Guid> prodMap,
        Dictionary<long, LegacyPo> legacyPos, List<LegacyPoLine> legacyPoLines, DateOnly lotCutoffDate,
        DateTimeOffset nowUtc, CancellationToken ct)
    {
        var codePrefix = branchCode.Trim().ToUpperInvariant();
        var poIdMap = new Dictionary<long, Guid>(legacyPos.Count);
        var grIdByPo = new Dictionary<long, Guid>(legacyPos.Count);

        // 7a. PurchaseOrders
        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "PurchaseOrders"
              ("Id","OrganizationId","SupplierId","BranchId","Number","Status","ExpectedDate",
               "Notes","OrderedAt","CancelledAt","ClosedShortAt","ClosedShortByUserId","CreatedAt","UpdatedAt")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var po in legacyPos.Values)
            {
                var id = Guid.NewGuid();
                poIdMap[po.Id] = id;
                var number = $"LEG-{codePrefix}-{po.Id:D6}";
                var status = po.IsVoid ? "Cancelled" : "Received";

                await writer.StartRowAsync(ct);
                await writer.WriteAsync(id, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(supplierId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(number, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(status, NpgsqlDbType.Varchar, ct);
                await writer.WriteNullAsync(ct);
                await WriteNullableVarcharAsync(writer, po.Remarks, ct);
                await writer.WriteAsync(po.Date, NpgsqlDbType.TimestampTz, ct);
                if (po.IsVoid) await writer.WriteAsync(po.UpdatedAt, NpgsqlDbType.TimestampTz, ct);
                else await writer.WriteNullAsync(ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(po.CreatedAt, NpgsqlDbType.TimestampTz, ct);
                await writer.WriteAsync(po.UpdatedAt, NpgsqlDbType.TimestampTz, ct);
            }
            await writer.CompleteAsync(ct);
        }

        // 7b. GoodsReceipts (for non-void POs)
        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "GoodsReceipts"
              ("Id","OrganizationId","PurchaseOrderId","BranchId","SupplierInvoiceRef","ReceivedAt","ReceivedByUserId","CreatedAt")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var po in legacyPos.Values)
            {
                if (po.IsVoid) continue;
                var grId = Guid.NewGuid();
                grIdByPo[po.Id] = grId;
                var actor = po.CreatedBy.HasValue && userMap.TryGetValue(po.CreatedBy.Value, out var u) ? u : fallbackUserId;
                var invRef = po.Remarks is null ? null : Truncate(po.Remarks, 100);

                await writer.StartRowAsync(ct);
                await writer.WriteAsync(grId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(poIdMap[po.Id], NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
                await WriteNullableVarcharAsync(writer, invRef, ct);
                await writer.WriteAsync(po.Date, NpgsqlDbType.TimestampTz, ct);
                await writer.WriteAsync(actor, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(po.CreatedAt, NpgsqlDbType.TimestampTz, ct);
            }
            await writer.CompleteAsync(ct);
        }

        // 7c. Future Lots (grouped by ProductId + ExpiryDate)
        var lotMap = new Dictionary<(Guid ProdId, DateOnly Exp), (Guid LotId, string LotCode, decimal Qty)>();
        foreach (var l in legacyPoLines)
        {
            if (!l.ExpiryDate.HasValue || l.ExpiryDate.Value < lotCutoffDate) continue;
            if (!legacyPos.TryGetValue(l.PoId, out var po) || po.IsVoid) continue;
            if (!prodMap.TryGetValue(l.ProductId, out var prodGuid)) continue;

            var key = (prodGuid, l.ExpiryDate.Value);
            if (lotMap.TryGetValue(key, out var existing))
                lotMap[key] = (existing.LotId, existing.LotCode, existing.Qty + l.Qty);
            else
                lotMap[key] = (Guid.NewGuid(), $"LEG-{l.ExpiryDate.Value:yyyyMMdd}", l.Qty);
        }

        if (lotMap.Count > 0)
        {
            await using var writer = await conn.BeginBinaryImportAsync(
                """
                COPY "Lots"
                  ("Id","OrganizationId","BranchId","ProductId","ProductVariantId","LotCode","ExpiryDate","Quantity","CreatedAt","UpdatedAt")
                FROM STDIN (FORMAT BINARY)
                """, ct);

            foreach (var ((prodGuid, exp), (lotId, lotCode, qty)) in lotMap)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(lotId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(prodGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(lotCode, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(exp, NpgsqlDbType.Date, ct);
                await writer.WriteAsync(qty, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(nowUtc, NpgsqlDbType.TimestampTz, ct);
                await writer.WriteAsync(nowUtc, NpgsqlDbType.TimestampTz, ct);
            }
            await writer.CompleteAsync(ct);
        }

        // 7d. PurchaseOrderLines + GoodsReceiptLines
        var lineNumByPo = new Dictionary<long, int>();
        var grLines = new List<(Guid GrId, Guid PoLineId, Guid ProdId, decimal Qty, decimal Cost, string? LotCode, DateOnly? Exp, Guid? LotId)>();
        var poLineCount = 0;

        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "PurchaseOrderLines"
              ("Id","OrganizationId","PurchaseOrderId","LineNumber","ProductId","ProductVariantId","OrderedQty","UnitCost","ReceivedQty")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var l in legacyPoLines)
            {
                if (!poIdMap.TryGetValue(l.PoId, out var poGuid)) continue;
                if (!prodMap.TryGetValue(l.ProductId, out var prodGuid)) continue;

                var lineNum = lineNumByPo.GetValueOrDefault(l.PoId) + 1;
                lineNumByPo[l.PoId] = lineNum;
                var poLineId = Guid.NewGuid();
                var isVoid = legacyPos[l.PoId].IsVoid;

                await writer.StartRowAsync(ct);
                await writer.WriteAsync(poLineId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(poGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(lineNum, NpgsqlDbType.Integer, ct);
                await writer.WriteAsync(prodGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(l.Qty, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(l.Cost, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(isVoid ? 0m : l.Qty, NpgsqlDbType.Numeric, ct);
                poLineCount++;

                if (!isVoid && grIdByPo.TryGetValue(l.PoId, out var grId))
                {
                    Guid? lotId = null;
                    string? lotCode = null;
                    if (l.ExpiryDate.HasValue && lotMap.TryGetValue((prodGuid, l.ExpiryDate.Value), out var lot))
                    {
                        lotId = lot.LotId;
                        lotCode = lot.LotCode;
                    }
                    grLines.Add((grId, poLineId, prodGuid, l.Qty, l.Cost, lotCode, l.ExpiryDate, lotId));
                }
            }
            await writer.CompleteAsync(ct);
        }

        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "GoodsReceiptLines"
              ("Id","OrganizationId","GoodsReceiptId","PurchaseOrderLineId","ProductId","ProductVariantId",
               "Quantity","UnitCost","LotCode","ExpiryDate","LotId")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var gl in grLines)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(Guid.NewGuid(), NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(gl.GrId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(gl.PoLineId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(gl.ProdId, NpgsqlDbType.Uuid, ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(gl.Qty, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(gl.Cost, NpgsqlDbType.Numeric, ct);
                await WriteNullableVarcharAsync(writer, gl.LotCode, ct);
                if (gl.Exp.HasValue) await writer.WriteAsync(gl.Exp.Value, NpgsqlDbType.Date, ct);
                else await writer.WriteNullAsync(ct);
                if (gl.LotId.HasValue) await writer.WriteAsync(gl.LotId.Value, NpgsqlDbType.Uuid, ct);
                else await writer.WriteNullAsync(ct);
            }
            await writer.CompleteAsync(ct);
        }

        return (legacyPos.Count, poLineCount, grIdByPo.Count, lotMap.Count);
    }

    private static async Task<(int SaleCount, int VoidCount, int LineCount, int ExcludedVoidLines, decimal LiveRevenue)>
        MigrateSalesAsync(
            NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, Guid branchId,
            Guid fallbackUserId, Dictionary<Guid, Guid> userMap,
            Dictionary<long, Guid> prodMap, Dictionary<Guid, (string Name, string Sku)> prodInfo,
            Dictionary<long, LegacySale> legacySales, List<LegacySaleLine> legacySaleLines,
            CancellationToken ct)
    {
        // Pre-compute sale totals from lines
        var saleTotals = new Dictionary<long, decimal>(legacySales.Count);
        var excludedVoidLines = 0;

        foreach (var l in legacySaleLines)
        {
            if (!legacySales.TryGetValue(l.SaleId, out var sale)) continue;
            if (!sale.IsVoid && l.IsVoid)
            {
                excludedVoidLines++;
                continue;
            }
            var effectiveUnit = l.DiscountPct > 0m
                ? Math.Round(l.Price * (1m - l.DiscountPct / 100m), 4, MidpointRounding.AwayFromZero)
                : l.Price;
            var lineTotal = Math.Round(effectiveUnit * l.Qty, 4, MidpointRounding.AwayFromZero);
            saleTotals[l.SaleId] = saleTotals.GetValueOrDefault(l.SaleId) + lineTotal;
        }

        var saleIdMap = new Dictionary<long, Guid>(legacySales.Count);
        var voidCount = 0;
        var liveRevenue = 0m;

        // 8a. Sales
        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "Sales"
              ("Id","OrganizationId","BranchId","CashierUserId","CustomerId","Status",
               "Subtotal","TaxTotal","GrandTotal","TaxLabel","TaxPercent",
               "CompletedAt","VoidedAt","VoidedByUserId","CreatedAt","UpdatedAt")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var s in legacySales.Values)
            {
                var id = Guid.NewGuid();
                saleIdMap[s.Id] = id;
                var total = saleTotals.GetValueOrDefault(s.Id);
                var cashier = s.CreatedBy.HasValue && userMap.TryGetValue(s.CreatedBy.Value, out var u) ? u : fallbackUserId;
                if (s.IsVoid) voidCount++;
                else liveRevenue += total;

                await writer.StartRowAsync(ct);
                await writer.WriteAsync(id, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(cashier, NpgsqlDbType.Uuid, ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(s.IsVoid ? "Voided" : "Completed", NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(total, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(0m, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(total, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(string.Empty, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(0m, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(s.Date, NpgsqlDbType.TimestampTz, ct);
                if (s.IsVoid)
                {
                    await writer.WriteAsync(s.UpdatedAt, NpgsqlDbType.TimestampTz, ct);
                    var voidBy = s.VoidBy.HasValue && userMap.TryGetValue(s.VoidBy.Value, out var vu) ? vu : cashier;
                    await writer.WriteAsync(voidBy, NpgsqlDbType.Uuid, ct);
                }
                else
                {
                    await writer.WriteNullAsync(ct);
                    await writer.WriteNullAsync(ct);
                }
                await writer.WriteAsync(s.CreatedAt, NpgsqlDbType.TimestampTz, ct);
                await writer.WriteAsync(s.UpdatedAt, NpgsqlDbType.TimestampTz, ct);
            }
            await writer.CompleteAsync(ct);
        }

        // 8b. SaleLines
        var lineNumBySale = new Dictionary<long, int>(legacySales.Count);
        var lineCount = 0;

        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "SaleLines"
              ("Id","OrganizationId","SaleId","LineNumber","ProductId","ProductVariantId",
               "ProductName","Sku","Quantity","UnitPrice","IsTaxable","LineSubtotal","TaxAmount","LineTotal")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var l in legacySaleLines)
            {
                if (!legacySales.TryGetValue(l.SaleId, out var sale)) continue;
                if (!sale.IsVoid && l.IsVoid) continue;
                if (!saleIdMap.TryGetValue(l.SaleId, out var saleGuid)) continue;
                if (!prodMap.TryGetValue(l.ProductId, out var prodGuid)) continue;

                var lineNum = lineNumBySale.GetValueOrDefault(l.SaleId) + 1;
                lineNumBySale[l.SaleId] = lineNum;
                var (prodName, sku) = prodInfo[prodGuid];
                var effectiveUnit = l.DiscountPct > 0m
                    ? Math.Round(l.Price * (1m - l.DiscountPct / 100m), 4, MidpointRounding.AwayFromZero)
                    : l.Price;
                var lineTotal = Math.Round(effectiveUnit * l.Qty, 4, MidpointRounding.AwayFromZero);

                await writer.StartRowAsync(ct);
                await writer.WriteAsync(Guid.NewGuid(), NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(saleGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(lineNum, NpgsqlDbType.Integer, ct);
                await writer.WriteAsync(prodGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteNullAsync(ct);
                await writer.WriteAsync(prodName, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(sku, NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(l.Qty, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(effectiveUnit, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(false, NpgsqlDbType.Boolean, ct);
                await writer.WriteAsync(lineTotal, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(0m, NpgsqlDbType.Numeric, ct);
                await writer.WriteAsync(lineTotal, NpgsqlDbType.Numeric, ct);
                lineCount++;
            }
            await writer.CompleteAsync(ct);
        }

        // 8c. SalePayments (1 Cash payment per sale)
        await using (var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "SalePayments"
              ("Id","OrganizationId","SaleId","Method","Amount")
            FROM STDIN (FORMAT BINARY)
            """, ct))
        {
            foreach (var s in legacySales.Values)
            {
                var saleGuid = saleIdMap[s.Id];
                var total = saleTotals.GetValueOrDefault(s.Id);
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(Guid.NewGuid(), NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(saleGuid, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync("Cash", NpgsqlDbType.Varchar, ct);
                await writer.WriteAsync(total, NpgsqlDbType.Numeric, ct);
            }
            await writer.CompleteAsync(ct);
        }

        return (legacySales.Count, voidCount, lineCount, excludedVoidLines, liveRevenue);
    }

    private static async Task<int> MigrateAdjustmentsAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid orgId, Guid branchId,
        Guid fallbackUserId, Dictionary<Guid, Guid> userMap,
        Dictionary<long, Guid> prodMap, Dictionary<Guid, Guid> stockItemByProd,
        Dictionary<long, LegacyAdj> legacyAdjs, List<LegacyAdjLine> legacyAdjLines,
        CancellationToken ct)
    {
        var count = 0;
        await using var writer = await conn.BeginBinaryImportAsync(
            """
            COPY "StockMovements"
              ("Id","OrganizationId","BranchId","StockItemId","ProductId","ProductVariantId",
               "Type","QuantityDelta","QuantityAfter","ActorUserId","Reason",
               "GoodsReceiptId","SaleId","StockTransferId","LotId","CreatedAt")
            FROM STDIN (FORMAT BINARY)
            """, ct);

        foreach (var l in legacyAdjLines)
        {
            if (!legacyAdjs.TryGetValue(l.AdjId, out var adj) || adj.IsVoid) continue;
            if (!prodMap.TryGetValue(l.ProductId, out var prodGuid)) continue;
            if (!stockItemByProd.TryGetValue(prodGuid, out var stockItemId)) continue;

            var delta = adj.IsIncrease ? l.Qty : -l.Qty;
            var actor = adj.CreatedBy.HasValue && userMap.TryGetValue(adj.CreatedBy.Value, out var u) ? u : fallbackUserId;

            await writer.StartRowAsync(ct);
            await writer.WriteAsync(Guid.NewGuid(), NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(orgId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(branchId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(stockItemId, NpgsqlDbType.Uuid, ct);
            await writer.WriteAsync(prodGuid, NpgsqlDbType.Uuid, ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteAsync("Adjust", NpgsqlDbType.Varchar, ct);
            await writer.WriteAsync(delta, NpgsqlDbType.Numeric, ct);
            await writer.WriteAsync(0m, NpgsqlDbType.Numeric, ct);
            await writer.WriteAsync(actor, NpgsqlDbType.Uuid, ct);
            await WriteNullableVarcharAsync(writer, adj.Remarks, ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteNullAsync(ct);
            await writer.WriteAsync(adj.Date, NpgsqlDbType.TimestampTz, ct);
            count++;
        }

        await writer.CompleteAsync(ct);
        return count;
    }

    private static Task WriteNullableVarcharAsync(NpgsqlBinaryImporter writer, string? value, CancellationToken ct) =>
        value is null ? writer.WriteNullAsync(ct) : writer.WriteAsync(value, NpgsqlDbType.Varchar, ct);

    private static string Truncate(string s, int maxLen) => s.Length <= maxLen ? s : s[..maxLen];

    private static string SanitizeEmailLocal(string s)
    {
        var chars = s.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-').ToArray();
        return chars.Length > 0 ? new string(chars) : "user";
    }
}
