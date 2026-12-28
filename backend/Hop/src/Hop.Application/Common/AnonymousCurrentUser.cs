using Hop.Application.Abstractions;
using Hop.Domain.Users;

namespace Hop.Application.Common;

internal sealed class AnonymousCurrentUser : ICurrentUser
{
    public UserId? UserId => null;
}