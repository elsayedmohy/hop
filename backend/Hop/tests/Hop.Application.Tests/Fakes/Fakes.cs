using Hop.Application.Abstractions;
using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Links;
using Hop.Domain.Users;

namespace Hop.Application.Tests.Fakes;

internal sealed class InMemoryLinkRepository : ILinkRepository
{
    public List<Link> Added { get; } = [];
    public HashSet<string> ExistingCodes { get; } = new(StringComparer.Ordinal);

    public Task AddAsync(Link link, CancellationToken cancellationToken = default)
    {
        Added.Add(link);
        ExistingCodes.Add(link.Code.Value);
        return Task.CompletedTask;
    }

    public Task<bool> CodeExistsAsync(ShortCode code, CancellationToken cancellationToken = default) =>
        Task.FromResult(ExistingCodes.Contains(code.Value));

    public List<Link> Removed { get; } = [];

    public Task<Link?> GetByIdAsync(LinkId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Added.Except(Removed).FirstOrDefault(l => l.Id == id));

    public void Remove(Link link) => Removed.Add(link);

    /// <summary>Puts an existing link in the store, as if loaded from the database (no pending events).</summary>
    public Link Seed(Link link)
    {
        link.ClearDomainEvents();
        Added.Add(link);
        ExistingCodes.Add(link.Code.Value);
        return link;
    }
}

/// <summary>Read side over the same in-memory links, newest first, like the real query.</summary>
internal sealed class InMemoryLinkQueries(InMemoryLinkRepository store) : ILinkQueries
{
    public Dictionary<long, long> ClickCounts { get; } = [];

    public Task<PagedResult<LinkReadModel>> GetPageForOwnerAsync(
        UserId owner, int page, int pageSize, string? search, CancellationToken cancellationToken = default)
    {
        var mine = Owned(owner)
            .Where(l => search is null
                        || l.Code.Value.Contains(search, StringComparison.OrdinalIgnoreCase)
                        || l.Target.Value.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id.Value)
            .ToList();

        var items = mine.Skip((page - 1) * pageSize).Take(pageSize).Select(ToRow).ToList();
        return Task.FromResult(new PagedResult<LinkReadModel>(items, page, pageSize, mine.Count));
    }

    public Task<LinkReadModel?> GetForOwnerAsync(LinkId id, UserId owner, CancellationToken cancellationToken = default) =>
        Task.FromResult(Owned(owner).Where(l => l.Id == id).Select(ToRow).FirstOrDefault());

    private IEnumerable<Link> Owned(UserId owner) =>
        store.Added.Except(store.Removed).Where(l => l.IsOwnedBy(owner));

    private LinkReadModel ToRow(Link l) => new(
        l.Id.Value, l.Code.Value, l.Target.Value, l.IsActive, l.IsCustomAlias,
        l.ExpiresAt, l.CreatedAt, ClickCounts.GetValueOrDefault(l.Id.Value));
}

internal sealed class SequentialLinkIdGenerator(long start = 1000) : ILinkIdGenerator
{
    private long _next = start;
    public int Calls { get; private set; }

    public ValueTask<LinkId> NextAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return ValueTask.FromResult(new LinkId(_next++));
    }
}

/// <summary>Predictable codes: id 1000 → "gen1000".</summary>
internal sealed class FakeShortCodeGenerator : IShortCodeGenerator
{
    public ShortCode Generate(LinkId id) => ShortCode.Create($"gen{id.Value}").Value;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCalls { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCalls++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeCurrentUser(UserId? userId = null) : ICurrentUser
{
    public UserId? UserId { get; set; } = userId;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
