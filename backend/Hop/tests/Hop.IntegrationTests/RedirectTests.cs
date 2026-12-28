using System.Net;
using System.Net.Http.Json;
using Hop.Application.Features.Links.Commands.CreateLink;
using Microsoft.EntityFrameworkCore;

namespace Hop.IntegrationTests;

[Collection(HopCollection.Name)]
public class RedirectTests(HopFixture hop)
{
    private readonly HttpClient _api = hop.Api(Guid.NewGuid());
    private readonly HttpClient _redirect = hop.Redirect();

    private async Task<CreateLinkResponse> Create(string url = "https://example.com/page")
    {
        var response = await _api.PostAsJsonAsync("/api/links", new { longUrl = url });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateLinkResponse>(HopFixture.Json))!;
    }

    [Fact]
    public async Task New_link_redirects_with_302_and_is_not_cached()
    {
        var link = await Create("https://example.com/a?b=1&c=2");

        var response = await _redirect.GetAsync($"/{link.Code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://example.com/a?b=1&c=2", response.Headers.Location!.OriginalString);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Arabic_domain_redirects()
    {
        var link = await Create("https://موقع.السعودية/خبر");

        var response = await _redirect.GetAsync($"/{link.Code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.StartsWith("https://xn--", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Changed_target_is_used_straight_away()
    {
        var link = await Create();

        var patch = await _api.PatchAsJsonAsync($"/api/links/{link.Id}", new { longUrl = "https://example.com/new" });
        Assert.Equal(HttpStatusCode.NoContent, patch.StatusCode);

        var response = await _redirect.GetAsync($"/{link.Code}");
        Assert.Equal("https://example.com/new", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Disabled_link_is_404_until_enabled_again()
    {
        var link = await Create();

        await _api.PatchAsJsonAsync($"/api/links/{link.Id}", new { isActive = false });
        Assert.Equal(HttpStatusCode.NotFound, (await _redirect.GetAsync($"/{link.Code}")).StatusCode);

        await _api.PatchAsJsonAsync($"/api/links/{link.Id}", new { isActive = true });
        Assert.Equal(HttpStatusCode.Found, (await _redirect.GetAsync($"/{link.Code}")).StatusCode);
    }

    [Fact]
    public async Task Deleted_link_is_404()
    {
        var link = await Create();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeleteAsync($"/api/links/{link.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _redirect.GetAsync($"/{link.Code}")).StatusCode);
    }

    [Fact]
    public async Task Expired_link_is_410()
    {
        var link = await Create();
        await hop.WithDb(db => db.Database.ExecuteSqlAsync(
            $"UPDATE Links SET ExpiresAt = {DateTimeOffset.UtcNow.AddMinutes(-1)} WHERE Id = {link.Id}"));

        Assert.Equal(HttpStatusCode.Gone, (await _redirect.GetAsync($"/{link.Code}")).StatusCode);
    }

    [Theory]
    [InlineData("/nothere1")]
    [InlineData("/favicon.ico")]
    [InlineData("/ab")]
    public async Task Unknown_or_malformed_code_is_404(string path)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _redirect.GetAsync(path)).StatusCode);
    }
}