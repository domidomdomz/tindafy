using FluentValidation;

namespace Tindafy.Api.Features.Tasks;

public sealed class CreateFollowUpTaskValidator : AbstractValidator<CreateFollowUpTaskRequest>
{
    public CreateFollowUpTaskValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(2000).When(x => x.Notes is not null);
    }
}

public sealed class UpdateFollowUpTaskValidator : AbstractValidator<UpdateFollowUpTaskRequest>
{
    public UpdateFollowUpTaskValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(2000).When(x => x.Notes is not null);
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(TaskStatuses.IsKnown)
            .WithMessage($"Status must be one of: {string.Join(", ", TaskStatuses.All)}.");
    }
}
