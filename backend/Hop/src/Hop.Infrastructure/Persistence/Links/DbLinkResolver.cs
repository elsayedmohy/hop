using Hop.Application.Abstractions;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Links;
using Microsoft.EntityFrameworkCore;

namespace Hop.Infrastructure.Persistence.Links;

internal sealed class DbLinkResolver(HopDbContext db) : ILinkResolver
{
    public async ValueTask<ResolvedLink?> ResolveAsync(ShortCode code, CancellationToken cancellationToken = default)
    {
        var value = code.Value;

        return await db.Database.SqlQuery<ResolvedLink>($"""
                                                         SELECT Id, LongUrl, IsActive, ExpiresAt
                                                         FROM Links
                                                         WHERE ShortCode = {value}
                                                         """).SingleOrDefaultAsync(cancellationToken);
    }
}