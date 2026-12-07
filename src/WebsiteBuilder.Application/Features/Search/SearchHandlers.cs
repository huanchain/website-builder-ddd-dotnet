using MediatR;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.Search;

public sealed record SearchMyWebsitesQuery(string Query, int Page = 1, int PageSize = 20)
    : IRequest<WebsiteSearchResponseDto>;

public sealed class SearchMyWebsitesQueryHandler(
    IWebsiteSearchService searchService,
    ICurrentUserService currentUserService)
    : IRequestHandler<SearchMyWebsitesQuery, WebsiteSearchResponseDto>
{
    public Task<WebsiteSearchResponseDto> Handle(SearchMyWebsitesQuery request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);
        return searchService.SearchWebsitesAsync(request.Query ?? string.Empty, ownerId, false, page, pageSize, cancellationToken);
    }
}

public sealed record SearchPublicWebsitesQuery(string Query, int Page = 1, int PageSize = 20)
    : IRequest<WebsiteSearchResponseDto>;

public sealed class SearchPublicWebsitesQueryHandler(IWebsiteSearchService searchService)
    : IRequestHandler<SearchPublicWebsitesQuery, WebsiteSearchResponseDto>
{
    public Task<WebsiteSearchResponseDto> Handle(SearchPublicWebsitesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);
        return searchService.SearchWebsitesAsync(request.Query ?? string.Empty, null, true, page, pageSize, cancellationToken);
    }
}

public sealed record ReindexMyWebsitesCommand : IRequest<int>;

public sealed class ReindexMyWebsitesCommandHandler(
    IWebsiteRepository websiteRepository,
    IWebsiteSearchService searchService,
    ICurrentUserService currentUserService)
    : IRequestHandler<ReindexMyWebsitesCommand, int>
{
    public async Task<int> Handle(ReindexMyWebsitesCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var websites = await websiteRepository.GetByOwnerIdAsync(ownerId, cancellationToken);
        return await searchService.ReindexAllAsync(websites, cancellationToken);
    }
}
