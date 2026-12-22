using Hop.Application.Abstractions;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;

namespace Hop.Application.Features.Links.Queries.ResolveLink;

public sealed class ResolveLinkQueryHandler(ILinkResolver resolver, TimeProvider timeProvider)
    : IRequestHandler<ResolveLinkQuery, Result<RedirectTarget>>
{
    public async Task<Result<RedirectTarget>> Handle(ResolveLinkQuery query, CancellationToken cancellationToken)
    {
        var code = ShortCode.Create(query.Code);
        if (code.IsFailure)
            return LinkErrors.NotFound;

        var link = await resolver.ResolveAsync(code.Value, cancellationToken);

        if (link is null || !link.IsActive)
            return LinkErrors.NotFound;

        if (link.IsExpired(timeProvider.GetUtcNow()))
            return LinkErrors.Expired;

        return new RedirectTarget(link.Id, link.LongUrl);
    }
}