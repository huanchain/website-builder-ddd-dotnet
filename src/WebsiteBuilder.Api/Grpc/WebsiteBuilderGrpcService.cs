using System.Text.Json;
using Grpc.Core;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using WebsiteBuilder.Api.Grpc.V1;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Pages;
using WebsiteBuilder.Application.Features.Templates;
using WebsiteBuilder.Application.Features.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Api.Grpc;

public sealed class WebsiteBuilderGrpcService(
    ISender sender,
    IHtmlRendererService htmlRendererService)
    : WebsiteBuilderGrpc.WebsiteBuilderGrpcBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    [AllowAnonymous]
    public override async Task<PublishedSiteReply> GetPublishedSite(
        GetPublishedSiteRequest request,
        ServerCallContext context)
    {
        var site = await sender.Send(new GetPublishedWebsiteQuery(request.Subdomain), context.CancellationToken);

        var reply = new PublishedSiteReply
        {
            WebsiteId = site.WebsiteId.ToString(),
            Name = site.Name,
            Subdomain = site.Subdomain,
            Description = site.Description,
            Version = site.Version,
            PublishedAtUtc = site.PublishedAtUtc.ToString("O"),
            Theme = ToThemeMessage(site.Theme),
            ServedFromCache = site.ServedFromCache
        };

        foreach (var page in site.Pages)
        {
            reply.Pages.Add(new PageReply
            {
                Id = page.Id.ToString(),
                WebsiteId = site.WebsiteId.ToString(),
                Title = page.Title,
                Slug = page.Slug,
                IsHomePage = page.IsHomePage,
                OrderIndex = page.OrderIndex,
                Seo = ToSeoMessage(page.Seo),
                BlocksJson = JsonSerializer.Serialize(page.Blocks, JsonOptions),
                UpdatedAtUtc = site.PublishedAtUtc.ToString("O")
            });
        }

        return reply;
    }

    [AllowAnonymous]
    public override async Task<RenderHtmlReply> RenderPublishedHtml(
        RenderPublishedHtmlRequest request,
        ServerCallContext context)
    {
        var site = await sender.Send(new GetPublishedWebsiteQuery(request.Subdomain), context.CancellationToken);
        var html = htmlRendererService.RenderPublishedSnapshotPageHtml(
            site,
            string.IsNullOrWhiteSpace(request.Slug) ? null : request.Slug);

        return new RenderHtmlReply
        {
            Subdomain = site.Subdomain,
            Slug = string.IsNullOrWhiteSpace(request.Slug) ? "home" : request.Slug,
            Html = html,
            ServedFromCache = site.ServedFromCache
        };
    }

    [AllowAnonymous]
    public override async Task<ListTemplatesReply> ListTemplates(
        ListTemplatesRequest request,
        ServerCallContext context)
    {
        var category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category;
        var templates = await sender.Send(new GetTemplatesQuery(category), context.CancellationToken);

        var reply = new ListTemplatesReply();
        foreach (var tpl in templates)
        {
            reply.Templates.Add(new TemplateMessage
            {
                Id = tpl.Id.ToString(),
                Name = tpl.Name,
                Category = tpl.Category,
                Description = tpl.Description,
                ThumbnailUrl = tpl.ThumbnailUrl,
                Theme = ToThemeMessage(tpl.Theme),
                DefaultBlocksJson = JsonSerializer.Serialize(tpl.DefaultBlocks, JsonOptions),
                IsFeatured = tpl.IsFeatured
            });
        }

        return reply;
    }

    [Authorize]
    public override async Task<WebsiteListReply> GetUserWebsites(
        GetUserWebsitesRequest request,
        ServerCallContext context)
    {
        var websites = await sender.Send(new GetUserWebsitesQuery(), context.CancellationToken);
        var reply = new WebsiteListReply();

        foreach (var site in websites)
        {
            reply.Websites.Add(new WebsiteSummaryMessage
            {
                Id = site.Id.ToString(),
                Name = site.Name,
                Subdomain = site.Subdomain,
                Description = site.Description,
                Status = site.Status,
                PageCount = site.PageCount,
                PublishedVersion = site.PublishedVersion,
                PublishedAtUtc = site.PublishedAtUtc?.ToString("O") ?? string.Empty,
                UpdatedAtUtc = site.UpdatedAtUtc.ToString("O")
            });
        }

        return reply;
    }

    [Authorize]
    public override async Task<WebsiteDetailReply> GetWebsiteById(
        GetWebsiteByIdRequest request,
        ServerCallContext context)
    {
        var websiteId = ParseGuid(request.WebsiteId, nameof(request.WebsiteId));
        var detail = await sender.Send(new GetWebsiteByIdQuery(websiteId), context.CancellationToken);
        return ToDetailReply(detail);
    }

    [Authorize]
    public override async Task<WebsiteDetailReply> CreateWebsite(
        CreateWebsiteRequest request,
        ServerCallContext context)
    {
        ThemeSettingsDto? theme = request.Theme is null
            ? null
            : new ThemeSettingsDto(
                request.Theme.PrimaryColor,
                request.Theme.SecondaryColor,
                request.Theme.BackgroundColor,
                request.Theme.SurfaceColor,
                request.Theme.TextColor,
                request.Theme.FontFamily,
                request.Theme.BorderRadiusPx);

        IReadOnlyList<BlockNode>? starterBlocks = null;
        if (!string.IsNullOrWhiteSpace(request.StarterBlocksJson))
        {
            starterBlocks = DeserializeBlocks(request.StarterBlocksJson);
        }

        var detail = await sender.Send(
            new CreateWebsiteCommand(request.Name, request.Subdomain, request.Description, theme, starterBlocks),
            context.CancellationToken);

        return ToDetailReply(detail);
    }

    [Authorize]
    public override async Task<PageReply> UpdatePageLayout(
        UpdatePageLayoutRequest request,
        ServerCallContext context)
    {
        var websiteId = ParseGuid(request.WebsiteId, nameof(request.WebsiteId));
        var pageId = ParseGuid(request.PageId, nameof(request.PageId));
        var blocks = DeserializeBlocks(request.BlocksJson);

        var page = await sender.Send(
            new UpdatePageLayoutCommand(websiteId, pageId, blocks),
            context.CancellationToken);

        return ToPageReply(page);
    }

    [Authorize]
    public override async Task<WebsiteDetailReply> PublishWebsite(
        PublishWebsiteRequest request,
        ServerCallContext context)
    {
        var websiteId = ParseGuid(request.WebsiteId, nameof(request.WebsiteId));
        var detail = await sender.Send(new PublishWebsiteCommand(websiteId), context.CancellationToken);
        return ToDetailReply(detail);
    }

    [AllowAnonymous]
    public override async Task StreamPublishedSiteSnapshot(
        GetPublishedSiteRequest request,
        IServerStreamWriter<SiteSnapshotEvent> responseStream,
        ServerCallContext context)
    {
        var lastVersion = -1;
        for (var tick = 0; tick < 60 && !context.CancellationToken.IsCancellationRequested; tick++)
        {
            var site = await sender.Send(new GetPublishedWebsiteQuery(request.Subdomain), context.CancellationToken);
            if (site.Version != lastVersion || tick == 0)
            {
                lastVersion = site.Version;
                await responseStream.WriteAsync(new SiteSnapshotEvent
                {
                    Subdomain = site.Subdomain,
                    Version = site.Version,
                    ServedFromCache = site.ServedFromCache,
                    PageCount = site.Pages.Count,
                    EmittedAtUtc = DateTime.UtcNow.ToString("O")
                }, context.CancellationToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), context.CancellationToken);
        }
    }

    private static Guid ParseGuid(string value, string fieldName)
    {
        if (!Guid.TryParse(value, out var parsed))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"'{fieldName}' must be a valid GUID."));
        }

        return parsed;
    }

    private static List<BlockNode> DeserializeBlocks(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<BlockNode>>(json, JsonOptions) ?? [];
        }
        catch (JsonException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"Invalid blocks_json payload: {ex.Message}"));
        }
    }

    private static WebsiteDetailReply ToDetailReply(WebsiteDetailDto detail)
    {
        var reply = new WebsiteDetailReply
        {
            Id = detail.Id.ToString(),
            OwnerId = detail.OwnerId.ToString(),
            Name = detail.Name,
            Subdomain = detail.Subdomain,
            Description = detail.Description,
            Status = detail.Status,
            PublishedVersion = detail.PublishedVersion,
            PublishedAtUtc = detail.PublishedAtUtc?.ToString("O") ?? string.Empty,
            Theme = ToThemeMessage(detail.Theme),
            CreatedAtUtc = detail.CreatedAtUtc.ToString("O"),
            UpdatedAtUtc = detail.UpdatedAtUtc.ToString("O")
        };

        foreach (var page in detail.Pages)
        {
            reply.Pages.Add(ToPageReply(page));
        }

        return reply;
    }

    private static PageReply ToPageReply(PageDto page) => new()
    {
        Id = page.Id.ToString(),
        WebsiteId = page.WebsiteId.ToString(),
        Title = page.Title,
        Slug = page.Slug,
        IsHomePage = page.IsHomePage,
        OrderIndex = page.OrderIndex,
        Seo = ToSeoMessage(page.Seo),
        BlocksJson = JsonSerializer.Serialize(page.Blocks, JsonOptions),
        UpdatedAtUtc = page.UpdatedAtUtc.ToString("O")
    };

    private static ThemeSettingsMessage ToThemeMessage(ThemeSettingsDto theme) => new()
    {
        PrimaryColor = theme.PrimaryColor,
        SecondaryColor = theme.SecondaryColor,
        BackgroundColor = theme.BackgroundColor,
        SurfaceColor = theme.SurfaceColor,
        TextColor = theme.TextColor,
        FontFamily = theme.FontFamily,
        BorderRadiusPx = theme.BorderRadiusPx
    };

    private static SeoMetadataMessage ToSeoMessage(SeoMetadataDto seo) => new()
    {
        MetaTitle = seo.MetaTitle,
        MetaDescription = seo.MetaDescription,
        OgImageUrl = seo.OgImageUrl ?? string.Empty
    };
}
