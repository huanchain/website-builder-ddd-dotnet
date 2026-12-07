using System.Text;
using System.Text.Json;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Infrastructure.Search;

public sealed class ElasticsearchOptions
{
    public const string SectionName = "Elasticsearch";

    public bool Enabled { get; set; } = true;
    public string Uri { get; set; } = "http://localhost:9200";
    public string IndexName { get; set; } = "siteforge-websites";
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public sealed class WebsiteSearchDocument
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<string> PageTitles { get; set; } = [];
    public string SearchableContent { get; set; } = string.Empty;
    public int PublishedVersion { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public static class WebsiteDocumentMapper
{
    public static WebsiteSearchDocument ToDocument(Website website)
    {
        var pageTitles = website.Pages.OrderBy(p => p.OrderIndex).Select(p => p.Title).ToList();
        var contentBuilder = new StringBuilder();

        foreach (var page in website.Pages)
        {
            contentBuilder.Append(page.Title).Append(' ');
            if (!string.IsNullOrWhiteSpace(page.Seo.MetaTitle))
            {
                contentBuilder.Append(page.Seo.MetaTitle).Append(' ');
            }
            if (!string.IsNullOrWhiteSpace(page.Seo.MetaDescription))
            {
                contentBuilder.Append(page.Seo.MetaDescription).Append(' ');
            }

            ExtractBlocksText(page.GetBlocks(), contentBuilder);
        }

        return new WebsiteSearchDocument
        {
            Id = website.Id,
            OwnerId = website.OwnerId,
            Name = website.Name,
            Subdomain = website.Subdomain.Value,
            Description = website.Description,
            Status = website.Status.ToString(),
            PageTitles = pageTitles,
            SearchableContent = contentBuilder.ToString().Trim(),
            PublishedVersion = website.PublishedVersion,
            UpdatedAtUtc = website.UpdatedAtUtc
        };
    }

    public static string ExtractSearchableText(IReadOnlyList<BlockNode> blocks)
    {
        var sb = new StringBuilder();
        ExtractBlocksText(blocks, sb);
        return sb.ToString().Trim();
    }

    private static void ExtractBlocksText(IReadOnlyList<BlockNode> blocks, StringBuilder sb)
    {
        foreach (var block in blocks)
        {
            foreach (var (key, val) in block.Props)
            {
                if (key.EndsWith("Url", StringComparison.OrdinalIgnoreCase) || key.Equals("src", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ExtractJsonElementText(val, sb);
            }

            if (block.Children.Count > 0)
            {
                ExtractBlocksText(block.Children, sb);
            }
        }
    }

    private static void ExtractJsonElementText(JsonElement element, StringBuilder sb)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                var str = element.GetString();
                if (!string.IsNullOrWhiteSpace(str))
                {
                    sb.Append(str).Append(' ');
                }
                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    ExtractJsonElementText(item, sb);
                }
                break;

            case JsonValueKind.Object:
                foreach (var prop in element.EnumerateObject())
                {
                    if (prop.Name.EndsWith("Url", StringComparison.OrdinalIgnoreCase)) continue;
                    ExtractJsonElementText(prop.Value, sb);
                }
                break;
        }
    }
}
