using System.Text.Json;
using System.Text.Json.Serialization;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

public sealed class BlockNode
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];

    [JsonPropertyName("type")]
    public string Type { get; set; } = BlockTypes.Text;

    [JsonPropertyName("props")]
    public Dictionary<string, JsonElement> Props { get; set; } = new();

    [JsonPropertyName("styles")]
    public Dictionary<string, string> Styles { get; set; } = new();

    [JsonPropertyName("children")]
    public List<BlockNode> Children { get; set; } = [];

    public void ValidateTree(int depth = 0, HashSet<string>? seenIds = null)
    {
        if (depth > 8)
        {
            throw new DomainException("Block nesting depth cannot exceed 8 levels.", "MAX_BLOCK_DEPTH");
        }

        if (string.IsNullOrWhiteSpace(Id))
        {
            throw new DomainException("Every block node must have a non-empty id.", "INVALID_BLOCK");
        }

        seenIds ??= new HashSet<string>(StringComparer.Ordinal);
        if (!seenIds.Add(Id))
        {
            throw new DomainException($"Duplicate block id '{Id}' detected in page layout.", "DUPLICATE_BLOCK_ID");
        }

        if (string.IsNullOrWhiteSpace(Type) || !BlockTypes.Supported.Contains(Type))
        {
            throw new DomainException($"Unsupported block type '{Type}'.", "UNSUPPORTED_BLOCK_TYPE");
        }

        if (Children is not null)
        {
            foreach (var child in Children)
            {
                child.ValidateTree(depth + 1, seenIds);
            }
        }
    }
}
