using System.Text;
using Hop.Domain.Common;

namespace Hop.Domain.Links;


public sealed record LongUrl
{
    public const int MaxLength = 2048;

    public string Value { get; }

    public string Host { get; }

    private LongUrl(string value, string host)
    {
        Value = value;
        Host = host;
    }

    public static Result<LongUrl> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return LinkErrors.UrlEmpty;

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
            return LinkErrors.UrlTooLong;

        if (trimmed[0] is '/' or '\\' || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            return LinkErrors.UrlInvalid;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return LinkErrors.UrlSchemeNotAllowed;

        if (string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
            return LinkErrors.UrlInvalid;

        var normalized = Ascii.IsValid(uri.Host)
            ? uri.AbsoluteUri
            : new UriBuilder(uri) { Host = uri.IdnHost }.Uri.AbsoluteUri;

        if (normalized.Length > MaxLength)
            return LinkErrors.UrlTooLong;

        return new LongUrl(normalized, uri.IdnHost.ToLowerInvariant());
    }

    public static LongUrl FromTrusted(string value) =>
        new(value, new Uri(value).IdnHost.ToLowerInvariant());

    public override string ToString() => Value;
}