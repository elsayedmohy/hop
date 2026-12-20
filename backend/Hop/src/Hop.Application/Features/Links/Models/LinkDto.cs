using Hop.Application.Common.Options;

namespace Hop.Application.Features.Links.Models;


public enum LinkStatus
{
    Active,
    Disabled,
    Expired
}

public record LinkDto(
    long Id,
    string Code,
    string ShortUrl,
    string LongUrl,
    LinkStatus Status,
    bool IsCustomAlias,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt,
    long ClickCount)
{
    public static LinkDto From(LinkReadModel row, ShortLinkOptions options, DateTimeOffset now) => new(
        row.Id,
        row.Code,
        options.BuildShortUrl(row.Code),
        row.LongUrl,
        StatusOf(row.IsActive, row.ExpiresAt, now),
        row.IsCustomAlias,
        row.ExpiresAt,
        row.CreatedAt,
        row.ClickCount);

    public static LinkStatus StatusOf(bool isActive, DateTimeOffset? expiresAt, DateTimeOffset now) =>
        expiresAt is not null && expiresAt <= now ? LinkStatus.Expired
        : isActive ? LinkStatus.Active
        : LinkStatus.Disabled;
}