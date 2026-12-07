using FluentAssertions;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Common;
using Xunit;

namespace WebsiteBuilder.Domain.UnitTests;

public sealed class WebsiteAggregateTests
{
    [Fact]
    public void Create_ShouldInitializeDefaultHomePage_AndRaiseCreatedEvent()
    {
        var ownerId = Guid.NewGuid();

        var website = Website.Create(ownerId, "Acme Landing", "acme-landing", "Marketing site");

        website.Name.Should().Be("Acme Landing");
        website.Subdomain.Value.Should().Be("acme-landing");
        website.Status.Should().Be(WebsiteStatus.Draft);
        website.Pages.Should().ContainSingle();
        website.Pages.First().IsHomePage.Should().BeTrue();
        website.Pages.First().Slug.Value.Should().Be("home");
        website.DomainEvents.Should().ContainSingle(e => e is WebsiteCreatedEvent);
    }

    [Fact]
    public void AddPage_WithDuplicateSlug_ShouldThrowDomainException()
    {
        var website = Website.Create(Guid.NewGuid(), "Acme", "acme-site");

        var act = () => website.AddPage("Another Home", "home");

        act.Should().Throw<DomainException>()
            .Where(ex => ex.Code == "DUPLICATE_PAGE_SLUG");
    }

    [Fact]
    public void RemovePage_WhenOnlyOnePageRemains_ShouldThrowDomainException()
    {
        var website = Website.Create(Guid.NewGuid(), "Acme", "acme-site");
        var homePageId = website.Pages.First().Id;

        var act = () => website.RemovePage(homePageId);

        act.Should().Throw<DomainException>()
            .Where(ex => ex.Code == "LAST_PAGE_REQUIRED");
    }

    [Fact]
    public void UpdatePageLayout_WithValidBlocks_ShouldPersistAndRaiseEvent()
    {
        var website = Website.Create(Guid.NewGuid(), "Acme", "acme-site");
        var homePage = website.Pages.First();
        website.ClearDomainEvents();

        var blocks = new List<BlockNode>
        {
            new() { Id = "blk-1", Type = BlockTypes.Hero },
            new() { Id = "blk-2", Type = BlockTypes.Footer }
        };

        var updated = website.UpdatePageLayout(homePage.Id, blocks);

        updated.GetBlocks().Should().HaveCount(2);
        website.DomainEvents.Should().ContainSingle(e => e is PageLayoutUpdatedEvent);
    }

    [Fact]
    public void UpdatePageLayout_WithUnsupportedBlockType_ShouldThrowDomainException()
    {
        var website = Website.Create(Guid.NewGuid(), "Acme", "acme-site");
        var homePage = website.Pages.First();

        var blocks = new List<BlockNode>
        {
            new() { Id = "blk-1", Type = "malicious-script" }
        };

        var act = () => website.UpdatePageLayout(homePage.Id, blocks);

        act.Should().Throw<DomainException>()
            .Where(ex => ex.Code == "UNSUPPORTED_BLOCK_TYPE");
    }

    [Fact]
    public void Publish_ShouldIncrementVersion_CreateSnapshot_AndRaisePublishedEvent()
    {
        var website = Website.Create(Guid.NewGuid(), "Acme", "acme-site");
        website.ClearDomainEvents();

        website.Publish();

        website.Status.Should().Be(WebsiteStatus.Published);
        website.PublishedVersion.Should().Be(1);
        website.PublishedSnapshotJson.Should().NotBeNullOrWhiteSpace();
        website.PublishedAtUtc.Should().NotBeNull();
        website.DomainEvents.Should().ContainSingle(e => e is WebsitePublishedEvent);
    }
}

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("my-site", "my-site")]
    [InlineData("  NovaCloud99 ", "novacloud99")]
    public void Subdomain_Create_ValidValues_ShouldNormalize(string input, string expected)
    {
        var sub = Subdomain.Create(input);
        sub.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("api")]
    [InlineData("www")]
    [InlineData("ab")]
    [InlineData("-bad-start")]
    [InlineData("has space")]
    public void Subdomain_Create_InvalidOrReserved_ShouldThrow(string input)
    {
        var act = () => Subdomain.Create(input);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void ThemeSettings_Create_InvalidColor_ShouldThrow()
    {
        var act = () => ThemeSettings.Create("not-a-color", "#7c3aed", "#ffffff", "#f8fafc", "#0f172a", "Inter", 12);
        act.Should().Throw<DomainException>().Where(ex => ex.Code == "INVALID_COLOR");
    }

    [Fact]
    public void User_Register_ShouldNormalizeEmailAndRaiseEvent()
    {
        var user = User.Register("  Alice@Example.COM ", "Alice Nguyen", "hashed-secret");

        user.Email.Value.Should().Be("alice@example.com");
        user.FullName.Should().Be("Alice Nguyen");
        user.IsActive.Should().BeTrue();
        user.DomainEvents.Should().ContainSingle(e => e is UserRegisteredEvent);
    }
}
