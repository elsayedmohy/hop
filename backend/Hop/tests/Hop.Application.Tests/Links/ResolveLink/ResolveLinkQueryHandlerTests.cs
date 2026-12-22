using Hop.Application.Abstractions;
using Hop.Application.Features.Links.Models;
using Hop.Application.Features.Links.Queries.ResolveLink;
using Hop.Application.Tests.Fakes;
using Hop.Domain.Links;

namespace Hop.Application.Tests.Links.ResolveLink;

public class ResolveLinkQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeLinkResolver _resolver = new();

    private Task<Domain.Common.Result<RedirectTarget>> Resolve(string code) =>
        new ResolveLinkQueryHandler(_resolver, new FixedTimeProvider(Now)).Handle(new ResolveLinkQuery(code), CancellationToken.None);

    [Fact]
    public async Task Active_link_resolves_to_its_url()
    {
        _resolver.Links["aB3xK9q"] = new ResolvedLink(42, "https://example.com/page", true, null);

        var result = await Resolve("aB3xK9q");

        Assert.True(result.IsSuccess);
        Assert.Equal(new RedirectTarget(42, "https://example.com/page"), result.Value);
    }

    [Fact]
    public async Task Unknown_code_is_not_found()
    {
        Assert.Equal(LinkErrors.NotFound, (await Resolve("nothere")).Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("../etc/passwd")]
    public async Task Malformed_code_is_not_found_without_a_lookup(string code)
    {
        Assert.Equal(LinkErrors.NotFound, (await Resolve(code)).Error);
        Assert.Equal(0, _resolver.Calls);
    }

    [Fact]
    public async Task Disabled_link_is_not_found()
    {
        _resolver.Links["off-link"] = new ResolvedLink(1, "https://example.com", false, null);

        Assert.Equal(LinkErrors.NotFound, (await Resolve("off-link")).Error);
    }

    [Fact]
    public async Task Expired_link_is_gone()
    {
        _resolver.Links["old-link"] = new ResolvedLink(1, "https://example.com", true, Now.AddMinutes(-1));

        var result = await Resolve("old-link");

        Assert.Equal(LinkErrors.Expired, result.Error);
        Assert.Equal(Domain.Common.ErrorType.Gone, result.Error.Type);
    }

    [Fact]
    public async Task Link_works_until_its_expiry()
    {
        _resolver.Links["soon"] = new ResolvedLink(1, "https://example.com", true, Now.AddSeconds(1));

        Assert.True((await Resolve("soon")).IsSuccess);
    }

    [Fact]
    public async Task Codes_are_case_sensitive()
    {
        _resolver.Links["AbCd"] = new ResolvedLink(1, "https://example.com", true, null);

        Assert.Equal(LinkErrors.NotFound, (await Resolve("abcd")).Error);
    }
}

internal sealed class FakeLinkResolver : ILinkResolver
{
    public Dictionary<string, ResolvedLink> Links { get; } = new(StringComparer.Ordinal);
    public int Calls { get; private set; }

    public ValueTask<ResolvedLink?> ResolveAsync(ShortCode code, CancellationToken cancellationToken = default)
    {
        Calls++;
        return ValueTask.FromResult(Links.GetValueOrDefault(code.Value));
    }
}