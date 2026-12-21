using FluentValidation;

namespace Tindafy.Api.Features.Purchasing;

public sealed class CreatePurchaseOrderValidator : AbstractValidator<CreatePurchaseOrderRequest>
{
    public CreatePurchaseOrderValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000).When(x => x.Notes is not null);
        RuleFor(x => x.Lines).NotNull().Must(l => l is { Count: > 0 })
            .WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines!).SetValidator(new PurchaseOrderLineRequestValidator());
    }
}

public sealed class UpdatePurchaseOrderValidator : AbstractValidator<UpdatePurchaseOrderRequest>
{
    public UpdatePurchaseOrderValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000).When(x => x.Notes is not null);
        RuleFor(x => x.Lines).NotNull().Must(l => l is { Count: > 0 })
            .WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines!).SetValidator(new PurchaseOrderLineRequestValidator());
    }
}

public sealed class PurchaseOrderLineRequestValidator : AbstractValidator<PurchaseOrderLineRequest>
{
    public PurchaseOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.OrderedQty).GreaterThan(0m);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0m);
    }
}
