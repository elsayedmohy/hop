using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Features.Links.Commands.UpdateLink;

public sealed record UpdateLinkCommand(
    long Id,
    string? LongUrl = null,
    DateTimeOffset? ExpiresAt = null,
    bool RemoveExpiry = false,
    bool? IsActive = null) : IRequest<Result>
{
    public bool HasChanges => LongUrl is not null || ExpiresAt is not null || RemoveExpiry || IsActive is not null;
}