namespace Tindafy.Api.Common.Errors;

public static class ProblemDetailsExtensions
{
    public static IResult ToHttpResult(this DomainError error)
    {
        var extensions = new Dictionary<string, object?>
        {
            ["code"] = error.Code,
            ["message"] = error.Message,
            ["resolution"] = ResolutionFor(error),
        };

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

    /// <summary>RFC 9457-style hint for agents when an unmatched <c>/api/*</c> route is requested.</summary>
    public static IResult ApiRouteNotFound(HttpRequest request)
    {
        var instance = request.Path.HasValue ? request.Path.Value : "/api";
        return Results.Problem(
            title: "Not Found",
            detail: $"No Tindafy API endpoint matches '{instance}'.",
            statusCode: StatusCodes.Status404NotFound,
            instance: instance,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = "route.not_found",
                ["message"] = $"No Tindafy API endpoint matches '{instance}'.",
                ["resolution"] =
                    "Inspect the OpenAPI 3.1 document (frontend /openapi.json or API /openapi/v1.json), start with GET /api/health or GET /api/v1/health, or read the developer portal at /developers.",
            });
    }

    private static string ResolutionFor(DomainError error) =>
        error.StatusCode switch
        {
            StatusCodes.Status400BadRequest =>
                "Correct the request body or query parameters and retry. Field errors are listed under 'errors' when present.",
            StatusCodes.Status401Unauthorized =>
                "Sign in again (POST /api/auth/login or /api/auth/demo-login) so tindafy_access / tindafy_refresh cookies are set.",
            StatusCodes.Status403Forbidden =>
                "Use a role or branch assignment that is allowed for this action.",
            StatusCodes.Status404NotFound =>
                "Confirm the resource id and organization scope. Cross-tenant lookups return 404.",
            StatusCodes.Status409Conflict =>
                "Reload the latest state and retry; the resource changed or a unique constraint was hit.",
            StatusCodes.Status422UnprocessableEntity =>
                "Adjust the payload to satisfy the domain rule described in 'detail'.",
            _ => "See the OpenAPI document and /developers for expected request shapes.",
        };
}