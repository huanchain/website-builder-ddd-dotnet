using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Application.DTOs;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    DateTime CreatedAtUtc);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserDto User);

public sealed record ThemeSettingsDto(
    string PrimaryColor,
    string SecondaryColor,
    string BackgroundColor,
    string SurfaceColor,
    string TextColor,
    string FontFamily,
    int BorderRadiusPx);

public sealed record SeoMetadataDto(
    string MetaTitle,
    string MetaDescription,
    string? OgImageUrl);

public sealed record PageDto(
    Guid Id,
    Guid WebsiteId,
    string Title,
    string Slug,
    bool IsHomePage,
    int OrderIndex,
    SeoMetadataDto Seo,
    IReadOnlyList<BlockNode> Blocks,
    DateTime UpdatedAtUtc);

public sealed record WebsiteSummaryDto(
    Guid Id,
    string Name,
    string Subdomain,
    string Description,
    string Status,
    int PageCount,
    int PublishedVersion,
    DateTime? PublishedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record WebsiteDetailDto(
    Guid Id,
    Guid OwnerId,
    string Name,
    string Subdomain,
    string Description,
    string Status,
    int PublishedVersion,
    DateTime? PublishedAtUtc,
    ThemeSettingsDto Theme,
    IReadOnlyList<PageDto> Pages,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PublishedPageDto(
    Guid Id,
    string Title,
    string Slug,
    bool IsHomePage,
    int OrderIndex,
    SeoMetadataDto Seo,
    IReadOnlyList<BlockNode> Blocks);

public sealed record PublishedWebsiteDto(
    Guid WebsiteId,
    string Name,
    string Subdomain,
    string Description,
    int Version,
    DateTime PublishedAtUtc,
    ThemeSettingsDto Theme,
    IReadOnlyList<PublishedPageDto> Pages,
    bool ServedFromCache = false);

public sealed record WebsiteTemplateDto(
    Guid Id,
    string Name,
    string Category,
    string Description,
    string ThumbnailUrl,
    ThemeSettingsDto Theme,
    IReadOnlyList<BlockNode> DefaultBlocks,
    bool IsFeatured);

public sealed record ExportHtmlResultDto(
    string FileName,
    string PageSlug,
    string Html);

public sealed record WebsiteSearchHitDto(
    Guid Id,
    string Name,
    string Subdomain,
    string Description,
    string Status,
    IReadOnlyList<string> PageTitles,
    int PublishedVersion,
    double Score,
    DateTime UpdatedAtUtc);

public sealed record WebsiteSearchResponseDto(
    string Query,
    long TotalHits,
    int Page,
    int PageSize,
    string Engine,
    IReadOnlyList<WebsiteSearchHitDto> Hits);

public static class DtoMapper
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.Email.Value,
        user.FullName,
        user.Role.ToString(),
        user.CreatedAtUtc);

    public static ThemeSettingsDto ToDto(this ThemeSettings theme) => new(
        theme.PrimaryColor,
        theme.SecondaryColor,
        theme.BackgroundColor,
        theme.SurfaceColor,
        theme.TextColor,
        theme.FontFamily,
        theme.BorderRadiusPx);

    public static SeoMetadataDto ToDto(this SeoMetadata seo) => new(
        seo.MetaTitle,
        seo.MetaDescription,
        seo.OgImageUrl);

    public static PageDto ToDto(this Page page) => new(
        page.Id,
        page.WebsiteId,
        page.Title,
        page.Slug.Value,
        page.IsHomePage,
        page.OrderIndex,
        page.Seo.ToDto(),
        page.GetBlocks(),
        page.UpdatedAtUtc);

    public static WebsiteSummaryDto ToSummaryDto(this Website site) => new(
        site.Id,
        site.Name,
        site.Subdomain.Value,
        site.Description,
        site.Status.ToString(),
        site.Pages.Count,
        site.PublishedVersion,
        site.PublishedAtUtc,
        site.UpdatedAtUtc);

    public static WebsiteDetailDto ToDetailDto(this Website site) => new(
        site.Id,
        site.OwnerId,
        site.Name,
        site.Subdomain.Value,
        site.Description,
        site.Status.ToString(),
        site.PublishedVersion,
        site.PublishedAtUtc,
        site.Theme.ToDto(),
        site.Pages.OrderBy(p => p.OrderIndex).Select(p => p.ToDto()).ToList(),
        site.CreatedAtUtc,
        site.UpdatedAtUtc);

    public static WebsiteTemplateDto ToDto(this WebsiteTemplate template) => new(
        template.Id,
        template.Name,
        template.Category,
        template.Description,
        template.ThumbnailUrl,
        template.Theme.ToDto(),
        template.GetDefaultBlocks(),
        template.IsFeatured);
}
