namespace WebsiteBuilder.Application.Common;

public static class CacheKeys
{
    public static string UserWebsites(Guid ownerId) => $"wb:user:{ownerId:N}:websites";
    public static string WebsiteDetail(Guid websiteId) => $"wb:website:{websiteId:N}";
    public static string PublishedSite(string subdomain) => $"wb:published:{subdomain.Trim().ToLowerInvariant()}";
    public static string Templates(string? category) =>
        string.IsNullOrWhiteSpace(category) ? "wb:templates:all" : $"wb:templates:{category.Trim().ToLowerInvariant()}";
}
