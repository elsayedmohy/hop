using Hop.Domain.Links;

namespace Hop.Domain.Clicks;

public enum DeviceType : byte
{
    Unknown = 0,
    Desktop = 1,
    Mobile = 2,
    Tablet = 3,
    Bot = 4
}


public sealed record ClickEvent
{
    public const int MaxReferrerLength = 512;
    public const int MaxUserAgentLength = 512;

    public required LinkId LinkId { get; init; }
    public required DateTimeOffset OccurredAt { get; init; }

    public string? Referrer { get; init; }
    public string? UserAgent { get; init; }

    public required byte[] IpHash { get; init; }

    public string? Country { get; init; }

    public DeviceType DeviceType { get; init; } = DeviceType.Unknown;

    // Builds an event from raw request data, trimming fields to their column sizes
    public static ClickEvent Create(
        LinkId linkId, DateTimeOffset occurredAt, byte[] ipHash, string? referrer, string? userAgent) =>
        new()
        {
            LinkId = linkId,
            OccurredAt = occurredAt,
            IpHash = ipHash.Length == 32
                ? ipHash
                : throw new ArgumentException("IpHash must be a 32-byte SHA-256.", nameof(ipHash)),
            Referrer = Truncate(referrer, MaxReferrerLength),
            UserAgent = Truncate(userAgent, MaxUserAgentLength)
        };

    public ClickEvent Enrich(string? country, DeviceType deviceType) =>
        this with
        {
            Country = country is { Length: 2 } ? country.ToUpperInvariant() : null,
            DeviceType = deviceType
        };

    private static string? Truncate(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null
        : value.Length <= max ? value
        : value[..max];
}