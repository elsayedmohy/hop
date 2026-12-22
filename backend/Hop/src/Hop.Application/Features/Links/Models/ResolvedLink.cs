namespace Hop.Application.Features.Links.Models;

public sealed record ResolvedLink(
    long Id,
    string LongUrl,
    bool IsActive,
    DateTimeOffset? ExpiresAt)
{
    public bool IsExpired(DateTimeOffset now) => ExpiresAt is not null && ExpiresAt <= now;
}