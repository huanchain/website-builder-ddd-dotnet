using System.Text.Json;
using FluentAssertions;
using Moq;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Pages;
using WebsiteBuilder.Application.Features.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Repositories;
using WebsiteBuilder.Infrastructure.Rendering;
using WebsiteBuilder.Infrastructure.Security;
using Xunit;

namespace WebsiteBuilder.Application.UnitTests;

public sealed class ApplicationHandlersTests
{
    [Fact]
    public async Task CreateWebsiteCommandHandler_WhenSubdomainUnique_ShouldPersistWebsite()
    {
        var ownerId = Guid.NewGuid();
        var repoMock = new Mock<IWebsiteRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userMock = new Mock<ICurrentUserService>();

        userMock.Setup(u => u.UserId).Returns(ownerId);
        repoMock.Setup(r => r.SubdomainExistsAsync("my-portfolio", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new CreateWebsiteCommandHandler(repoMock.Object, uowMock.Object, userMock.Object);

        var dto = await handler.Handle(
            new CreateWebsiteCommand("My Portfolio", "my-portfolio", "Personal showcase"),
            CancellationToken.None);

        dto.Name.Should().Be("My Portfolio");
        dto.Subdomain.Should().Be("my-portfolio");
        dto.Pages.Should().ContainSingle();
        repoMock.Verify(r => r.AddAsync(It.IsAny<Website>(), It.IsAny<CancellationToken>()), Times.Once);
        uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateWebsiteCommandHandler_WhenSubdomainTaken_ShouldThrowConflict()
    {
        var repoMock = new Mock<IWebsiteRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userMock = new Mock<ICurrentUserService>();

        userMock.Setup(u => u.UserId).Returns(Guid.NewGuid());
        repoMock.Setup(r => r.SubdomainExistsAsync("taken-site", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateWebsiteCommandHandler(repoMock.Object, uowMock.Object, userMock.Object);

        var act = () => handler.Handle(
            new CreateWebsiteCommand("Taken Site", "taken-site", null),
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task GetPublishedWebsiteQueryHandler_WhenPresentInRedis_ShouldReturnCachedHit()
    {
        var repoMock = new Mock<IWebsiteRepository>();
        var cacheMock = new Mock<ICacheService>();

        var cachedSite = new PublishedWebsiteDto(
            Guid.NewGuid(),
            "Cached Site",
            "cached-demo",
            "From Redis",
            2,
            DateTime.UtcNow,
            ThemeSettings.Default().ToDto(),
            [],
            ServedFromCache: false);

        cacheMock.Setup(c => c.GetAsync<PublishedWebsiteDto>(CacheKeys.PublishedSite("cached-demo"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedSite);

        var handler = new GetPublishedWebsiteQueryHandler(repoMock.Object, cacheMock.Object);
        var result = await handler.Handle(new GetPublishedWebsiteQuery("cached-demo"), CancellationToken.None);

        result.ServedFromCache.Should().BeTrue();
        result.Name.Should().Be("Cached Site");
        repoMock.Verify(r => r.GetBySubdomainAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePageLayoutCommandHandler_WhenDifferentOwner_ShouldThrowForbidden()
    {
        var realOwner = Guid.NewGuid();
        var intruder = Guid.NewGuid();
        var site = Website.Create(realOwner, "Protected", "protected-site");

        var repoMock = new Mock<IWebsiteRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userMock = new Mock<ICurrentUserService>();

        userMock.Setup(u => u.UserId).Returns(intruder);
        repoMock.Setup(r => r.GetByIdAsync(site.Id, It.IsAny<CancellationToken>())).ReturnsAsync(site);

        var handler = new UpdatePageLayoutCommandHandler(repoMock.Object, uowMock.Object, userMock.Object);
        var act = () => handler.Handle(
            new UpdatePageLayoutCommand(site.Id, site.Pages.First().Id, []),
            CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public void HtmlRendererService_ShouldRenderEscapedHtml5Document()
    {
        var propsJson = JsonSerializer.Serialize(new { headline = "Hello <script>alert(1)</script> World", primaryCtaText = "Start" });
        var props = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(propsJson)!;

        var site = Website.Create(
            Guid.NewGuid(),
            "Safe Site",
            "safe-site",
            "Desc",
            ThemeSettings.Default(),
            [new BlockNode { Id = "hero-1", Type = BlockTypes.Hero, Props = props }]);

        var renderer = new HtmlRendererService();
        var html = renderer.RenderPageHtml(site, site.Pages.First());

        html.Should().Contain("<!DOCTYPE html>");
        html.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;");
        html.Should().NotContain("<script>alert(1)</script>");
    }

    [Fact]
    public void Pbkdf2PasswordHasher_ShouldHashAndVerifyCorrectly()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("StrongPass!123");

        hasher.Verify("StrongPass!123", hash).Should().BeTrue();
        hasher.Verify("WrongPass!123", hash).Should().BeFalse();
    }
}
