using Hop.Domain.Common;
using Hop.Domain.Links;
using Hop.Domain.Users;
using MediatR;

namespace Hop.Application.Features.Links.Commands.CreateLink;

public sealed record CreateLinkCommand(
    string LongUrl,
    string? CustomAlias = null,
    DateTimeOffset? ExpiresAt = null) :  IRequest<Result<CreateLinkResponse>>;