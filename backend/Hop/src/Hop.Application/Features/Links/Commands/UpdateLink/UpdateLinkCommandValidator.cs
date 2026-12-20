using FluentValidation;
using Hop.Domain.Links;

namespace Hop.Application.Features.Links.Commands.UpdateLink;

public sealed class UpdateLinkCommandValidator : AbstractValidator<UpdateLinkCommand>
{
    public UpdateLinkCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x)
            .Must(x => x.HasChanges).WithErrorCode("Update.Empty")
            .WithMessage("Send at least one field to change.");

        RuleFor(x => x.LongUrl!)
            .NotEmpty().WithErrorCode("LongUrl.Required").WithMessage("The URL cannot be empty.")
            .MaximumLength(LongUrl.MaxLength).WithErrorCode("LongUrl.TooLong")
            .WithMessage($"The URL can be at most {LongUrl.MaxLength} characters.")
            .When(x => x.LongUrl is not null);

        RuleFor(x => x.ExpiresAt)
            .Must(expiresAt => expiresAt > timeProvider.GetUtcNow()).WithErrorCode("ExpiresAt.Past")
            .WithMessage("Expiry must be in the future.")
            .When(x => x.ExpiresAt.HasValue);

        RuleFor(x => x.RemoveExpiry)
            .Must(remove => !remove).WithErrorCode("Expiry.Conflict")
            .WithMessage("Set an expiry or remove it, not both.")
            .When(x => x.ExpiresAt.HasValue);
    }
}
