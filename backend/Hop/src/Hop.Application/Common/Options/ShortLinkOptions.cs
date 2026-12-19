namespace Hop.Application.Common.Options;

public sealed class ShortLinkOptions
{
    public const string SectionName = "Hop";

    public string ShortDomain { get; set; } = "https://localhost";

    public string BuildShortUrl(string code) => $"{ShortDomain.TrimEnd('/')}/{code}";
}
