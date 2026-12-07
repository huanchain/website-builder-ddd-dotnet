using System.Text.Json;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites;

public sealed class Page : Entity
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public Guid WebsiteId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public PageSlug Slug { get; private set; } = null!;
    public bool IsHomePage { get; private set; }
    public int OrderIndex { get; private set; }
    public SeoMetadata Seo { get; private set; } = null!;
    public string BlocksJson { get; private set; } = "[]";

    private Page() { }

    internal Page(
        Guid websiteId,
        string title,
        PageSlug slug,
        bool isHomePage,
        int orderIndex,
        SeoMetadata seo,
        IReadOnlyList<BlockNode>? initialBlocks = null)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 120)
        {
            throw new DomainException("Page title must be between 1 and 120 characters.", "INVALID_PAGE_TITLE");
        }

        WebsiteId = websiteId;
        Title = title.Trim();
        Slug = slug;
        IsHomePage = isHomePage;
        OrderIndex = orderIndex;
        Seo = seo;
        BlocksJson = SerializeBlocks(initialBlocks ?? []);
    }

    public IReadOnlyList<BlockNode> GetBlocks()
    {
        if (string.IsNullOrWhiteSpace(BlocksJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<BlockNode>>(BlocksJson, JsonOptions) ?? [];
    }

    internal int UpdateLayout(IReadOnlyList<BlockNode> blocks)
    {
        if (blocks.Count > 200)
        {
            throw new DomainException("A page cannot exceed 200 top-level blocks.", "TOO_MANY_BLOCKS");
        }

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var block in blocks)
        {
            block.ValidateTree(0, seenIds);
        }

        BlocksJson = SerializeBlocks(blocks);
        Touch();
        return seenIds.Count;
    }

    internal void UpdateMetadata(string title, PageSlug slug, SeoMetadata seo)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 120)
        {
            throw new DomainException("Page title must be between 1 and 120 characters.", "INVALID_PAGE_TITLE");
        }

        Title = title.Trim();
        Slug = slug;
        Seo = seo;
        Touch();
    }

    internal void SetHomePage(bool isHome)
    {
        IsHomePage = isHome;
        Touch();
    }

    internal void SetOrder(int orderIndex)
    {
        OrderIndex = orderIndex;
        Touch();
    }

    private static string SerializeBlocks(IReadOnlyList<BlockNode> blocks) =>
        JsonSerializer.Serialize(blocks, JsonOptions);
}
