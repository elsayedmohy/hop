using Hop.Application.Abstractions;
using Hop.Domain.Links;
using Microsoft.EntityFrameworkCore;

namespace Hop.Infrastructure.Persistence.Links;

internal sealed class LinkRepository(HopDbContext db) : ILinkRepository
{
    public async Task AddAsync(Link link, CancellationToken cancellationToken = default) =>
        await db.Links.AddAsync(link, cancellationToken);

    public async Task<Link?> GetByIdAsync(LinkId id, CancellationToken cancellationToken = default) =>
        await db.Links.FindAsync([id], cancellationToken);

    public Task<bool> CodeExistsAsync(ShortCode code, CancellationToken cancellationToken = default) =>
        db.Links.AnyAsync(l => l.Code == code, cancellationToken);

    public void Remove(Link link) => db.Links.Remove(link);
}