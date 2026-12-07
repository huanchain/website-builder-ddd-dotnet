using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Infrastructure.Persistence;

public sealed class DatabaseSeeder(
    ApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IWebsiteSearchService searchService,
    ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedTemplatesAsync(cancellationToken);
        await SeedDemoUserAndWebsiteAsync(cancellationToken);

        var allSites = await dbContext.Websites.Include(w => w.Pages).ToListAsync(cancellationToken);
        if (allSites.Count > 0)
        {
            await searchService.ReindexAllAsync(allSites, cancellationToken);
        }
    }

    private async Task SeedTemplatesAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.WebsiteTemplates.AnyAsync(cancellationToken))
        {
            return;
        }

        logger.LogInformation("Seeding starter website templates...");

        var templates = new List<WebsiteTemplate>
        {
            WebsiteTemplate.Create(
                Guid.Parse("11111111-1111-4111-8111-111111111101"),
                "SaaS Launchpad",
                "SaaS",
                "High-converting SaaS landing page with navbar, hero, feature grid, pricing tiers, and contact form.",
                "https://images.unsplash.com/photo-1460925895917-afdab827c52f?w=800",
                ThemeSettings.Create("#2563eb", "#7c3aed", "#ffffff", "#f8fafc", "#0f172a", "Inter, system-ui, sans-serif", 12),
                BuildSaasBlocks()),

            WebsiteTemplate.Create(
                Guid.Parse("11111111-1111-4111-8111-111111111102"),
                "Studio Portfolio",
                "Portfolio",
                "Minimalist dark-accent creative portfolio for designers, developers, and agencies.",
                "https://images.unsplash.com/photo-1507238691740-187a5b1d37b8?w=800",
                ThemeSettings.Create("#8b5cf6", "#ec4899", "#0f172a", "#1e293b", "#f8fafc", "Plus Jakarta Sans, system-ui, sans-serif", 16),
                BuildPortfolioBlocks()),

            WebsiteTemplate.Create(
                Guid.Parse("11111111-1111-4111-8111-111111111103"),
                "Artisan Coffee & Bistro",
                "Business",
                "Warm hospitality template with editorial hero imagery, signature highlights, testimonials, and booking form.",
                "https://images.unsplash.com/photo-1495474472287-4d71bcdd2085?w=800",
                ThemeSettings.Create("#b45309", "#0f766e", "#fffbeb", "#fef3c7", "#1c1917", "Georgia, serif", 10),
                BuildBistroBlocks())
        };

        await dbContext.WebsiteTemplates.AddRangeAsync(templates, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedDemoUserAndWebsiteAsync(CancellationToken cancellationToken)
    {
        var demoEmail = Email.Create("demo@siteforge.dev");
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == demoEmail, cancellationToken);

        if (user is null)
        {
            logger.LogInformation("Seeding demo creator account (demo@siteforge.dev)...");
            user = User.Register("demo@siteforge.dev", "Demo Creator", passwordHasher.Hash("Demo@12345"), UserRole.Admin);
            await dbContext.Users.AddAsync(user, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var demoSubdomain = Subdomain.Create("siteforge-demo");
        var exists = await dbContext.Websites.AnyAsync(w => w.Subdomain == demoSubdomain, cancellationToken);
        if (!exists)
        {
            logger.LogInformation("Seeding published demo website (siteforge-demo)...");
            var site = Website.Create(
                user.Id,
                "SiteForge Demo SaaS",
                "siteforge-demo",
                "Live demo website created with the drag-and-drop DDD builder.",
                ThemeSettings.Default(),
                BuildSaasBlocks());

            site.AddPage(
                "About",
                "about",
                isHomePage: false,
                SeoMetadata.Create("About SiteForge", "Learn about our architecture."),
                [
                    Node("nav-about", BlockTypes.Navbar, new { brand = "SiteForge", ctaText = "Launch App", ctaUrl = "/", links = new[] { "Home", "About" } }),
                    Node("hd-about", BlockTypes.Heading, new { text = "Built with .NET 8, DDD, SQL Server & Redis" }),
                    Node("txt-about", BlockTypes.Text, new { text = "Every website aggregate enforces domain invariants, persists layouts in SQL Server, and delivers published snapshots at edge speed via Redis." }),
                    Node("ft-about", BlockTypes.Footer, new { copyright = "© 2026 SiteForge Demo" })
                ]);

            site.Publish();
            await dbContext.Websites.AddAsync(site, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static List<BlockNode> BuildSaasBlocks() =>
    [
        Node("saas-nav", BlockTypes.Navbar, new
        {
            brand = "NovaCloud",
            ctaText = "Start Free Trial",
            ctaUrl = "#pricing",
            links = new[] { "Features", "Pricing", "Contact" }
        }),
        Node("saas-hero", BlockTypes.Hero, new
        {
            badge = "New: Visual Drag-and-Drop v2.0",
            headline = "Ship stunning websites without writing boilerplate",
            subheadline = "Compose responsive landing pages visually, customize themes live, and publish instantly backed by .NET 8 DDD + Redis.",
            primaryCtaText = "Launch Your Site",
            primaryCtaUrl = "#pricing",
            secondaryCtaText = "Explore Features"
        }),
        Node("saas-features", BlockTypes.Features, new
        {
            title = "Engineered for speed and craft",
            items = new[]
            {
                new { title = "Drag & Drop Studio", description = "Arrange blocks, reorder sections, and inspect properties with instant visual feedback." },
                new { title = "Redis-Cached Delivery", description = "Published snapshots are served straight from Redis for sub-millisecond page responses." },
                new { title = "Clean HTML Export", description = "Download semantic, dependency-free HTML5 & CSS bundles ready for any static host." }
            }
        }),
        Node("saas-pricing", BlockTypes.Pricing, new
        {
            title = "Pricing that scales with your ideas",
            plans = new[]
            {
                new { name = "Starter", price = "$0/mo", description = "Up to 3 websites, visual builder, and HTML export." },
                new { name = "Pro", price = "$29/mo", description = "Unlimited sites, custom subdomains, Redis CDN caching." },
                new { name = "Enterprise", price = "$99/mo", description = "Team RBAC, dedicated SQL Server, SLA & Kubernetes." }
            }
        }),
        Node("saas-quote", BlockTypes.Testimonials, new
        {
            title = "Trusted by product teams",
            quote = "Our team went from wireframes to a live, cached production website in under 20 minutes.",
            author = "Minh Tran, Head of Engineering"
        }),
        Node("saas-contact", BlockTypes.ContactForm, new
        {
            title = "Ready to build together?",
            buttonText = "Request Demo"
        }),
        Node("saas-footer", BlockTypes.Footer, new
        {
            copyright = "© 2026 NovaCloud — Crafted with SiteForge DDD Website Builder."
        })
    ];

    private static List<BlockNode> BuildPortfolioBlocks() =>
    [
        Node("port-nav", BlockTypes.Navbar, new { brand = "AURA.STUDIO", ctaText = "Hire Us", ctaUrl = "#contact", links = new[] { "Work", "Services", "Contact" } }),
        Node("port-hero", BlockTypes.Hero, new
        {
            badge = "Digital Product Studio",
            headline = "We design interfaces people remember",
            subheadline = "Brand systems, interactive web apps, and conversion-focused marketing websites.",
            primaryCtaText = "View Projects",
            primaryCtaUrl = "#features",
            secondaryCtaText = "Book a Call"
        }),
        Node("port-img", BlockTypes.Image, new
        {
            src = "https://images.unsplash.com/photo-1498050108023-c5249f4df085?w=1200",
            alt = "Creative studio workspace",
            caption = "Selected Case Studies 2026"
        }),
        Node("port-features", BlockTypes.Features, new
        {
            title = "Capabilities",
            items = new[]
            {
                new { title = "Product Design", description = "Design systems, prototypes, and high-craft UX." },
                new { title = "Frontend Engineering", description = "React, TypeScript, and blazing-fast animations." },
                new { title = "Cloud Architecture", description = ".NET 8 microservices, Docker, and Kubernetes." }
            }
        }),
        Node("port-contact", BlockTypes.ContactForm, new { title = "Start a conversation", buttonText = "Send Inquiry" }),
        Node("port-footer", BlockTypes.Footer, new { copyright = "© 2026 AURA STUDIO" })
    ];

    private static List<BlockNode> BuildBistroBlocks() =>
    [
        Node("cafe-nav", BlockTypes.Navbar, new { brand = "Roast & Ember", ctaText = "Reserve Table", ctaUrl = "#contact", links = new[] { "Menu", "Story", "Visit" } }),
        Node("cafe-hero", BlockTypes.Hero, new
        {
            badge = "Small-Batch Specialty Roastery",
            headline = "Freshly roasted beans & sourdough every morning",
            subheadline = "Single-origin pour-overs, seasonal pastries, and cozy sunlit tables in the heart of town.",
            primaryCtaText = "Explore Menu",
            primaryCtaUrl = "#features",
            secondaryCtaText = "Find Us"
        }),
        Node("cafe-features", BlockTypes.Features, new
        {
            title = "House Signatures",
            items = new[]
            {
                new { title = "Honey Cinnamon Latte", description = "Double espresso with raw wildflower honey and steamed oat milk." },
                new { title = "Country Sourdough", description = "36-hour naturally leavened loaves baked at dawn." },
                new { title = "Weekend Tasting Flights", description = "Guided pour-over flights featuring Ethiopian & Colombian lots." }
            }
        }),
        Node("cafe-footer", BlockTypes.Footer, new { copyright = "© 2026 Roast & Ember Coffee Co." })
    ];

    private static BlockNode Node(string id, string type, object propsObj)
    {
        var json = JsonSerializer.Serialize(propsObj, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var props = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json) ?? new();
        return new BlockNode { Id = id, Type = type, Props = props };
    }
}
