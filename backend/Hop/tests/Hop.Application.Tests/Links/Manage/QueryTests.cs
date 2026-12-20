using Hop.Application.Features.Links.Models;
using Hop.Application.Features.Links.Queries.GetLinkById;
using Hop.Application.Features.Links.Queries.GetLinks;
using Hop.Domain.Links;

namespace Hop.Application.Tests.Links.Manage;

public class GetLinksQueryHandlerTests : LinkTestBase
{
    private GetLinksQueryHandler Handler() => new(Queries, User, Clock, ShortLinks);

    [Fact]
    public async Task Returns_only_the_callers_links_newest_first()
    {
        Seed(1, minutesAgo: 30);
        Seed(2, minutesAgo: 10);
        Seed(3, owner: Stranger);

        var result = await Handler().Handle(new GetLinksQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new long[] { 2L, 1L }, result.Value.Items.Select(l => l.Id).ToArray());
        Assert.Equal(2, result.Value.TotalCount);
    }

    [Fact]
    public async Task Pages_through_results()
    {
        for (var i = 1; i <= 5; i++) Seed(i, minutesAgo: i);

        var page2 = (await Handler().Handle(new GetLinksQuery(Page: 2, PageSize: 2), CancellationToken.None)).Value;

        Assert.Equal(new long[] { 3L, 4L }, page2.Items.Select(l => l.Id).ToArray());
        Assert.Equal(5, page2.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.True(page2.HasNextPage);
        Assert.True(page2.HasPreviousPage);
    }

    [Fact]
    public async Task Page_past_the_end_is_empty_not_an_error()
    {
        Seed(1);

        var result = await Handler().Handle(new GetLinksQuery(Page: 9), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Items);
        Assert.Equal(1, result.Value.TotalCount);
    }

    [Fact]
    public async Task Search_matches_code_or_url_and_ignores_case()
    {
        Seed(1, url: "https://docs.example.com/guide");
        Seed(2, code: "Promo-2026");
        Seed(3, url: "https://other.org");

        var result = (await Handler().Handle(new GetLinksQuery(Search: "  PROMO "), CancellationToken.None)).Value;
        Assert.Equal(new long[] { 2L }, result.Items.Select(l => l.Id).ToArray());

        result = (await Handler().Handle(new GetLinksQuery(Search: "docs"), CancellationToken.None)).Value;
        Assert.Equal(new long[] { 1L }, result.Items.Select(l => l.Id).ToArray());
    }

    [Fact]
    public async Task Maps_short_url_status_and_click_count()
    {
        Seed(1, code: "my-alias", expiresAt: Now.AddDays(1));
        Queries.ClickCounts[1] = 42;

        var dto = Assert.Single((await Handler().Handle(new GetLinksQuery(), CancellationToken.None)).Value.Items);

        Assert.Equal("https://hop.test/my-alias", dto.ShortUrl);
        Assert.Equal(LinkStatus.Active, dto.Status);
        Assert.True(dto.IsCustomAlias);
        Assert.Equal(42, dto.ClickCount);
    }

    [Fact]
    public async Task Anonymous_caller_must_sign_in()
    {
        User.UserId = null;

        var result = await Handler().Handle(new GetLinksQuery(), CancellationToken.None);

        Assert.Equal(LinkErrors.SignInRequired, result.Error);
    }
}

public class GetLinkQueryHandlerTests : LinkTestBase
{
    private GetLinkByIdQueryHandler Handler() => new(Queries, User, Clock, ShortLinks);

    [Fact]
    public async Task Returns_own_link()
    {
        Seed(7);

        var result = await Handler().Handle(new GetLinkByIdQuery(7), CancellationToken.None);

        Assert.Equal("code7", result.Value.Code);
    }

    [Fact]
    public async Task Someone_elses_link_is_not_found()
    {
        Seed(7, owner: Stranger);

        Assert.Equal(LinkErrors.NotFound, (await Handler().Handle(new GetLinkByIdQuery(7), CancellationToken.None)).Error);
    }

    [Theory]
    [InlineData(999)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Missing_or_invalid_id_is_not_found(long id)
    {
        Assert.Equal(LinkErrors.NotFound, (await Handler().Handle(new GetLinkByIdQuery(id), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Expired_link_shows_as_expired_even_when_active()
    {
        Seed(7, expiresAt: Now.AddHours(1));
        Clock.Now = Now.AddHours(2);

        Assert.Equal(LinkStatus.Expired, (await Handler().Handle(new GetLinkByIdQuery(7), CancellationToken.None)).Value.Status);
    }

    [Fact]
    public async Task Anonymous_caller_must_sign_in()
    {
        User.UserId = null;

        Assert.Equal(LinkErrors.SignInRequired, (await Handler().Handle(new GetLinkByIdQuery(7), CancellationToken.None)).Error);
    }
}

public class GetLinksQueryValidatorTests
{
    private static IReadOnlyList<string> Codes(GetLinksQuery q) =>
        new GetLinksQueryValidator().Validate(q).Errors.Select(e => e.ErrorCode).ToList();

    [Fact]
    public void Defaults_are_valid() => Assert.Empty(Codes(new GetLinksQuery()));

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Page_below_one_fails(int page) => Assert.Contains("Page.Invalid", Codes(new GetLinksQuery(Page: page)));

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Page_size_out_of_range_fails(int size) => Assert.Contains("PageSize.Invalid", Codes(new GetLinksQuery(PageSize: size)));

    [Fact]
    public void Long_search_fails() => Assert.Contains("Search.TooLong", Codes(new GetLinksQuery(Search: new string('a', 101))));
}
