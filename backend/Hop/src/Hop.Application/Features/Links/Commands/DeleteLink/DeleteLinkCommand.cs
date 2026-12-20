using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Features.Links.Commands.DeleteLink;

public sealed record DeleteLinkCommand(long Id) : IRequest<Result>;