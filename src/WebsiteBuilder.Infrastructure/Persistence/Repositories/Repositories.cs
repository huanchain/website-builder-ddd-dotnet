using Microsoft.EntityFrameworkCore;
using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(ApplicationDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailVo = Email.Create(email);
        return dbContext.Users.FirstOrDefaultAsync(u => u.Email == emailVo, cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailVo = Email.Create(email);
        return dbContext.Users.AnyAsync(u => u.Email == emailVo, cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        dbContext.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class WebsiteRepository(ApplicationDbContext dbContext) : IWebsiteRepository
{
    public Task<Website?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Websites
            .Include(w => w.Pages)
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<Website?> GetBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default)
    {
        var subVo = Subdomain.Create(subdomain);
        return dbContext.Websites
            .Include(w => w.Pages)
            .FirstOrDefaultAsync(w => w.Subdomain == subVo, cancellationToken);
    }

    public async Task<IReadOnlyList<Website>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        await dbContext.Websites
            .Include(w => w.Pages)
            .Where(w => w.OwnerId == ownerId)
            .OrderByDescending(w => w.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<bool> SubdomainExistsAsync(
        string subdomain,
        Guid? excludeWebsiteId = null,
        CancellationToken cancellationToken = default)
    {
        var subVo = Subdomain.Create(subdomain);
        var query = dbContext.Websites.Where(w => w.Subdomain == subVo);
        if (excludeWebsiteId.HasValue)
        {
            query = query.Where(w => w.Id != excludeWebsiteId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task AddAsync(Website website, CancellationToken cancellationToken = default) =>
        dbContext.Websites.AddAsync(website, cancellationToken).AsTask();

    public void Remove(Website website) => dbContext.Websites.Remove(website);
}

public sealed class TemplateRepository(ApplicationDbContext dbContext) : ITemplateRepository
{
    public async Task<IReadOnlyList<WebsiteTemplate>> GetAllAsync(
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.WebsiteTemplates.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalized = category.Trim();
            query = query.Where(t => t.Category == normalized);
        }

        return await query
            .OrderByDescending(t => t.IsFeatured)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<WebsiteTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.WebsiteTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task AddRangeAsync(IEnumerable<WebsiteTemplate> templates, CancellationToken cancellationToken = default) =>
        dbContext.WebsiteTemplates.AddRangeAsync(templates, cancellationToken);
}
