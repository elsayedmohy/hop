using Hop.Domain.Clicks;
using Hop.Domain.Links;
using static Hop.Domain.Tests.TestData;

namespace Hop.Domain.Tests.Clicks;

public class ClickEventTests
{
    private static readonly byte[] Hash = new byte[32];

    [Fact]
    public void Create_keeps_request_data()
    {
        var click = ClickEvent.Create(new LinkId(42), Now, Hash, "https://google.com/", "Mozilla/5.0");

        Assert.Equal(new LinkId(42), click.LinkId);
        Assert.Equal(Now, click.OccurredAt);
        Assert.Equal("https://google.com/", click.Referrer);
        Assert.Equal(DeviceType.Unknown, click.DeviceType);
        Assert.Null(click.Country);
    }

    [Fact]
    public void Long_referrer_and_user_agent_are_cut_to_column_size()
    {
        var longText = new string('x', 1000);

        var click = ClickEvent.Create(new LinkId(1), Now, Hash, longText, longText);

        Assert.Equal(ClickEvent.MaxReferrerLength, click.Referrer!.Length);
        Assert.Equal(ClickEvent.MaxUserAgentLength, click.UserAgent!.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Blank_referrer_becomes_null(string? referrer)
    {
        Assert.Null(ClickEvent.Create(new LinkId(1), Now, Hash, referrer, null).Referrer);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    [InlineData(64)]
    public void Ip_hash_must_be_32_bytes(int length)
    {
        Assert.Throws<ArgumentException>(() =>
            ClickEvent.Create(new LinkId(1), Now, new byte[length], null, null));
    }

    [Fact]
    public void Enrich_adds_country_and_device_without_changing_the_original()
    {
        var click = ClickEvent.Create(new LinkId(1), Now, Hash, null, null);

        var enriched = click.Enrich("eg", DeviceType.Mobile);

        Assert.Equal("EG", enriched.Country);
        Assert.Equal(DeviceType.Mobile, enriched.DeviceType);
        Assert.Null(click.Country);
    }

    [Theory]
    [InlineData("EGY")]
    [InlineData("")]
    [InlineData(null)]
    public void Enrich_ignores_country_that_is_not_two_letters(string? country)
    {
        var click = ClickEvent.Create(new LinkId(1), Now, Hash, null, null);

        Assert.Null(click.Enrich(country, DeviceType.Desktop).Country);
    }
}
