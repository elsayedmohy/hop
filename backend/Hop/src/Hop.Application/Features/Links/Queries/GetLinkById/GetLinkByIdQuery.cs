using Hop.Application.Common.Models;
using Hop.Application.Features.Links.Models;
using Hop.Domain.Common;
using Hop.Domain.Links;
using MediatR;

namespace Hop.Application.Features.Links.Queries.GetLinkById;

public sealed record GetLinkByIdQuery(long Id) : IRequest<Result<LinkDto>>;