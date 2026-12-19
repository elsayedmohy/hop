using FluentValidation;
using Hop.Domain.Links;

namespace Hop.Application.Features.Links.Commands.CreateLink;

public sealed class CreateLinkCommandValidator : AbstractValidator<CreateLinkCommand>
{
    public static readonly IReadOnlySet<string> ReservedAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "api", "admin", "health", "alive", "login", "logout", "signup", "register",
        "account", "static", "assets", "openapi", "swagger", "favicon.ico", "robots.txt"
    };

    public CreateLinkCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.LongUrl)
            .NotEmpty().WithErrorCode("LongUrl.Required").WithMessage("A URL is required.")
            .MaximumLength(LongUrl.MaxLength).WithErrorCode("LongUrl.TooLong")
            .WithMessage($"The URL can be at most {LongUrl.MaxLength} characters.");

        RuleFor(x => x.CustomAlias!)
            .Length(ShortCode.MinLength, ShortCode.MaxLength).WithErrorCode("CustomAlias.Length")
            .WithMessage($"Alias must be {ShortCode.MinLength}–{ShortCode.MaxLength} characters.")
            .Matches("^[A-Za-z0-9_-]+$").WithErrorCode("CustomAlias.Characters")
            .WithMessage("Alias can only contain letters, digits, '-' and '_'.")
            .Must(alias => !ReservedAliases.Contains(alias)).WithErrorCode("CustomAlias.Reserved")
            .WithMessage("This alias is reserved.")
            .When(x => !string.IsNullOrEmpty(x.CustomAlias));

        RuleFor(x => x.ExpiresAt)
            .Must(expiresAt => expiresAt > timeProvider.GetUtcNow()).WithErrorCode("ExpiresAt.Past")
            .WithMessage("Expiry must be in the future.")
            .When(x => x.ExpiresAt.HasValue);
    }
}