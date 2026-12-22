using FluentValidation;

namespace Tindafy.Api.Features.Sales;

public sealed class CompleteSaleValidator : AbstractValidator<CompleteSaleRequest>
{
    public CompleteSaleValidator()
    {
        RuleFor(x => x.Lines).NotNull().Must(l => l is { Count: > 0 })
            .WithMessage("At least one sale line is required.");
        RuleFor(x => x.Payments).NotNull().Must(p => p is { Count: > 0 })
            .WithMessage("At least one payment is required.");
        RuleForEach(x => x.Lines!).SetValidator(new CompleteSaleLineValidator());
        RuleForEach(x => x.Payments!).SetValidator(new CompleteSalePaymentValidator());
        RuleFor(x => x.LoyaltyPointsToRedeem).GreaterThan(0m).When(x => x.LoyaltyPointsToRedeem is not null);
    }
}

public sealed class CompleteSaleLineValidator : AbstractValidator<CompleteSaleLineRequest>
{
    public CompleteSaleLineValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0m);
    }
}

public sealed class CompleteSalePaymentValidator : AbstractValidator<CompleteSalePaymentRequest>
{
    public CompleteSalePaymentValidator()
    {
        RuleFor(x => x.Method).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Amount).GreaterThan(0m);
    }
}
