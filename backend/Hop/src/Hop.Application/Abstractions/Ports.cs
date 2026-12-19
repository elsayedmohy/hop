using Hop.Domain.Links;
using Hop.Domain.Users;

namespace Hop.Application.Abstractions;

public interface ILinkRepository
{
    Task AddAsync(Link link, CancellationToken cancellationToken = default);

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
