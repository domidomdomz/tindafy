using FluentValidation;

namespace Tindafy.Api.Features.Sales;

public sealed class SyncSalesValidator : AbstractValidator<SyncSalesRequest>
{
    public SyncSalesValidator()
    {
        RuleFor(x => x.Sales).NotNull().Must(s => s is { Count: > 0 })
            .WithMessage("At least one sale is required.");
        RuleForEach(x => x.Sales!).SetValidator(new SyncSaleValidator());
    }
}

public sealed class SyncSaleValidator : AbstractValidator<SyncSaleRequest>
{
    public SyncSaleValidator()
    {
        RuleFor(x => x.SaleId).NotEmpty();
        RuleFor(x => x.CompletedAt).NotEqual(default(DateTimeOffset));
        RuleFor(x => x.Lines).NotNull().Must(l => l is { Count: > 0 })
            .WithMessage("At least one sale line is required.");
        RuleFor(x => x.Payments).NotNull().Must(p => p is { Count: > 0 })
            .WithMessage("At least one payment is required.");
        RuleForEach(x => x.Lines!).SetValidator(new CompleteSaleLineValidator());
        RuleForEach(x => x.Payments!).SetValidator(new CompleteSalePaymentValidator());
        RuleFor(x => x.LoyaltyPointsToRedeem).GreaterThan(0m).When(x => x.LoyaltyPointsToRedeem is not null);
    }
}
