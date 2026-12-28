using System.Text.Json;
using Hop.Application.Common.Errors;
using Hop.Domain.Common;

namespace Hop.Api.Common;

public static class ErrorResults
{
    public static IResult ToProblem(this Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        if (error is ValidationError validation)
        {
            var errors = validation.ToDictionary()
                .ToDictionary(e => JsonNamingPolicy.CamelCase.ConvertName(e.Key), e => e.Value);

            return Results.ValidationProblem(errors, detail: error.Message, extensions: extensions);
        }

        return Results.Problem(detail: error.Message, statusCode: StatusOf(error.Type), extensions: extensions);
    }

    private static int StatusOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Gone => StatusCodes.Status410Gone,
        _ => StatusCodes.Status500InternalServerError
    };
}