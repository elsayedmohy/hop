using Hop.Application.Abstractions;
using Hop.Application.Common.Options;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;
using Microsoft.Extensions.Options;

namespace Hop.Application.Features.Links.Commands.CreateLink;

public class CreateLinkCommandHandler(
    ILinkRepository links,
    ILinkIdGenerator idGenerator,
    IShortCodeGenerator codeGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IOptions<ShortLinkOptions> options) : IRequestHandler<CreateLinkCommand, Result<CreateLinkResponse>>
{
    public async Task<Result<CreateLinkResponse>> Handle(CreateLinkCommand command, CancellationToken cancellationToken)
    {
        var url = LongUrl.Create(command.LongUrl);
        if (url.IsFailure)
            return url.Error;

        var now = timeProvider.GetUtcNow();
        var owner = currentUser.UserId;
        var isCustomAlias = !string.IsNullOrWhiteSpace(command.CustomAlias);


        ShortCode code;
        LinkId id;


        if (isCustomAlias)
        {
            if (owner is null)
                return LinkErrors.AliasRequiresOwner;

            var alias = ShortCode.Create(command.CustomAlias);
            if (alias.IsFailure)
                return alias.Error;

            if (await links.CodeExistsAsync(alias.Value, cancellationToken))
                return LinkErrors.AliasTaken;

            code = alias.Value;
            id = await idGenerator.NextAsync(cancellationToken);
        }

        else
        {
            id = await idGenerator.NextAsync(cancellationToken);
            code = codeGenerator.Generate(id);
        }

        var created = Link.Create(id, code, url.Value, owner, isCustomAlias, command.ExpiresAt, now);
        if (created.IsFailure)
            return created.Error;

        var link = created.Value;
        await links.AddAsync(link, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateShortCodeException) when (isCustomAlias)
        {
            return LinkErrors.AliasTaken;
        }

        return new CreateLinkResponse(
            link.Id.Value,
            link.Code.Value,
            options.Value.BuildShortUrl(link.Code.Value),
            link.Target.Value,
            link.ExpiresAt,
            link.CreatedAt);
    }
}