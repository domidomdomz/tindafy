using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Loyalty;

internal static class LoyaltyLedger
{
    public static async Task<Result<LoyaltyAccount>> GetOrCreateAccountAsync(
        AppDbContext db,
        Guid organizationId,
        Guid customerId,
        CancellationToken ct)
    {
        var account = await db.LoyaltyAccounts
            .FirstOrDefaultAsync(a => a.CustomerId == customerId, ct);
        if (account is not null)
            return Result<LoyaltyAccount>.Success(account);

        account = new LoyaltyAccount
        {
            OrganizationId = organizationId,
            CustomerId = customerId,
        };
        db.LoyaltyAccounts.Add(account);
        return Result<LoyaltyAccount>.Success(account);
    }

    public static async Task<Result<LoyaltyAccount>> EarnAsync(
        AppDbContext db,
        Organization org,
        Guid customerId,
        decimal points,
        Guid? saleId,
        string? note,
        Guid? actorUserId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        if (!org.LoyaltyEnabled)
        {
            return Result<LoyaltyAccount>.Failure(
                DomainError.Unprocessable(
                    "loyalty.disabled",
                    "Loyalty is not enabled for this organization."));
        }

        var accountResult = await GetOrCreateAccountAsync(db, org.Id, customerId, ct);
        if (!accountResult.IsSuccess)
            return accountResult;

        var account = accountResult.Value!;
        var newBalance = LoyaltyMath.ApplyEarn(account.Balance, points);
        if (!newBalance.IsSuccess)
            return Result<LoyaltyAccount>.Failure(newBalance.Error!);

        account.Balance = newBalance.Value!;
        account.UpdatedAt = now;
        db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
        {
            OrganizationId = org.Id,
            LoyaltyAccountId = account.Id,
            CustomerId = customerId,
            EntryType = LoyaltyEntryTypes.Earn,
            Points = points,
            BalanceAfter = account.Balance,
            SaleId = saleId,
            Note = note,
            CreatedByUserId = actorUserId,
            CreatedAt = now,
        });

        return Result<LoyaltyAccount>.Success(account);
    }

    public static async Task<Result<(LoyaltyAccount Account, decimal CurrencyValue)>> RedeemAsync(
        AppDbContext db,
        Organization org,
        Guid customerId,
        decimal points,
        Guid? saleId,
        string? note,
        Guid? actorUserId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        if (!org.LoyaltyEnabled)
        {
            return Result<(LoyaltyAccount, decimal)>.Failure(
                DomainError.Unprocessable(
                    "loyalty.disabled",
                    "Loyalty is not enabled for this organization."));
        }

        var accountResult = await GetOrCreateAccountAsync(db, org.Id, customerId, ct);
        if (!accountResult.IsSuccess)
            return Result<(LoyaltyAccount, decimal)>.Failure(accountResult.Error!);

        var account = accountResult.Value!;
        var newBalance = LoyaltyMath.ApplyRedeem(account.Balance, points);
        if (!newBalance.IsSuccess)
            return Result<(LoyaltyAccount, decimal)>.Failure(newBalance.Error!);

        var currencyValue = LoyaltyMath.RedeemCurrencyValue(points, org.LoyaltyCurrencyPerPoint);
        if (currencyValue <= 0m)
        {
            return Result<(LoyaltyAccount, decimal)>.Failure(
                DomainError.Unprocessable(
                    "loyalty.redeem_value_zero",
                    "Redeemed points do not produce a currency value with the current rate."));
        }

        account.Balance = newBalance.Value!;
        account.UpdatedAt = now;
        db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
        {
            OrganizationId = org.Id,
            LoyaltyAccountId = account.Id,
            CustomerId = customerId,
            EntryType = LoyaltyEntryTypes.Redeem,
            Points = points,
            BalanceAfter = account.Balance,
            SaleId = saleId,
            Note = note,
            CreatedByUserId = actorUserId,
            CreatedAt = now,
        });

        return Result<(LoyaltyAccount, decimal)>.Success((account, currencyValue));
    }

    public static async Task ReverseSaleEntriesAsync(
        AppDbContext db,
        Guid saleId,
        Guid? actorUserId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var entries = await db.LoyaltyLedgerEntries
            .Where(e => e.SaleId == saleId
                && (e.EntryType == LoyaltyEntryTypes.Earn || e.EntryType == LoyaltyEntryTypes.Redeem))
            .OrderBy(e => e.CreatedAt)
            .ToListAsync(ct);

        if (entries.Count == 0)
            return;

        var accountIds = entries.Select(e => e.LoyaltyAccountId).Distinct().ToList();
        var accounts = await db.LoyaltyAccounts
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);

        foreach (var entry in entries)
        {
            if (!accounts.TryGetValue(entry.LoyaltyAccountId, out var account))
                continue;

            // Reverse earn → subtract; reverse redeem → add back
            var delta = entry.EntryType == LoyaltyEntryTypes.Earn ? -entry.Points : entry.Points;
            account.Balance += delta;
            account.UpdatedAt = now;

            db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
            {
                OrganizationId = entry.OrganizationId,
                LoyaltyAccountId = account.Id,
                CustomerId = entry.CustomerId,
                EntryType = LoyaltyEntryTypes.Reverse,
                Points = entry.Points,
                BalanceAfter = account.Balance,
                SaleId = saleId,
                Note = $"Reverse {entry.EntryType}",
                CreatedByUserId = actorUserId,
                CreatedAt = now,
            });
        }
    }
}
