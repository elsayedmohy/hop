using Hop.Domain.Common;
using Hop.Domain.Links.Events;
using Hop.Domain.Users;

namespace Hop.Domain.Links;

public sealed class Link : AggregateRoot<LinkId>
{
    public ShortCode Code { get; private set; } = null!;
    public LongUrl Target { get; private set; } = null!;
    public UserId? OwnerId { get; private set; }
    public bool IsCustomAlias { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Link() { } // EF Core

    private Link(LinkId id) : base(id) { }

    public static Result<Link> Create(
        LinkId id,
        ShortCode code,
        LongUrl target,
        UserId? owner,
        bool isCustomAlias,
        DateTimeOffset? expiresAt,
        DateTimeOffset now)
    {
        if (expiresAt is not null && expiresAt <= now)
            return LinkErrors.ExpiryInPast;

        if (isCustomAlias && owner is null)
            return LinkErrors.AliasRequiresOwner;

        var link = new Link(id)
        {
            Code = code,
            Target = target,
            OwnerId = owner,
            IsCustomAlias = isCustomAlias,
            ExpiresAt = expiresAt,
            IsActive = true,
            CreatedAt = now
        };

        link.Raise(new LinkCreated(id, code) { OccurredAt = now });
        return link;
    }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt is not null && ExpiresAt <= now;

    public bool CanRedirect(DateTimeOffset now) => IsActive && !IsExpired(now);

    public bool IsOwnedBy(UserId user) => OwnerId == user;

    public Result ChangeTarget(LongUrl target, DateTimeOffset now)
    {
        if (target == Target)
            return Result.Success();

        Target = target;
        Raise(new LinkTargetChanged(Id, Code) { OccurredAt = now });
        return Result.Success();
    }

    public Result SetExpiry(DateTimeOffset? expiresAt, DateTimeOffset now)
    {
        if (expiresAt is not null && expiresAt <= now)
            return LinkErrors.ExpiryInPast;

        if (ExpiresAt == expiresAt)
            return Result.Success();

        ExpiresAt = expiresAt;
        Raise(new LinkExpiryChanged(Id, Code, expiresAt) { OccurredAt = now });
        return Result.Success();
    }

    public void Disable(DateTimeOffset now)
    {
        if (!IsActive) return;
        IsActive = false;
        Raise(new LinkDisabled(Id, Code) { OccurredAt = now });
    }

    public void Enable(DateTimeOffset now)
    {
        if (IsActive) return;
        IsActive = true;
        Raise(new LinkEnabled(Id, Code) { OccurredAt = now });
    }
    
    public void Delete(DateTimeOffset now)
    {
        IsActive = false;
        Raise(new LinkDeleted(Id, Code) { OccurredAt = now });
    }
}
