using FluentValidation;
using Tindafy.Api.Common.Auth;

namespace Tindafy.Api.Features.Auth;

public sealed class DemoLoginValidator : AbstractValidator<DemoLoginRequest>
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
    {
        AuthPolicies.Owner,
        AuthPolicies.Manager,
        AuthPolicies.Cashier,
        AuthPolicies.Inventory,
    };

    public DemoLoginValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(role => AllowedRoles.Contains(role.Trim()))
            .WithMessage("Role must be Owner, Manager, Cashier, or Inventory.");
    }
}
