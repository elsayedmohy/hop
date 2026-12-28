namespace Hop.Api.Links.Models;

public sealed record UpdateLinkRequest(string? LongUrl, DateTimeOffset? ExpiresAt, bool RemoveExpiry, bool? IsActive);
