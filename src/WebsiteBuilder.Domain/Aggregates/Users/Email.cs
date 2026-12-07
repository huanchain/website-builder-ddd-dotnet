using System.Text.RegularExpressions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Users;

public sealed partial class Email : ValueObject
{
    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("Email address is required.", "INVALID_EMAIL");
        }

        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > 256 || !EmailRegex().IsMatch(normalized))
        {
            throw new DomainException($"'{email}' is not a valid email address.", "INVALID_EMAIL");
        }

        return new Email(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();
}
