using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.Events;

public sealed record WebsiteCreatedEvent(Guid WebsiteId, Guid OwnerId, string Subdomain) : DomainEvent;

public sealed record WebsiteUpdatedEvent(Guid WebsiteId, Guid OwnerId, string Subdomain) : DomainEvent;

public sealed record WebsitePublishedEvent(Guid WebsiteId, Guid OwnerId, string Subdomain, int Version) : DomainEvent;

public sealed record WebsiteUnpublishedEvent(Guid WebsiteId, Guid OwnerId, string Subdomain) : DomainEvent;

public sealed record PageLayoutUpdatedEvent(Guid WebsiteId, Guid PageId, string Subdomain, int BlockCount) : DomainEvent;
