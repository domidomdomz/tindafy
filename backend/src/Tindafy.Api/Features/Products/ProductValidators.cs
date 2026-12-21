using FluentValidation;

namespace Tindafy.Api.Features.Products;

public sealed class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => x.Barcode is not null);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m);
        RuleFor(x => x)
            .Must(x => !x.TrackExpiry || x.TrackStock)
            .WithMessage("TrackExpiry requires TrackStock.")
            .WithName("TrackExpiry");
    }
}

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => x.Barcode is not null);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m);
        RuleFor(x => x)
            .Must(x => !x.TrackExpiry || x.TrackStock)
            .WithMessage("TrackExpiry requires TrackStock.")
            .WithName("TrackExpiry");
    }
}

public sealed class CreateProductVariantValidator : AbstractValidator<CreateProductVariantRequest>
{
    public CreateProductVariantValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => x.Barcode is not null);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m);
    }
}

public sealed class UpdateProductVariantValidator : AbstractValidator<UpdateProductVariantRequest>
{
    public UpdateProductVariantValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Barcode).MaximumLength(64).When(x => x.Barcode is not null);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m);
    }
}
