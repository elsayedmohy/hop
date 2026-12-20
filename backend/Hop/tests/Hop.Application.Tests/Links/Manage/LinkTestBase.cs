using Hop.Application.Common.Options;
using Hop.Application.Tests.Fakes;
using Hop.Domain.Links;
using Hop.Domain.Users;
using Microsoft.Extensions.Options;

namespace Hop.Application.Tests.Links.Manage;

/// <summary>Shared store, clock and users for the HOP-11 handler tests.</summary>
public abstract class LinkTestBase
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    protected static readonly UserId Owner = new(Guid.Parse("0193d5a0-0000-7000-8000-000000000001"));
    protected static readonly UserId Stranger = new(Guid.Parse("0193d5a0-0000-7000-8000-000000000002"));

    internal readonly InMemoryLinkRepository Links = new();
    internal readonly FakeUnitOfWork UnitOfWork = new();
    internal readonly FakeCurrentUser User = new(Owner);
    internal readonly FixedTimeProvider Clock = new(Now);
    internal readonly InMemoryLinkQueries Queries;

    protected static readonly IOptions<ShortLinkOptions> ShortLinks =
        Options.Create(new ShortLinkOptions { ShortDomain = "https://hop.test" });

    protected LinkTestBase() => Queries = new InMemoryLinkQueries(Links);

    /// <summary>Adds a saved link owned by <paramref name="owner"/>, created <paramref name="minutesAgo"/> before Now.</summary>
    protected Link Seed(long id, UserId? owner = null, string? url = null, int minutesAgo = 0,
                        DateTimeOffset? expiresAt = null, string? code = null)
    {
        var created = Now.AddMinutes(-minutesAgo);
        var link = Link.Create(
            new LinkId(id),
            ShortCode.Create(code ?? $"code{id}").Value,
            LongUrl.Create(url ?? $"https://example.com/{id}").Value,
            owner ?? Owner,
            isCustomAlias: code is not null,
            expiresAt,
            created).Value;

        return Links.Seed(link);
    }
}
