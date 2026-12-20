using Hop.Application.Abstractions;
using Hop.Application.Features.Links.Common;
using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Features.Links.Commands.DeleteLink;

public class DeleteLinkCommandHandler(ILinkRepository links,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider
    ) : IRequestHandler<DeleteLinkCommand , Result>
{
    public async Task<Result> Handle(DeleteLinkCommand command, CancellationToken cancellationToken)
    {
        var loaded = await OwnedLinkLoader.LoadAsync(
            links,
            currentUser,
            command.Id,
            cancellationToken
            );

        if (loaded.IsFailure)
            return loaded.Error;
        
        var link = loaded.Value;

        link.Delete(timeProvider.GetLocalNow());
        links.Remove(link);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success();
    }
}