using Hop.Application.Abstractions;
using Hop.Domain.Common;
using Hop.Domain.Links;

namespace Hop.Application.Features.Links.Common;

internal static class OwnedLinkLoader
{

    public static async Task<Result<Link>> LoadAsync(
        ILinkRepository links,
        ICurrentUser currentUser,
        long id ,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } owner)
            return LinkErrors.SignInRequired;

        if (id <= 0)
            return LinkErrors.NotFound;

        var link = await links.GetByIdAsync(new LinkId(id), cancellationToken);

        if (link is null || !link.IsOwnedBy(owner))
            return LinkErrors.NotFound;

        return link;
    }
    
}