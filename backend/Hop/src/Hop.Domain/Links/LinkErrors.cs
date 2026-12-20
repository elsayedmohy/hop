using Hop.Domain.Common;

namespace Hop.Domain.Links;

public static class LinkErrors
{
    public static readonly Error UrlEmpty =
        Error.Validation("Link.UrlEmpty", "A URL is required.");

    public static readonly Error UrlTooLong =
        Error.Validation("Link.UrlTooLong", $"The URL can be at most {LongUrl.MaxLength} characters.");

    public static readonly Error UrlInvalid =
        Error.Validation("Link.UrlInvalid", "The URL is not a valid absolute address.");

    public static readonly Error UrlSchemeNotAllowed =
        Error.Validation("Link.UrlSchemeNotAllowed", "Only http and https URLs can be shortened.");

    public static readonly Error InvalidCode =
        Error.Validation("Link.InvalidCode", "Code must be 4–16 letters, digits, '-' or '_'.");

    public static readonly Error ExpiryInPast =
        Error.Validation("Link.ExpiryInPast", "Expiry must be in the future.");

    public static readonly Error AliasRequiresOwner =
        Error.Validation("Link.AliasRequiresOwner", "Only signed-in users can choose a custom alias.");

    public static readonly Error AliasTaken =
        Error.Conflict("Link.AliasTaken", "This alias is already in use.");

    public static readonly Error NotFound =
        Error.NotFound("Link.NotFound", "Link not found.");

    public static readonly Error SignInRequired =
        Error.Unauthorized("Link.SignInRequired", "Sign in to manage your links.");

    public static readonly Error Expired =
        Error.Gone("Link.Expired", "This link has expired.");
}