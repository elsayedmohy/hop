namespace Hop.Api.Links.Models;

public sealed record CreateLinkRequest(string LongUrl, string? CustomAlias, DateTimeOffset? ExpiresAt);