using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hop.Application.Abstractions;
using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Commands.CreateLink;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Links;
using Microsoft.EntityFrameworkCore;

namespace Hop.IntegrationTests;

[Collection(HopCollection.Name)]
public class LinkApiTests(HopFixture hop)
{
    private readonly Guid _user = Guid.NewGuid();

    private static string NewAlias() => "t" + Guid.NewGuid().ToString("N")[..12];

    private async Task<CreateLinkResponse> Create(string url = "https://example.com/page", string? alias = null)
    {
        var response = await hop.Api(_user).PostAsJsonAsync("/api/links", new { longUrl = url, customAlias = alias });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreateLinkResponse>(HopFixture.Json))!;
    }

    private async Task<PagedResult<LinkDto>> List(string query = "")
    {
        var response = await hop.Api(_user).GetAsync($"/api/links{query}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<PagedResult<LinkDto>>(body, HopFixture.Json)!;
    }

    [Fact]
    public async Task Created_link_can_be_read_back()
    {
        var created = await Create();

        var link = await hop.Api(_user).GetFromJsonAsync<LinkDto>($"/api/links/{created.Id}", HopFixture.Json);

        Assert.Equal(created.Code, link!.Code);
        Assert.Equal("https://example.com/page", link.LongUrl);
        Assert.Equal($"https://hop.test/{created.Code}", link.ShortUrl);
        Assert.Equal(LinkStatus.Active, link.Status);
    }

    [Fact]
    public async Task Click_count_comes_from_the_database()
    {
        var created = await Create();
        await hop.WithDb(db => db.Database.ExecuteSqlAsync(
            $"UPDATE Links SET ClickCount = {42L} WHERE Id = {created.Id}"));

        Assert.Equal(42, Assert.Single((await List()).Items).ClickCount);
    }

    [Fact]
    public async Task List_is_paged_newest_first_and_only_mine()
    {
        var first = await Create("https://example.com/1");
        var second = await Create("https://example.com/2");
        var third = await Create("https://example.com/3");
        await hop.Api(Guid.NewGuid()).PostAsJsonAsync("/api/links", new { longUrl = "https://example.com/other" });

        var page1 = await List("?page=1&pageSize=2");
        var page2 = await List("?page=2&pageSize=2");

        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(new[] { third.Id, second.Id }, page1.Items.Select(l => l.Id));
        Assert.Equal(new[] { first.Id }, page2.Items.Select(l => l.Id));
    }

    [Fact]
    public async Task Search_ignores_case_and_treats_wildcards_as_text()
    {
        var percent = await Create("https://example.com/Sale?off=50%25");
        await Create("https://example.com/other");

        Assert.Equal(percent.Id, Assert.Single((await List("?search=SALE")).Items).Id);
        Assert.Equal(percent.Id, Assert.Single((await List("?search=%25")).Items).Id);   // a literal %
        Assert.Empty((await List("?search=_____")).Items);
    }

    [Fact]
    public async Task Same_alias_requested_at_once_is_given_to_exactly_one()
    {
        var alias = NewAlias();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            hop.Api(_user).PostAsJsonAsync("/api/links", new { longUrl = "https://example.com", customAlias = alias })));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Unique_index_rejects_a_duplicate_code()
    {
        var existing = await Create(alias: NewAlias());
        var duplicate = Link.Create(
            new LinkId(Random.Shared.NextInt64(1, 1_000_000_000)),
            ShortCode.Create(existing.Code).Value,
            LongUrl.Create("https://example.com").Value,
            owner: null, isCustomAlias: false, expiresAt: null, DateTimeOffset.UtcNow).Value;

        await hop.WithDb(async db =>
        {
            db.Links.Add(duplicate);
            await Assert.ThrowsAsync<DuplicateShortCodeException>(() => db.SaveChangesAsync());
        });
    }

    [Fact]
    public async Task Aliases_that_differ_only_by_case_are_different_links()
    {
        var alias = NewAlias();

        var lower = await Create("https://example.com/lower", alias);
        var upper = await Create("https://example.com/upper", alias.ToUpperInvariant());

        Assert.NotEqual(lower.Id, upper.Id);
    }

    [Fact]
    public async Task Another_user_cannot_see_change_or_delete_my_link()
    {
        var link = await Create();
        var stranger = hop.Api(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/links/{link.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PatchAsJsonAsync($"/api/links/{link.Id}", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/links/{link.Id}")).StatusCode);

        Assert.Equal(LinkStatus.Active, Assert.Single((await List()).Items).Status);
    }

    [Fact]
    public async Task Listing_without_signing_in_is_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await hop.Api().GetAsync("/api/links")).StatusCode);
    }

    [Fact]
    public async Task Invalid_input_returns_every_field_error()
    {
        var response = await hop.Api(_user).PostAsJsonAsync("/api/links", new { longUrl = "", customAlias = "a b" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);

        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("longUrl", out _));
        Assert.True(errors.TryGetProperty("customAlias", out _));
    }
}