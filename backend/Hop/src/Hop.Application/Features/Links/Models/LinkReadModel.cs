namespace Hop.Application.Features.Links.Models;

public sealed record LinkReadModel(
    long Id,
    string Code,
    string LongUrl,
    bool IsActive,
    bool IsCustomAlias,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt,
    long ClickCount);