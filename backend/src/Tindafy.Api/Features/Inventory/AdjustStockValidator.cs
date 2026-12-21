using FluentValidation;

namespace Tindafy.Api.Features.Inventory;

public sealed class AdjustStockValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.QuantityDelta).NotEqual(0m);
        RuleFor(x => x.Reason).MaximumLength(500).When(x => x.Reason is not null);
    }
}
