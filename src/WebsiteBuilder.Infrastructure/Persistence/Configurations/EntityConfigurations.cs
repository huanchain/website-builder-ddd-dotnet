using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebsiteBuilder.Domain.Aggregates.Templates;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email)
            .HasConversion(e => e.Value, v => Email.Create(v))
            .HasMaxLength(256)
            .IsRequired();

        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.FullName).HasMaxLength(120).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(u => u.IsActive).IsRequired();
        builder.Ignore(u => u.DomainEvents);
    }
}

public sealed class WebsiteConfiguration : IEntityTypeConfiguration<Website>
{
    public void Configure(EntityTypeBuilder<Website> builder)
    {
        builder.ToTable("Websites");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.OwnerId).IsRequired();
        builder.HasIndex(w => w.OwnerId);

        builder.Property(w => w.Name).HasMaxLength(120).IsRequired();

        builder.Property(w => w.Subdomain)
            .HasConversion(s => s.Value, v => Subdomain.Create(v))
            .HasMaxLength(63)
            .IsRequired();

        builder.HasIndex(w => w.Subdomain).IsUnique();

        builder.Property(w => w.Description).HasMaxLength(500).IsRequired();
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(w => w.PublishedSnapshotJson).HasColumnType("nvarchar(max)");

        builder.OwnsOne(w => w.Theme, theme =>
        {
            theme.Property(t => t.PrimaryColor).HasColumnName("ThemePrimaryColor").HasMaxLength(20).IsRequired();
            theme.Property(t => t.SecondaryColor).HasColumnName("ThemeSecondaryColor").HasMaxLength(20).IsRequired();
            theme.Property(t => t.BackgroundColor).HasColumnName("ThemeBackgroundColor").HasMaxLength(20).IsRequired();
            theme.Property(t => t.SurfaceColor).HasColumnName("ThemeSurfaceColor").HasMaxLength(20).IsRequired();
            theme.Property(t => t.TextColor).HasColumnName("ThemeTextColor").HasMaxLength(20).IsRequired();
            theme.Property(t => t.FontFamily).HasColumnName("ThemeFontFamily").HasMaxLength(120).IsRequired();
            theme.Property(t => t.BorderRadiusPx).HasColumnName("ThemeBorderRadiusPx").IsRequired();
        });

        builder.HasMany(w => w.Pages)
            .WithOne()
            .HasForeignKey(p => p.WebsiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(w => w.Pages)
            .HasField("_pages")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(w => w.DomainEvents);
    }
}

public sealed class PageConfiguration : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> builder)
    {
        builder.ToTable("Pages");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.WebsiteId).IsRequired();
        builder.Property(p => p.Title).HasMaxLength(120).IsRequired();

        builder.Property(p => p.Slug)
            .HasConversion(s => s.Value, v => PageSlug.Create(v))
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(p => new { p.WebsiteId, p.Slug }).IsUnique();

        builder.Property(p => p.IsHomePage).IsRequired();
        builder.Property(p => p.OrderIndex).IsRequired();
        builder.Property(p => p.BlocksJson).HasColumnType("nvarchar(max)").IsRequired();

        builder.OwnsOne(p => p.Seo, seo =>
        {
            seo.Property(s => s.MetaTitle).HasColumnName("SeoMetaTitle").HasMaxLength(160).IsRequired();
            seo.Property(s => s.MetaDescription).HasColumnName("SeoMetaDescription").HasMaxLength(320).IsRequired();
            seo.Property(s => s.OgImageUrl).HasColumnName("SeoOgImageUrl").HasMaxLength(500);
        });
    }
}

public sealed class WebsiteTemplateConfiguration : IEntityTypeConfiguration<WebsiteTemplate>
{
    public void Configure(EntityTypeBuilder<WebsiteTemplate> builder)
    {
        builder.ToTable("WebsiteTemplates");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).HasMaxLength(120).IsRequired();
        builder.Property(t => t.Category).HasMaxLength(60).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(500).IsRequired();
        builder.Property(t => t.ThumbnailUrl).HasMaxLength(500).IsRequired();
        builder.Property(t => t.DefaultBlocksJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(t => t.IsFeatured).IsRequired();

        builder.OwnsOne(t => t.Theme, theme =>
        {
            theme.Property(x => x.PrimaryColor).HasColumnName("ThemePrimaryColor").HasMaxLength(20).IsRequired();
            theme.Property(x => x.SecondaryColor).HasColumnName("ThemeSecondaryColor").HasMaxLength(20).IsRequired();
            theme.Property(x => x.BackgroundColor).HasColumnName("ThemeBackgroundColor").HasMaxLength(20).IsRequired();
            theme.Property(x => x.SurfaceColor).HasColumnName("ThemeSurfaceColor").HasMaxLength(20).IsRequired();
            theme.Property(x => x.TextColor).HasColumnName("ThemeTextColor").HasMaxLength(20).IsRequired();
            theme.Property(x => x.FontFamily).HasColumnName("ThemeFontFamily").HasMaxLength(120).IsRequired();
            theme.Property(x => x.BorderRadiusPx).HasColumnName("ThemeBorderRadiusPx").IsRequired();
        });

        builder.Ignore(t => t.DomainEvents);
    }
}
