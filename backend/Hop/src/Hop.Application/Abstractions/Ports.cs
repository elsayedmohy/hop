using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Models;
using Hop.Application.Features.Links.Queries.GetLinks;
using Hop.Domain.Links;
using Hop.Domain.Users;

namespace Hop.Application.Abstractions;

public interface ILinkRepository
{
    Task AddAsync(Link link, CancellationToken cancellationToken = default);
    
    Task<Link?> GetByIdAsync(LinkId id, CancellationToken cancellationToken = default);

    void Remove(Link link);
    
    Task<bool> CodeExistsAsync(ShortCode code, CancellationToken cancellationToken = default);
}

public interface ILinkIdGenerator
{
    ValueTask<LinkId> NextAsync(CancellationToken cancellationToken = default);
}

public interface IShortCodeGenerator
{
    ShortCode Generate(LinkId id);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUser
{
    UserId? UserId { get; }
}

// Read side for links: returns flat rows straight from the database (no tracking, no aggregate)
public interface ILinkQueries
{
    Task<PagedResult<LinkReadModel>> GetPageForOwnerAsync(
        UserId owner,
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default);

    Task<LinkReadModel?> GetForOwnerAsync(
        LinkId id,
        UserId owner,
        CancellationToken cancellationToken = default);
}

public interface ILinkResolver
{
    ValueTask<ResolvedLink?> ResolveAsync(
        ShortCode code,
        CancellationToken cancellationToken = default
        );
}