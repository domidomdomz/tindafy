using System.Text.RegularExpressions;
using FluentValidation;
using Tindafy.Api.Common.Auth;

namespace Tindafy.Api.Features.OrgSettings;

public sealed partial class UpdateOrgSettingsValidator : AbstractValidator<UpdateOrgSettingsRequest>
{
    public UpdateOrgSettingsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).When(x => x.Name is not null);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.TaxId).MaximumLength(50);
        RuleFor(x => x.AccentColorHex).Matches(HexColor()).When(x => x.AccentColorHex is not null)
            .WithMessage("Accent color must be in #RRGGBB format.");
        RuleFor(x => x.CurrencyCode).Length(3).When(x => x.CurrencyCode is not null);
        RuleFor(x => x.TaxLabel).NotEmpty().MaximumLength(20).When(x => x.TaxLabel is not null);
        RuleFor(x => x.TaxPercent).InclusiveBetween(0m, 100m).When(x => x.TaxPercent is not null);
        RuleFor(x => x.ReceiptHeader).MaximumLength(500);
        RuleFor(x => x.ReceiptFooter).MaximumLength(500);
        RuleFor(x => x.LowStockDefaultThreshold).GreaterThanOrEqualTo(0).When(x => x.LowStockDefaultThreshold is not null);
        RuleFor(x => x.ExpiryWarnWithinDays).GreaterThanOrEqualTo(0).When(x => x.ExpiryWarnWithinDays is not null);
        RuleFor(x => x.LoyaltyPointsPerCurrencyUnit).GreaterThan(0).When(x => x.LoyaltyPointsPerCurrencyUnit is not null);
        RuleFor(x => x.LoyaltyCurrencyPerPoint).GreaterThan(0).When(x => x.LoyaltyCurrencyPerPoint is not null);
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColor();
}

public sealed class CreateBranchValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

public sealed class UpdateBranchValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

public sealed class CreateUserValidator : AbstractValidator<CreateUserRequest>
{
    public static readonly string[] AssignableRoles =
        [AuthPolicies.Manager, AuthPolicies.Cashier, AuthPolicies.Inventory];

    public CreateUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.Role).Must(r => AssignableRoles.Contains(r))
            .WithMessage("Role must be Manager, Cashier, or Inventory.");
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.Role).Must(r => CreateUserValidator.AssignableRoles.Contains(r))
            .When(x => x.Role is not null)
            .WithMessage("Role must be Manager, Cashier, or Inventory.");
    }
}
