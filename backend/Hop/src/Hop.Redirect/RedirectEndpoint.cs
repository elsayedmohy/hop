using System.Text;
using Hop.Application.Features.Links.Queries.ResolveLink;
using Hop.Domain.Common;
using MediatR;

namespace Hop.Redirect;

public static class RedirectEndpoint
{
    private static readonly string[] Methods = [HttpMethods.Get, HttpMethods.Head];

    public static IEndpointRouteBuilder MapRedirect(this IEndpointRouteBuilder app)
    {
        app.MapMethods("/{code}", Methods, Handle);
        return app;
    }

    private static async Task<IResult> Handle(string code, HttpResponse response, ISender sender, CancellationToken ct)
    {
        // Every click must reach us, so it is counted and always uses the current target.
        response.Headers.CacheControl = "no-store";

        var result = await sender.Send(new ResolveLinkQuery(code), ct);

        return result.Match(
            target => Results.Redirect(target.Url),   // 302
            error => error.Type switch
            {
                ErrorType.NotFound => Page(StatusCodes.Status404NotFound, "Link not found",
                    "Check the address, or ask the person who shared it."),
                ErrorType.Gone => Page(StatusCodes.Status410Gone, "Link expired",
                    "This link is no longer available."),
                _ => Page(StatusCodes.Status500InternalServerError, "Something went wrong",
                    "Please try again in a moment.")
            });
    }

    // Visitors are people in a browser, so they get a page, not JSON. Fixed text only: never echo the code.
    private static IResult Page(int status, string title, string message) => Results.Content(
        $$"""
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>{{title}}</title>
          <style>body{font-family:system-ui,sans-serif;display:grid;place-content:center;min-height:100vh;margin:0;text-align:center}</style>
        </head>
        <body><h1>{{title}}</h1><p>{{message}}</p></body>
        </html>
        """,
        "text/html", Encoding.UTF8, status);
}