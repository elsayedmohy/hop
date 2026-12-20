using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Features.Links.Queries.GetLinks;

public sealed record GetLinksQuery(
    int Page = 1,
    int PageSize = GetLinksQuery.DefaultPageSize,
    string? Search = null) : IRequest<Result<PagedResult<LinkDto>>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;
}