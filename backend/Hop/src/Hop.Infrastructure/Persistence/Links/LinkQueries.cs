using Hop.Application.Abstractions;
using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Links;
using Hop.Domain.Users;
using Microsoft.EntityFrameworkCore;


namespace Hop.Infrastructure.Persistence.Links;

internal sealed class LinkQueries(HopDbContext db) : ILinkQueries
{
    public async Task<PagedResult<LinkReadModel>> GetPageForOwnerAsync(UserId owner, int page, int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var ownerId = owner.Value;
        var pattern = search is null ? null : $"%{EscapeLike(search)}%";
        var skip = (page - 1) * pageSize;

        var total = await db.Database.SqlQuery<int>($$"""
                                                      SELECT COUNT(*) AS [VALUE]
                                                      FROM Links
                                                      WHERE OwnerId = {{ownerId}}
                                                      AND ({{pattern}} IS NULL
                                                        OR ShortCode COLLATE Latin1_General_100_CI_AS LIKE {pattern}
                                                        OR LongUrl   COLLATE Latin1_General_100_CI_AS LIKE {pattern})
                                                      """).SingleAsync(cancellationToken);
        if (total == 0 || skip >= total)
            return new PagedResult<LinkReadModel>([], page, pageSize, total);

        var rows = await db.Database.SqlQuery<LinkReadModel>($"""
                                                              SELECT Id, ShortCode AS Code, LongUrl, IsActive, IsCustomAlias, ExpiresAt, CreatedAt, ClickCount
                                                              FROM Links
                                                              WHERE OwnerId = {ownerId}
                                                                AND ({pattern} IS NULL
                                                                     OR ShortCode COLLATE Latin1_General_100_CI_AS LIKE {pattern}
                                                                     OR LongUrl   COLLATE Latin1_General_100_CI_AS LIKE {pattern})
                                                              ORDER BY CreatedAt DESC, Id DESC
                                                              OFFSET {skip} ROWS FETCH NEXT {pageSize} ROWS ONLY
                                                              """).ToListAsync(cancellationToken);

        return new PagedResult<LinkReadModel>(rows, page, pageSize, total);
    }

    public Task<LinkReadModel?> GetForOwnerAsync(LinkId id, UserId owner, CancellationToken cancellationToken = default)
    {
        var linkId = id.Value;
        var ownerId = owner.Value;

        return db.Database.SqlQuery<LinkReadModel>($"""
                                                    SELECT Id, ShortCode AS Code, LongUrl, IsActive, IsCustomAlias, ExpiresAt, CreatedAt, ClickCount
                                                    FROM Links
                                                    WHERE Id = {linkId} AND OwnerId = {ownerId}
                                                    """).SingleOrDefaultAsync(cancellationToken);
    }

    private static string EscapeLike(string value) =>
        value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
}