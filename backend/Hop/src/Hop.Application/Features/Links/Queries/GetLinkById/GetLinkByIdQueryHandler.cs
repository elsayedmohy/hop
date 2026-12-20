using Hop.Application.Abstractions;
using Hop.Application.Common.Options;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;
using Microsoft.Extensions.Options;

namespace Hop.Application.Features.Links.Queries.GetLinkById;

public class GetLinkByIdQueryHandler(ILinkQueries queries,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IOptions<ShortLinkOptions> options) : IRequestHandler<GetLinkByIdQuery , Result<LinkDto>>
{
    public async Task<Result<LinkDto>> Handle(GetLinkByIdQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } owner)
            return LinkErrors.SignInRequired;

        if (query.Id <= 0)
            return LinkErrors.NotFound;
        
        var row = await queries.GetForOwnerAsync(new LinkId(query.Id), owner ,
            cancellationToken);
        
        if (row is null)
            return LinkErrors.NotFound;
        
        var now = timeProvider.GetUtcNow();

        return LinkDto.From(row, options.Value, now);
    }
}

