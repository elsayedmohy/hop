using Hop.Api.Common;
using Hop.Api.Links.Models;
using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Commands.CreateLink;
using Hop.Application.Features.Links.Commands.DeleteLink;
using Hop.Application.Features.Links.Commands.UpdateLink;
using Hop.Application.Features.Links.Models;
using Hop.Application.Features.Links.Queries.GetLinkById;
using Hop.Application.Features.Links.Queries.GetLinks;
using MediatR;

namespace Hop.Api.Links;


public static class LinkEndpoints
{
    public static IEndpointRouteBuilder MapLinkEndpoints(this IEndpointRouteBuilder app)
    {
        var links = app.MapGroup("/api/links").WithTags("Links");

        links.MapPost("/", Create)
            .Produces<CreateLinkResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        links.MapGet("/", GetPage)
            .Produces<PagedResult<LinkDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        links.MapGet("/{id:long}", GetById)
            .Produces<LinkDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        links.MapPatch("/{id:long}", Update)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        links.MapDelete("/{id:long}", Delete)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> Create(CreateLinkRequest request, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(
            new CreateLinkCommand(request.LongUrl, request.CustomAlias, request.ExpiresAt), ct);

        return result.Match(link => Results.Created($"/api/links/{link.Id}", link), e => e.ToProblem());
    }

    private static async Task<IResult> GetPage(
        ISender sender, CancellationToken ct,
        int page = 1, int pageSize = GetLinksQuery.DefaultPageSize, string? search = null)
    {
        var result = await sender.Send(new GetLinksQuery(page, pageSize, search), ct);
        return result.Match(Results.Ok, e => e.ToProblem());
    }

    private static async Task<IResult> GetById(long id, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new GetLinkByIdQuery(id), ct);
        return result.Match(Results.Ok, e => e.ToProblem());
    }

    private static async Task<IResult> Update(long id, UpdateLinkRequest request, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateLinkCommand(id, request.LongUrl, request.ExpiresAt, request.RemoveExpiry, request.IsActive), ct);

        return result.Match(Results.NoContent, e => e.ToProblem());
    }

    private static async Task<IResult> Delete(long id, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteLinkCommand(id), ct);
        return result.Match(Results.NoContent, e => e.ToProblem());
    }
}