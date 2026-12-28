using Hop.Application.Abstractions;
using Hop.Domain.Users;


using System.Security.Claims;

namespace Hop.Api.Auth;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public UserId? UserId
    {
        get
        {
            var user = accessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return null;

            var value = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
            return Domain.Users.UserId.TryParse(value, out var id) ? id : null;
        }
    }
}

internal sealed class DevCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public UserId? UserId =>
        Domain.Users.UserId.TryParse(accessor.HttpContext?.Request.Headers["X-Dev-User"], out var id) ? id : null;
}