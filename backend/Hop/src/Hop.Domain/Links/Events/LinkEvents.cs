using Hop.Domain.Common;

namespace Hop.Domain.Links.Events;

public sealed record LinkCreated(LinkId LinkId, ShortCode Code) : DomainEvent;

public sealed record LinkTargetChanged(LinkId LinkId, ShortCode Code) : DomainEvent;

public sealed record LinkExpiryChanged(LinkId LinkId, ShortCode Code, DateTimeOffset? ExpiresAt) : DomainEvent;

public sealed record LinkDisabled(LinkId LinkId, ShortCode Code) : DomainEvent;

public sealed record LinkEnabled(LinkId LinkId, ShortCode Code) : DomainEvent;

public sealed record LinkDeleted(LinkId LinkId, ShortCode Code) : DomainEvent;

