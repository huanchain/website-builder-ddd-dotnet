using System.Text.RegularExpressions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

public sealed partial class PageSlug : ValueObject
{
    public string Value { get; }

    private PageSlug(string value) => Value = value;

    public static PageSlug Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new DomainException("Page slug is required.", "INVALID_SLUG");
        }

        var normalized = input.Trim().Trim('/').ToLowerInvariant();
        if (normalized.Length == 0)
        {
            normalized = "home";
        }

        if (normalized.Length > 100 || !SlugRegex().IsMatch(normalized))
        {
            throw new DomainException(
                "Page slug may only contain lowercase letters, numbers, and hyphens.",
                "INVALID_SLUG");
        }

        return new PageSlug(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled)]
    private static partial Regex SlugRegex();
}
