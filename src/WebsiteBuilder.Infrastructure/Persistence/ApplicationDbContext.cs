using MediatR;
using Microsoft.EntityFrameworkCore;
using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Common;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IPublisher publisher)
    : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Website> Websites => Set<Website>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<WebsiteTemplate> WebsiteTemplates => Set<WebsiteTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var domainEvents = ChangeTracker
            .Entries<AggregateRoot>()
            .Select(e => e.Entity)
            .SelectMany(entity =>
            {
                var events = entity.DomainEvents.ToList();
                entity.ClearDomainEvents();
                return events;
            })
            .ToList();

        var result = await base.SaveChangesAsync(cancellationToken);

        foreach (var domainEvent in domainEvents)
        {
            await publisher.Publish(domainEvent, cancellationToken);
        }

        return result;
    }
}
