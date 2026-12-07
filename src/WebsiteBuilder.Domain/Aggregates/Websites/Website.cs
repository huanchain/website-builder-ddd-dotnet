using System.Text.Json;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites;

public sealed class Website : AggregateRoot
{
    private readonly List<Page> _pages = [];

    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Subdomain Subdomain { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;
    public WebsiteStatus Status { get; private set; }
    public ThemeSettings Theme { get; private set; } = ThemeSettings.Default();
    public string? PublishedSnapshotJson { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public int PublishedVersion { get; private set; }

    public IReadOnlyCollection<Page> Pages => _pages.AsReadOnly();

    private Website() { }

    private Website(
        Guid ownerId,
        string name,
        Subdomain subdomain,
        string description,
        ThemeSettings theme)
    {
        OwnerId = ownerId;
        Name = name;
        Subdomain = subdomain;
        Description = description;
        Theme = theme;
        Status = WebsiteStatus.Draft;
        PublishedVersion = 0;
    }

    public static Website Create(
        Guid ownerId,
        string name,
        string subdomain,
        string? description = null,
        ThemeSettings? theme = null,
        IReadOnlyList<BlockNode>? starterHomeBlocks = null)
    {
        if (ownerId == Guid.Empty)
        {
            throw new DomainException("Website owner id is required.", "INVALID_OWNER");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length is < 2 or > 120)
        {
            throw new DomainException("Website name must be between 2 and 120 characters.", "INVALID_WEBSITE_NAME");
        }

        var validatedSubdomain = Subdomain.Create(subdomain);
        var cleanDesc = (description ?? string.Empty).Trim();
        if (cleanDesc.Length > 500)
        {
            throw new DomainException("Description cannot exceed 500 characters.", "INVALID_DESCRIPTION");
        }

        var website = new Website(
            ownerId,
            name.Trim(),
            validatedSubdomain,
            cleanDesc,
            theme ?? ThemeSettings.Default());

        var homePage = new Page(
            website.Id,
            "Home",
            PageSlug.Create("home"),
            isHomePage: true,
            orderIndex: 0,
            SeoMetadata.Create(name.Trim(), cleanDesc),
            starterHomeBlocks);

        website._pages.Add(homePage);
        website.RaiseDomainEvent(new WebsiteCreatedEvent(website.Id, website.OwnerId, website.Subdomain.Value));
        return website;
    }

    public void UpdateDetails(string name, string subdomain, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length is < 2 or > 120)
        {
            throw new DomainException("Website name must be between 2 and 120 characters.", "INVALID_WEBSITE_NAME");
        }

        var cleanDesc = (description ?? string.Empty).Trim();
        if (cleanDesc.Length > 500)
        {
            throw new DomainException("Description cannot exceed 500 characters.", "INVALID_DESCRIPTION");
        }

        Name = name.Trim();
        Subdomain = Subdomain.Create(subdomain);
        Description = cleanDesc;
        Touch();

        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
    }

    public void UpdateTheme(ThemeSettings theme)
    {
        Theme = theme ?? throw new DomainException("Theme settings are required.", "INVALID_THEME");
        Touch();
        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
    }

    public Page AddPage(
        string title,
        string slug,
        bool isHomePage = false,
        SeoMetadata? seo = null,
        IReadOnlyList<BlockNode>? blocks = null)
    {
        if (_pages.Count >= 50)
        {
            throw new DomainException("A website cannot have more than 50 pages.", "MAX_PAGES_EXCEEDED");
        }

        var pageSlug = PageSlug.Create(slug);
        if (_pages.Any(p => p.Slug == pageSlug))
        {
            throw new DomainException($"A page with slug '{pageSlug.Value}' already exists in this website.", "DUPLICATE_PAGE_SLUG");
        }

        if (isHomePage)
        {
            foreach (var existing in _pages)
            {
                existing.SetHomePage(false);
            }
        }

        var nextOrder = _pages.Count == 0 ? 0 : _pages.Max(p => p.OrderIndex) + 1;
        var page = new Page(
            Id,
            title,
            pageSlug,
            isHomePage || _pages.Count == 0,
            nextOrder,
            seo ?? SeoMetadata.Create(title, Description),
            blocks);

        _pages.Add(page);
        Touch();
        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
        return page;
    }

    public Page UpdatePageLayout(Guid pageId, IReadOnlyList<BlockNode> blocks)
    {
        var page = _pages.FirstOrDefault(p => p.Id == pageId)
            ?? throw new DomainException($"Page '{pageId}' was not found in website '{Id}'.", "PAGE_NOT_FOUND");

        var totalBlocks = page.UpdateLayout(blocks);
        Touch();
        RaiseDomainEvent(new PageLayoutUpdatedEvent(Id, pageId, Subdomain.Value, totalBlocks));
        return page;
    }

    public Page UpdatePageMetadata(Guid pageId, string title, string slug, bool isHomePage, SeoMetadata seo)
    {
        var page = _pages.FirstOrDefault(p => p.Id == pageId)
            ?? throw new DomainException($"Page '{pageId}' was not found in website '{Id}'.", "PAGE_NOT_FOUND");

        var pageSlug = PageSlug.Create(slug);
        if (_pages.Any(p => p.Id != pageId && p.Slug == pageSlug))
        {
            throw new DomainException($"A page with slug '{pageSlug.Value}' already exists.", "DUPLICATE_PAGE_SLUG");
        }

        page.UpdateMetadata(title, pageSlug, seo);

        if (isHomePage)
        {
            foreach (var existing in _pages)
            {
                existing.SetHomePage(existing.Id == pageId);
            }
        }

        Touch();
        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
        return page;
    }

    public void ReorderPages(IReadOnlyList<Guid> orderedPageIds)
    {
        if (orderedPageIds.Count != _pages.Count)
        {
            throw new DomainException("Reorder list must contain every page in the website.", "INVALID_PAGE_ORDER");
        }

        var map = _pages.ToDictionary(p => p.Id);
        for (var i = 0; i < orderedPageIds.Count; i++)
        {
            if (!map.TryGetValue(orderedPageIds[i], out var page))
            {
                throw new DomainException($"Page '{orderedPageIds[i]}' does not belong to this website.", "PAGE_NOT_FOUND");
            }

            page.SetOrder(i);
        }

        Touch();
        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
    }

    public void RemovePage(Guid pageId)
    {
        if (_pages.Count <= 1)
        {
            throw new DomainException("Cannot delete the last remaining page of a website.", "LAST_PAGE_REQUIRED");
        }

        var page = _pages.FirstOrDefault(p => p.Id == pageId)
            ?? throw new DomainException($"Page '{pageId}' was not found.", "PAGE_NOT_FOUND");

        var wasHome = page.IsHomePage;
        _pages.Remove(page);

        if (wasHome)
        {
            _pages.OrderBy(p => p.OrderIndex).First().SetHomePage(true);
        }

        Touch();
        RaiseDomainEvent(new WebsiteUpdatedEvent(Id, OwnerId, Subdomain.Value));
    }

    public void Publish()
    {
        if (_pages.Count == 0)
        {
            throw new DomainException("Cannot publish a website without at least one page.", "EMPTY_WEBSITE");
        }

        PublishedVersion++;
        PublishedAtUtc = DateTime.UtcNow;
        Status = WebsiteStatus.Published;

        var snapshot = new
        {
            WebsiteId = Id,
            Name,
            Subdomain = Subdomain.Value,
            Description,
            Version = PublishedVersion,
            PublishedAtUtc,
            Theme = new
            {
                Theme.PrimaryColor,
                Theme.SecondaryColor,
                Theme.BackgroundColor,
                Theme.SurfaceColor,
                Theme.TextColor,
                Theme.FontFamily,
                Theme.BorderRadiusPx
            },
            Pages = _pages
                .OrderBy(p => p.OrderIndex)
                .Select(p => new
                {
                    p.Id,
                    p.Title,
                    Slug = p.Slug.Value,
                    p.IsHomePage,
                    p.OrderIndex,
                    Seo = new { p.Seo.MetaTitle, p.Seo.MetaDescription, p.Seo.OgImageUrl },
                    Blocks = p.GetBlocks()
                })
                .ToList()
        };

        PublishedSnapshotJson = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Touch();
        RaiseDomainEvent(new WebsitePublishedEvent(Id, OwnerId, Subdomain.Value, PublishedVersion));
    }

    public void Unpublish()
    {
        if (Status != WebsiteStatus.Published)
        {
            return;
        }

        Status = WebsiteStatus.Draft;
        Touch();
        RaiseDomainEvent(new WebsiteUnpublishedEvent(Id, OwnerId, Subdomain.Value));
    }
}
