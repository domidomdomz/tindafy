using FluentValidation;

namespace Tindafy.Api.Features.Reports;

public sealed class SalesReportQueryValidator : AbstractValidator<SalesReportQuery>
{
    public const int MaxCustomSpanDays = 366;

    public SalesReportQueryValidator()
    {
        RuleFor(x => x.Period)
            .NotEmpty()
            .Must(p => ReportPeriod.All.Contains(p.Trim()))
            .WithMessage("Period must be day, week, month, or custom.");

        RuleFor(x => x.From)
            .NotNull()
            .When(x => IsCustom(x.Period));

        RuleFor(x => x.To)
            .NotNull()
            .When(x => IsCustom(x.Period));

        RuleFor(x => x)
            .Must(q => q.From is null || q.To is null || q.To >= q.From)
            .When(q => IsCustom(q.Period) && q.From is not null && q.To is not null)
            .WithMessage("'To' must be on or after 'From'.")
            .WithName("To");

        RuleFor(x => x)
            .Must(q =>
                q.From is null
                || q.To is null
                || q.To.Value.DayNumber - q.From.Value.DayNumber + 1 <= MaxCustomSpanDays)
            .When(q => IsCustom(q.Period) && q.From is not null && q.To is not null)
            .WithMessage($"Custom range cannot exceed {MaxCustomSpanDays} days.")
            .WithName("To");
    }

    private static bool IsCustom(string? period) =>
        !string.IsNullOrWhiteSpace(period)
        && period.Trim().Equals(ReportPeriod.Custom, StringComparison.OrdinalIgnoreCase);
}
