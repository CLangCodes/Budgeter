using SharedKernel;

namespace BudgetBuddy.Http;

public static class CustomResults
{
    public static IResult Problem(Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot create a problem response from a successful result.");
        }

        Error error = result.Error;
        bool isServerFailure = error.Type == ErrorType.Failure;

        // A Failure is an unexpected server-side problem: its code and description are
        // internal, so the client only learns that something went wrong.
        return Results.Problem(
            title: isServerFailure ? "Server failure" : error.Code,
            detail: isServerFailure ? "An unexpected error occurred" : error.Description,
            type: GetType(error.Type),
            statusCode: GetStatusCode(error.Type),
            extensions: GetErrors(error));

        static string GetType(ErrorType errorType) =>
            errorType switch
            {
                ErrorType.Validation or ErrorType.Problem => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                ErrorType.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                ErrorType.Unauthorized => "https://tools.ietf.org/html/rfc7235#section-3.1",
                ErrorType.Forbidden => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
                _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
            };

        static int GetStatusCode(ErrorType errorType) =>
            errorType switch
            {
                ErrorType.Validation or ErrorType.Problem => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status500InternalServerError
            };

        static Dictionary<string, object?>? GetErrors(Error error) =>
            error is ValidationError validationError
                ? new Dictionary<string, object?> { ["errors"] = validationError.Errors }
                : null;
    }
}
