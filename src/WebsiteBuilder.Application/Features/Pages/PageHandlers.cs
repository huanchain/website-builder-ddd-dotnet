using FluentValidation;
using MediatR;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.Pages;

public sealed record AddPageCommand(
    Guid WebsiteId,
    string Title,
    string Slug,
    bool IsHomePage = false,
    SeoMetadataDto? Seo = null,
    IReadOnlyList<BlockNode>? Blocks = null) : IRequest<PageDto>;

public sealed class AddPageCommandValidator : AbstractValidator<AddPageCommand>
{
    public AddPageCommandValidator()
    {
        RuleFor(x => x.WebsiteId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(100);
    }
}

public sealed class AddPageCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<AddPageCommand, PageDto>
{
    public async Task<PageDto> Handle(AddPageCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var seo = request.Seo is null
            ? SeoMetadata.Create(request.Title, website.Description)
            : SeoMetadata.Create(request.Seo.MetaTitle, request.Seo.MetaDescription, request.Seo.OgImageUrl);

        var page = website.AddPage(request.Title, request.Slug, request.IsHomePage, seo, request.Blocks);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return page.ToDto();
    }
}

public sealed record UpdatePageLayoutCommand(
    Guid WebsiteId,
    Guid PageId,
    IReadOnlyList<BlockNode> Blocks) : IRequest<PageDto>;

public sealed class UpdatePageLayoutCommandValidator : AbstractValidator<UpdatePageLayoutCommand>
{
    public UpdatePageLayoutCommandValidator()
    {
        RuleFor(x => x.WebsiteId).NotEmpty();
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.Blocks).NotNull();
    }
}

public sealed class UpdatePageLayoutCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdatePageLayoutCommand, PageDto>
{
    public async Task<PageDto> Handle(UpdatePageLayoutCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var page = website.UpdatePageLayout(request.PageId, request.Blocks);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return page.ToDto();
    }
}

public sealed record UpdatePageMetadataCommand(
    Guid WebsiteId,
    Guid PageId,
    string Title,
    string Slug,
    bool IsHomePage,
    SeoMetadataDto Seo) : IRequest<PageDto>;

public sealed class UpdatePageMetadataCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdatePageMetadataCommand, PageDto>
{
    public async Task<PageDto> Handle(UpdatePageMetadataCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var seo = SeoMetadata.Create(request.Seo.MetaTitle, request.Seo.MetaDescription, request.Seo.OgImageUrl);
        var page = website.UpdatePageMetadata(request.PageId, request.Title, request.Slug, request.IsHomePage, seo);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return page.ToDto();
    }
}

public sealed record ReorderPagesCommand(Guid WebsiteId, IReadOnlyList<Guid> OrderedPageIds) : IRequest<WebsiteDetailDto>;

public sealed class ReorderPagesCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<ReorderPagesCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(ReorderPagesCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        website.ReorderPages(request.OrderedPageIds);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return website.ToDetailDto();
    }
}

public sealed record DeletePageCommand(Guid WebsiteId, Guid PageId) : IRequest;

public sealed class DeletePageCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeletePageCommand>
{
    public async Task Handle(DeletePageCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        website.RemovePage(request.PageId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
