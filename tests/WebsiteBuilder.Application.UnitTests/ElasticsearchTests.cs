using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.DomainEventHandlers;
using WebsiteBuilder.Application.Features.Search;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Repositories;
using WebsiteBuilder.Infrastructure.Search;
using Xunit;

namespace WebsiteBuilder.Application.UnitTests;

public sealed class ElasticsearchTests
{
    [Fact]
    public void WebsiteDocumentMapper_ShouldExtractTextFromNestedBlocksAndSkipUrls()
    {
        var heroProps = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            JsonSerializer.Serialize(new
            {
                headline = "Supercharge Your Storefront",
                subheadline = "Drag and drop with Elasticsearch",
                primaryCtaUrl = "https://example.com/secret-url"
            }))!;

        var featureProps = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            JsonSerializer.Serialize(new
            {
                title = "Core Capabilities",
                items = new[]
                {
                    new { title = "Instant Search", description = "Fuzzy matching across every section" }
                }
            }))!;

        var website = Website.Create(
            Guid.NewGuid(),
            "Commerce Pro",
            "commerce-pro",
            "Modern storefront",
            ThemeSettings.Default(),
            [
                new BlockNode { Id = "h1", Type = BlockTypes.Hero, Props = heroProps },
                new BlockNode { Id = "f1", Type = BlockTypes.Features, Props = featureProps }
            ]);

        var doc = WebsiteDocumentMapper.ToDocument(website);

        doc.Name.Should().Be("Commerce Pro");
        doc.Subdomain.Should().Be("commerce-pro");
        doc.PageTitles.Should().Contain("Home");
        doc.SearchableContent.Should().Contain("Supercharge Your Storefront");
        doc.SearchableContent.Should().Contain("Fuzzy matching across every section");
        doc.SearchableContent.Should().NotContain("secret-url");
    }

    [Fact]
    public async Task WebsiteSearchSyncHandler_OnWebsitePublished_ShouldIndexWebsiteInElasticsearch()
    {
        var website = Website.Create(Guid.NewGuid(), "Searchable Site", "searchable-site");
        website.Publish();

        var repoMock = new Mock<IWebsiteRepository>();
        var searchMock = new Mock<IWebsiteSearchService>();
        repoMock.Setup(r => r.GetByIdAsync(website.Id, It.IsAny<CancellationToken>())).ReturnsAsync(website);

        var handler = new WebsiteSearchSyncHandler(
            repoMock.Object,
            searchMock.Object,
            NullLogger<WebsiteSearchSyncHandler>.Instance);

        await handler.Handle(
            new WebsitePublishedEvent(website.Id, website.OwnerId, website.Subdomain.Value, 1),
            CancellationToken.None);

        searchMock.Verify(s => s.IndexWebsiteAsync(website, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchMyWebsitesQueryHandler_ShouldDelegateToElasticsearchScopedToCurrentUser()
    {
        var userId = Guid.NewGuid();
        var userMock = new Mock<ICurrentUserService>();
        var searchMock = new Mock<IWebsiteSearchService>();
        userMock.Setup(u => u.UserId).Returns(userId);

        var expected = new WebsiteSearchResponseDto("saas", 1, 1, 20, "elasticsearch", [
            new WebsiteSearchHitDto(Guid.NewGuid(), "SaaS Launchpad", "saas-launch", "Desc", "Published", ["Home"], 1, 3.2, DateTime.UtcNow)
        ]);

        searchMock
            .Setup(s => s.SearchWebsitesAsync("saas", userId, false, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var handler = new SearchMyWebsitesQueryHandler(searchMock.Object, userMock.Object);
        var result = await handler.Handle(new SearchMyWebsitesQuery("saas"), CancellationToken.None);

        result.Engine.Should().Be("elasticsearch");
        result.TotalHits.Should().Be(1);
        result.Hits.Should().ContainSingle(h => h.Subdomain == "saas-launch");
    }
}
