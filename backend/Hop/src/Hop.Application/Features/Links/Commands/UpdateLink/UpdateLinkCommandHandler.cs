using Hop.Application.Abstractions;
using Hop.Application.Features.Links.Common;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;

namespace Hop.Application.Features.Links.Commands.UpdateLink;

public class UpdateLinkCommandHandler(
    ILinkRepository links,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider
) : IRequestHandler<UpdateLinkCommand, Result>
{
    public async Task<Result> Handle(UpdateLinkCommand command, CancellationToken cancellationToken)
    {
        var loaded = await OwnedLinkLoader.LoadAsync(links, currentUser, command.Id, cancellationToken);

        if (loaded.IsFailure)
            return loaded.Error;

        var link = loaded.Value;

        var now = timeProvider.GetUtcNow();

        if (command.LongUrl is not null)
        {
            var url = LongUrl.Create(command.LongUrl);
            if (url.IsFailure)
                return url.Error;

            var changed = link.ChangeTarget(url.Value, now);
            if (changed.IsFailure)
                return changed.Error;
        }

        if (command.ExpiresAt is not null || command.RemoveExpiry)
        {
            var expiry = link.SetExpiry(command.RemoveExpiry ? null : command.ExpiresAt, now);
            if (expiry.IsFailure)
                return expiry.Error;
        }

        if (command.IsActive is true)
            link.Enable(now);
        else if (command.IsActive is false)
            link.Disable(now);

        if (link.DomainEvents.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}