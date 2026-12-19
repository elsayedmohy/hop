namespace Hop.Application.Features.Links.Commands.CreateLink;

public sealed record CreateLinkResponse(
    long Id,
    string Code,
    string ShortUrl,
    string LongUrl,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt);