namespace Tindafy.Api.Common.Errors;

public static class ProblemDetailsExtensions
{
    public static IResult ToHttpResult(this DomainError error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        if (error.FieldErrors is not null)
        {
            extensions["errors"] = error.FieldErrors;
        }

        return Results.Problem(
            detail: error.Message,
            statusCode: error.StatusCode,
            extensions: extensions);
    }

    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to an HTTP error response.");
        }

        return result.Error!.ToHttpResult();
    }
}