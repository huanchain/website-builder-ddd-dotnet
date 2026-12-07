using FluentValidation;
using MediatR;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.Websites;

public sealed record CreateWebsiteCommand(
    string Name,
    string Subdomain,
    string? Description,
    ThemeSettingsDto? Theme = null,
    IReadOnlyList<BlockNode>? StarterBlocks = null) : IRequest<WebsiteDetailDto>;

public sealed class CreateWebsiteCommandValidator : AbstractValidator<CreateWebsiteCommand>
{
    public CreateWebsiteCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Subdomain).NotEmpty().MinimumLength(3).MaximumLength(63);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class CreateWebsiteCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreateWebsiteCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(CreateWebsiteCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var normalizedSubdomain = request.Subdomain.Trim().ToLowerInvariant();

        if (await websiteRepository.SubdomainExistsAsync(normalizedSubdomain, null, cancellationToken))
        {
            throw new ConflictException($"Subdomain '{normalizedSubdomain}' is already taken.");
        }

        var theme = request.Theme is null
            ? ThemeSettings.Default()
            : ThemeSettings.Create(
                request.Theme.PrimaryColor,
                request.Theme.SecondaryColor,
                request.Theme.BackgroundColor,
                request.Theme.SurfaceColor,
                request.Theme.TextColor,
                request.Theme.FontFamily,
                request.Theme.BorderRadiusPx);

        var website = Website.Create(
            ownerId,
            request.Name,
            normalizedSubdomain,
            request.Description,
            theme,
            request.StarterBlocks);

        await websiteRepository.AddAsync(website, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return website.ToDetailDto();
    }
}

public sealed record UpdateWebsiteCommand(
    Guid WebsiteId,
    string Name,
    string Subdomain,
    string? Description) : IRequest<WebsiteDetailDto>;

public sealed class UpdateWebsiteCommandValidator : AbstractValidator<UpdateWebsiteCommand>
{
    public UpdateWebsiteCommandValidator()
    {
        RuleFor(x => x.WebsiteId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Subdomain).NotEmpty().MinimumLength(3).MaximumLength(63);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateWebsiteCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService,
    ICacheService cacheService)
    : IRequestHandler<UpdateWebsiteCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(UpdateWebsiteCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var previousSubdomain = website.Subdomain.Value;
        var nextSubdomain = request.Subdomain.Trim().ToLowerInvariant();

        if (await websiteRepository.SubdomainExistsAsync(nextSubdomain, website.Id, cancellationToken))
        {
            throw new ConflictException($"Subdomain '{nextSubdomain}' is already taken.");
        }

        website.UpdateDetails(request.Name, nextSubdomain, request.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!string.Equals(previousSubdomain, nextSubdomain, StringComparison.OrdinalIgnoreCase))
        {
            await cacheService.RemoveAsync(CacheKeys.PublishedSite(previousSubdomain), cancellationToken);
        }

        return website.ToDetailDto();
    }
}

public sealed record UpdateWebsiteThemeCommand(Guid WebsiteId, ThemeSettingsDto Theme) : IRequest<WebsiteDetailDto>;

public sealed class UpdateWebsiteThemeCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateWebsiteThemeCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(UpdateWebsiteThemeCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var theme = ThemeSettings.Create(
            request.Theme.PrimaryColor,
            request.Theme.SecondaryColor,
            request.Theme.BackgroundColor,
            request.Theme.SurfaceColor,
            request.Theme.TextColor,
            request.Theme.FontFamily,
            request.Theme.BorderRadiusPx);

        website.UpdateTheme(theme);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return website.ToDetailDto();
    }
}

public sealed record PublishWebsiteCommand(Guid WebsiteId) : IRequest<WebsiteDetailDto>;

public sealed class PublishWebsiteCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<PublishWebsiteCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(PublishWebsiteCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        website.Publish();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return website.ToDetailDto();
    }
}

public sealed record UnpublishWebsiteCommand(Guid WebsiteId) : IRequest<WebsiteDetailDto>;

public sealed class UnpublishWebsiteCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<UnpublishWebsiteCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(UnpublishWebsiteCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        website.Unpublish();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return website.ToDetailDto();
    }
}

public sealed record DeleteWebsiteCommand(Guid WebsiteId) : IRequest;

public sealed class DeleteWebsiteCommandHandler(
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService,
    ICacheService cacheService,
    IWebsiteSearchService searchService)
    : IRequestHandler<DeleteWebsiteCommand>
{
    public async Task Handle(DeleteWebsiteCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var website = await websiteRepository.GetByIdAsync(request.WebsiteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Website), request.WebsiteId);

        if (website.OwnerId != ownerId)
        {
            throw new ForbiddenException();
        }

        var subdomain = website.Subdomain.Value;
        websiteRepository.Remove(website);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CacheKeys.WebsiteDetail(website.Id), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.UserWebsites(ownerId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.PublishedSite(subdomain), cancellationToken);
        await searchService.DeleteWebsiteAsync(website.Id, cancellationToken);
    }
}
