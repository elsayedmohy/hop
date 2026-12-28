using Hop.Domain.Links;

namespace Hop.Domain.Tests.Links;

public class ShortCodeTests
{
    [Theory]
    [InlineData("abcd")]
    [InlineData("aB3xK9q")]
    [InlineData("my-alias_2026")]
    [InlineData("abcdefghijklmnop")] // 16 chars
    public void Valid_codes_are_accepted(string value)
    {
        var result = ShortCode.Create(value);

        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]               // too short
    [InlineData("abcdefghijklmnopq")] // 17 chars
    [InlineData("has space")]
    [InlineData("slash/no")]
    [InlineData("مرحبا123")]          // non-ASCII letters
    public void Invalid_codes_are_rejected(string? value)
    {
        var result = ShortCode.Create(value);

        Assert.True(result.IsFailure);
        Assert.Equal(LinkErrors.InvalidCode, result.Error);
    }

    [Fact]
    public void Codes_are_case_sensitive_and_compare_by_value()
    {
        Assert.Equal(ShortCode.Create("abcD").Value, ShortCode.Create("abcD").Value);
        Assert.NotEqual(ShortCode.Create("abcD").Value, ShortCode.Create("abcd").Value);
    }
}

public class LongUrlTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/path")]
    [InlineData("https://sub.example.co.uk:8443/a/b?q=1&r=2#frag")]
    public void Http_and_https_urls_are_accepted(string value)
    {
        Assert.True(LongUrl.Create(value).IsSuccess);
    }

    [Fact]
    public void Host_is_lower_cased_but_path_and_query_are_kept()
    {
        var url = LongUrl.Create("  HTTPS://Example.COM/Some/Path?Q=AbC  ").Value;

        Assert.Equal("example.com", url.Host);
        Assert.Equal("https://example.com/Some/Path?Q=AbC", url.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_url_is_rejected(string? value)
    {
        Assert.Equal(LinkErrors.UrlEmpty, LongUrl.Create(value).Error);
    }

    [Fact]
    public void Url_over_max_length_is_rejected()
    {
        var value = "https://example.com/" + new string('a', LongUrl.MaxLength);

        Assert.Equal(LinkErrors.UrlTooLong, LongUrl.Create(value).Error);
    }

    [Theory]
    [InlineData("example.com")]      // no scheme
    [InlineData("/relative/path")]
    [InlineData("not a url")]
    public void Non_absolute_urls_are_rejected(string value)
    {
        Assert.Equal(LinkErrors.UrlInvalid, LongUrl.Create(value).Error);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("ftp://example.com/file")]
    [InlineData("file:///etc/passwd")]
    public void Unsafe_schemes_are_rejected(string value)
    {
        Assert.Equal(LinkErrors.UrlSchemeNotAllowed, LongUrl.Create(value).Error);
    }

    [Fact]
    public void Credentials_in_url_are_rejected()
    {
        Assert.Equal(LinkErrors.UrlInvalid, LongUrl.Create("https://user:pass@example.com").Error);
    }

    [Fact]
    public void FromTrusted_rebuilds_the_same_value()
    {
        var original = LongUrl.Create("https://Example.com/x").Value;

        Assert.Equal(original, LongUrl.FromTrusted(original.Value));
    }
    
    [Fact]
    public void Arabic_host_and_path_are_stored_as_ascii()
    {
        var url = LongUrl.Create("https://موقع.السعودية:8443/خبر?q=سلام").Value;

        Assert.True(System.Text.Ascii.IsValid(url.Value));
        Assert.True(url.Value.StartsWith("https://xn--"));
        Assert.True(url.Value.Contains(":8443/"));
        Assert.Equal(url, LongUrl.FromTrusted(url.Value));
    }

    [Fact]
    public void Url_that_is_too_long_once_escaped_is_rejected()
    {
        // 1,020 characters as typed, but each Arabic letter becomes 6 when escaped.
        var value = "https://example.com/" + new string('م', 1000);

        Assert.Equal(LinkErrors.UrlTooLong, LongUrl.Create(value).Error);
    }
}
