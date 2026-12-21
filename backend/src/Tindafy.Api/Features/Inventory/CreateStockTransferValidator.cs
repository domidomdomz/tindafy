using FluentValidation;

namespace Tindafy.Api.Features.Inventory;

public sealed class CreateStockTransferValidator : AbstractValidator<CreateStockTransferRequest>
{
    public CreateStockTransferValidator()
    {
        RuleFor(x => x.ToBranchId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(500).When(x => x.Notes is not null);
        RuleFor(x => x.Lines).NotNull().Must(l => l is { Count: > 0 })
            .WithMessage("At least one transfer line is required.");
        RuleForEach(x => x.Lines!).SetValidator(new CreateStockTransferLineValidator());
    }
}

public sealed class CreateStockTransferLineValidator : AbstractValidator<CreateStockTransferLineRequest>
{
    public CreateStockTransferLineValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0m);
    }
}
