using System.Text.RegularExpressions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

public sealed partial class Subdomain : ValueObject
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "www", "api", "admin", "swagger", "app", "auth", "cdn", "mail", "static", "status", "docs"
    };

    public string Value { get; }

    private Subdomain(string value) => Value = value;

    public static Subdomain Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new DomainException("Subdomain is required.", "INVALID_SUBDOMAIN");
        }

        var normalized = input.Trim().ToLowerInvariant();
        if (normalized.Length is < 3 or > 63)
        {
            throw new DomainException("Subdomain must be between 3 and 63 characters.", "INVALID_SUBDOMAIN");
        }

        if (!SubdomainRegex().IsMatch(normalized))
        {
            throw new DomainException(
                "Subdomain may only contain lowercase letters, numbers, and hyphens, and cannot start or end with a hyphen.",
                "INVALID_SUBDOMAIN");
        }

        if (Reserved.Contains(normalized))
        {
            throw new DomainException($"Subdomain '{normalized}' is reserved.", "RESERVED_SUBDOMAIN");
        }

        return new Subdomain(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[a-z0-9]([a-z0-9-]{1,61}[a-z0-9])?$", RegexOptions.Compiled)]
    private static partial Regex SubdomainRegex();
}
