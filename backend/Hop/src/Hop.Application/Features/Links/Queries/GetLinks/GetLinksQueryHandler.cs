using Hop.Application.Abstractions;
using Hop.Application.Common.Models;
using Hop.Application.Common.Options;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;
using Microsoft.Extensions.Options;

namespace Hop.Application.Features.Links.Queries.GetLinks;

public class GetLinksQueryHandler(
    ILinkQueries queries,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IOptions<ShortLinkOptions> options) : IRequestHandler<GetLinksQuery , Result<PagedResult<LinkDto>>>
{
    public async Task<Result<PagedResult<LinkDto>>> Handle(GetLinksQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } owner)
            return LinkErrors.SignInRequired;

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var page = await queries.GetPageForOwnerAsync(owner, query.Page, query.PageSize, search, cancellationToken);

        
        var now = timeProvider.GetUtcNow();

        return page.Map(row => LinkDto.From(row, options.Value, now));
    }
}