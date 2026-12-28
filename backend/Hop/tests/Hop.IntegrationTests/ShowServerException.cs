using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
namespace Hop.IntegrationTests;

internal sealed class ShowServerException : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is BadHttpRequestException)
            return false;   // stays a normal 400

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsync(exception.ToString(), ct);
        return true;
    }
}