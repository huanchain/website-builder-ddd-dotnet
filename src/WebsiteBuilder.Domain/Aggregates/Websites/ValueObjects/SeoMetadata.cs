using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

public sealed class SeoMetadata : ValueObject
{
    public string MetaTitle { get; private set; } = string.Empty;
    public string MetaDescription { get; private set; } = string.Empty;
    public string? OgImageUrl { get; private set; }

    private SeoMetadata() { }

    private SeoMetadata(string metaTitle, string metaDescription, string? ogImageUrl)
    {
        MetaTitle = metaTitle;
        MetaDescription = metaDescription;
        OgImageUrl = ogImageUrl;
    }

    public static SeoMetadata Create(string? metaTitle, string? metaDescription, string? ogImageUrl = null)
    {
        var title = (metaTitle ?? string.Empty).Trim();
        var desc = (metaDescription ?? string.Empty).Trim();
        var og = string.IsNullOrWhiteSpace(ogImageUrl) ? null : ogImageUrl.Trim();

        if (title.Length > 160)
        {
            throw new DomainException("SEO meta title cannot exceed 160 characters.", "INVALID_SEO");
        }

        if (desc.Length > 320)
        {
            throw new DomainException("SEO meta description cannot exceed 320 characters.", "INVALID_SEO");
        }

        if (og is not null && og.Length > 500)
        {
            throw new DomainException("OG image URL cannot exceed 500 characters.", "INVALID_SEO");
        }

        return new SeoMetadata(title, desc, og);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MetaTitle;
        yield return MetaDescription;
        yield return OgImageUrl;
    }
}
