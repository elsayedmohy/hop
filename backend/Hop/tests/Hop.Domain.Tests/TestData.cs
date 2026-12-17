using Hop.Domain.Links;
using Hop.Domain.Users;

namespace Hop.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    public static readonly UserId Owner = new(Guid.Parse("0193d5a0-0000-7000-8000-000000000001"));

    public static ShortCode Code(string value = "aB3xK9q") => ShortCode.Create(value).Value;

    public static LongUrl Url(string value = "https://example.com/some/long/path?x=1") => LongUrl.Create(value).Value;

    /// <summary>A valid, active link with no expiry and its LinkCreated event already cleared.</summary>
    public static Link NewLink(DateTimeOffset? expiresAt = null, UserId? owner = null)
    {
        var link = Domain.Links.Link.Create(
            new LinkId(42), Code(), Url(), owner ?? Owner, isCustomAlias: false, expiresAt, Now).Value;
        link.ClearDomainEvents();
        return link;
    }
}
