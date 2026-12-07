using System.Text.Json;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Templates;

public sealed class WebsiteTemplate : AggregateRoot
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string ThumbnailUrl { get; private set; } = string.Empty;
    public ThemeSettings Theme { get; private set; } = ThemeSettings.Default();
    public string DefaultBlocksJson { get; private set; } = "[]";
    public bool IsFeatured { get; private set; }

    private WebsiteTemplate() { }

    private WebsiteTemplate(
        Guid id,
        string name,
        string category,
        string description,
        string thumbnailUrl,
        ThemeSettings theme,
        string defaultBlocksJson,
        bool isFeatured)
        : base(id)
    {
        Name = name;
        Category = category;
        Description = description;
        ThumbnailUrl = thumbnailUrl;
        Theme = theme;
        DefaultBlocksJson = defaultBlocksJson;
        IsFeatured = isFeatured;
    }

    public static WebsiteTemplate Create(
        Guid id,
        string name,
        string category,
        string description,
        string thumbnailUrl,
        ThemeSettings theme,
        IReadOnlyList<BlockNode> defaultBlocks,
        bool isFeatured = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Template name is required.", "INVALID_TEMPLATE");
        }

        var blocksJson = JsonSerializer.Serialize(defaultBlocks, JsonOptions);
        return new WebsiteTemplate(
            id,
            name.Trim(),
            category.Trim(),
            description.Trim(),
            thumbnailUrl.Trim(),
            theme,
            blocksJson,
            isFeatured);
    }

    public IReadOnlyList<BlockNode> GetDefaultBlocks() =>
        JsonSerializer.Deserialize<List<BlockNode>>(DefaultBlocksJson, JsonOptions) ?? [];
}
