using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using MediatR;

namespace Hop.Application.Features.Links.Queries.ResolveLink;

public sealed record ResolveLinkQuery(string Code) : IRequest<Result<RedirectTarget>>;

