using System.Text.Json;
using MediatR;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.Websites;

public sealed record GetUserWebsitesQuery : IRequest<IReadOnlyList<WebsiteSummaryDto>>;

public sealed class GetUserWebsitesQueryHandler(
    IWebsiteRepository websiteRepository,
    ICurrentUserService currentUserService,
    ICacheService cacheService)
    : IRequestHandler<GetUserWebsitesQuery, IReadOnlyList<WebsiteSummaryDto>>
{
    public async Task<IReadOnlyList<WebsiteSummaryDto>> Handle(GetUserWebsitesQuery request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var cacheKey = CacheKeys.UserWebsites(ownerId);

        var cached = await cacheService.GetAsync<List<WebsiteSummaryDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var websites = await websiteRepository.GetByOwnerIdAsync(ownerId, cancellationToken);
        var dtos = websites.Select(w => w.ToSummaryDto()).ToList();

        await cacheService.SetAsync(cacheKey, dtos, TimeSpan.FromMinutes(5), cancellationToken);
        return dtos;
    }
}

public sealed record GetWebsiteByIdQuery(Guid WebsiteId) : IRequest<WebsiteDetailDto>;

public sealed class GetWebsiteByIdQueryHandler(
    IWebsiteRepository websiteRepository,
    ICurrentUserService currentUserService,
    ICacheService cacheService)
    : IRequestHandler<GetWebsiteByIdQuery, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(GetWebsiteByIdQuery request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var cacheKey = CacheKeys.WebsiteDetail(request.WebsiteId);

        var cached = await cacheService.GetAsync<WebsiteDetailDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            if (cached.OwnerId != ownerId)
            {
                throw new ForbiddenException();
            }

            return cached;
        }

        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var dto = website.ToDetailDto();
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(10), cancellationToken);
        return dto;
    }
}

public sealed record GetPublishedWebsiteQuery(string Subdomain) : IRequest<PublishedWebsiteDto>;

public sealed class GetPublishedWebsiteQueryHandler(
    IWebsiteRepository websiteRepository,
    ICacheService cacheService)
    : IRequestHandler<GetPublishedWebsiteQuery, PublishedWebsiteDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<PublishedWebsiteDto> Handle(GetPublishedWebsiteQuery request, CancellationToken cancellationToken)
    {
        var normalized = request.Subdomain.Trim().ToLowerInvariant();
        var cacheKey = CacheKeys.PublishedSite(normalized);

        var cached = await cacheService.GetAsync<PublishedWebsiteDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached with { ServedFromCache = true };
        }

        var website = await websiteRepository.GetBySubdomainAsync(normalized, cancellationToken);
        if (website is null || website.Status != WebsiteStatus.Published || string.IsNullOrWhiteSpace(website.PublishedSnapshotJson))
        {
            throw new NotFoundException("PublishedWebsite", normalized);
        }

        var snapshot = JsonSerializer.Deserialize<PublishedWebsiteDto>(website.PublishedSnapshotJson, JsonOptions)
            ?? throw new NotFoundException("PublishedWebsite", normalized);

        await cacheService.SetAsync(cacheKey, snapshot with { ServedFromCache = false }, TimeSpan.FromMinutes(30), cancellationToken);
        return snapshot with { ServedFromCache = false };
    }
}

public sealed record ExportWebsiteHtmlQuery(Guid WebsiteId, string? PageSlug = null) : IRequest<ExportHtmlResultDto>;

public sealed class ExportWebsiteHtmlQueryHandler(
    IWebsiteRepository websiteRepository,
    ICurrentUserService currentUserService,
    IHtmlRendererService htmlRendererService)
    : IRequestHandler<ExportWebsiteHtmlQuery, ExportHtmlResultDto>
{
    public async Task<ExportHtmlResultDto> Handle(ExportWebsiteHtmlQuery request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var page = string.IsNullOrWhiteSpace(request.PageSlug)
            ? website.Pages.FirstOrDefault(p => p.IsHomePage) ?? website.Pages.First()
            : website.Pages.FirstOrDefault(p => p.Slug.Value.Equals(request.PageSlug.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw new NotFoundException(nameof(Page), request.PageSlug);

        var html = htmlRendererService.RenderPageHtml(website, page);
        var fileName = $"{website.Subdomain.Value}-{page.Slug.Value}.html";
        return new ExportHtmlResultDto(fileName, page.Slug.Value, html);
    }
}
