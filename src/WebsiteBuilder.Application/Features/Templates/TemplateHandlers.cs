using FluentValidation;
using MediatR;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.Templates;

public sealed record GetTemplatesQuery(string? Category = null) : IRequest<IReadOnlyList<WebsiteTemplateDto>>;

public sealed class GetTemplatesQueryHandler(
    ITemplateRepository templateRepository,
    ICacheService cacheService)
    : IRequestHandler<GetTemplatesQuery, IReadOnlyList<WebsiteTemplateDto>>
{
    public async Task<IReadOnlyList<WebsiteTemplateDto>> Handle(GetTemplatesQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = CacheKeys.Templates(request.Category);
        var cached = await cacheService.GetAsync<List<WebsiteTemplateDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var templates = await templateRepository.GetAllAsync(request.Category, cancellationToken);
        var dtos = templates.Select(t => t.ToDto()).ToList();

        await cacheService.SetAsync(cacheKey, dtos, TimeSpan.FromMinutes(30), cancellationToken);
        return dtos;
    }
}

public sealed record CreateWebsiteFromTemplateCommand(
    Guid TemplateId,
    string Name,
    string Subdomain,
    string? Description) : IRequest<WebsiteDetailDto>;

public sealed class CreateWebsiteFromTemplateCommandValidator : AbstractValidator<CreateWebsiteFromTemplateCommand>
{
    public CreateWebsiteFromTemplateCommandValidator()
    {
        RuleFor(x => x.TemplateId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Subdomain).NotEmpty().MinimumLength(3).MaximumLength(63);
    }
}

public sealed class CreateWebsiteFromTemplateCommandHandler(
    ITemplateRepository templateRepository,
    IWebsiteRepository websiteRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreateWebsiteFromTemplateCommand, WebsiteDetailDto>
{
    public async Task<WebsiteDetailDto> Handle(CreateWebsiteFromTemplateCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUserService.UserId ?? throw new UnauthorizedException();
        var template = await templateRepository.GetByIdAsync(request.TemplateId, cancellationToken)
            ?? throw new NotFoundException(nameof(WebsiteTemplate), request.TemplateId);

        var normalizedSubdomain = request.Subdomain.Trim().ToLowerInvariant();
        if (await websiteRepository.SubdomainExistsAsync(normalizedSubdomain, null, cancellationToken))
        {
            throw new ConflictException($"Subdomain '{normalizedSubdomain}' is already taken.");
        }

        var website = Website.Create(
            ownerId,
            request.Name,
            normalizedSubdomain,
            request.Description ?? template.Description,
            template.Theme,
            template.GetDefaultBlocks());

        await websiteRepository.AddAsync(website, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return website.ToDetailDto();
    }
}
