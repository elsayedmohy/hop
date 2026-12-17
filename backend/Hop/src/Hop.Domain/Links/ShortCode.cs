using Hop.Domain.Common;

namespace Hop.Domain.Links;

public sealed record ShortCode
{
    public const int MinLength = 4;
    public const int MaxLength = 16;
    public string Value { get; }
    private ShortCode(string value) => Value = value;

    public static Result<ShortCode> Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
        || value.Length is < MinLength or > MaxLength
        || !value.All(IsAllowed)
            ? LinkErrors.InvalidCode
            : new ShortCode(value);

    public static ShortCode FromTrusted(string value) => new(value);

    private static bool IsAllowed(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_';

    public override string ToString() => Value;
}