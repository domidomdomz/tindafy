using FluentValidation;

namespace Tindafy.Api.Features.Auth;

public sealed class RegisterOrgValidator : AbstractValidator<RegisterOrgRequest>
{
    public RegisterOrgValidator()
    {
        RuleFor(x => x.OrganizationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}
