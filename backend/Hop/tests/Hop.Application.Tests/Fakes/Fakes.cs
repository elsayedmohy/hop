using Hop.Application.Abstractions;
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
