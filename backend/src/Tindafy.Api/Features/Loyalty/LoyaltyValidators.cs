using FluentValidation;

namespace Tindafy.Api.Features.Loyalty;

public sealed class LoyaltyPointsRequestValidator : AbstractValidator<LoyaltyPointsRequest>
{
    public LoyaltyPointsRequestValidator()
    {
        RuleFor(x => x.Points).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
