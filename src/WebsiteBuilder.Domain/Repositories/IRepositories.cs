using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;

namespace WebsiteBuilder.Domain.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IWebsiteRepository
{
    Task<Website?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Website?> GetBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Website>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task<bool> SubdomainExistsAsync(string subdomain, Guid? excludeWebsiteId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Website website, CancellationToken cancellationToken = default);
    void Remove(Website website);
}

public interface ITemplateRepository
{
    Task<IReadOnlyList<WebsiteTemplate>> GetAllAsync(string? category = null, CancellationToken cancellationToken = default);
    Task<WebsiteTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<WebsiteTemplate> templates, CancellationToken cancellationToken = default);
}
