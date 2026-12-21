using FluentValidation;

namespace Tindafy.Api.Common.Errors;

internal static class EndpointHelpers
{
    public static async Task<IResult?> ValidationError<T>(IValidator<T> validator, T request, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        if (result.IsValid)
            return null;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return DomainError.Validation("One or more validation errors occurred.", errors).ToHttpResult();
    }
}
