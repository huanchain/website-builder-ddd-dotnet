using System.Net;
using System.Text;
using System.Text.Json;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Infrastructure.Rendering;

public sealed class HtmlRendererService : IHtmlRendererService
{
    public string RenderPageHtml(Website website, Page page)
    {
        return RenderDocument(
            page.Seo.MetaTitle.Length > 0 ? page.Seo.MetaTitle : $"{website.Name} — {page.Title}",
            page.Seo.MetaDescription.Length > 0 ? page.Seo.MetaDescription : website.Description,
            website.Theme.ToDto(),
            page.GetBlocks());
    }

    public string RenderPublishedSnapshotPageHtml(PublishedWebsiteDto site, string? slug = null)
    {
        var page = string.IsNullOrWhiteSpace(slug)
            ? site.Pages.FirstOrDefault(p => p.IsHomePage) ?? site.Pages.First()
            : site.Pages.FirstOrDefault(p => p.Slug.Equals(slug.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? site.Pages.FirstOrDefault(p => p.IsHomePage)
              ?? site.Pages.First();

        return RenderDocument(
            string.IsNullOrWhiteSpace(page.Seo.MetaTitle) ? $"{site.Name} — {page.Title}" : page.Seo.MetaTitle,
            string.IsNullOrWhiteSpace(page.Seo.MetaDescription) ? site.Description : page.Seo.MetaDescription,
            site.Theme,
            page.Blocks);
    }

    private static string RenderDocument(
        string title,
        string description,
        ThemeSettingsDto theme,
        IReadOnlyList<BlockNode> blocks)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"UTF-8\" />");
        sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\" />");
        sb.AppendLine($"  <title>{Enc(title)}</title>");
        if (!string.IsNullOrWhiteSpace(description))
        {
            sb.AppendLine($"  <meta name=\"description\" content=\"{Enc(description)}\" />");
        }

        sb.AppendLine("  <style>");
        sb.AppendLine($"    :root {{ --primary: {SafeCss(theme.PrimaryColor)}; --secondary: {SafeCss(theme.SecondaryColor)}; --bg: {SafeCss(theme.BackgroundColor)}; --surface: {SafeCss(theme.SurfaceColor)}; --text: {SafeCss(theme.TextColor)}; --radius: {theme.BorderRadiusPx}px; }}");
        sb.AppendLine($"    * {{ box-sizing: border-box; margin: 0; padding: 0; }}");
        sb.AppendLine($"    body {{ font-family: {SafeCss(theme.FontFamily)}; background: var(--bg); color: var(--text); line-height: 1.6; }}");
        sb.AppendLine("    .container { max-width: 1120px; margin: 0 auto; padding: 0 24px; }");
        sb.AppendLine("    .btn { display: inline-block; padding: 12px 24px; border-radius: var(--radius); font-weight: 600; text-decoration: none; cursor: pointer; border: none; }");
        sb.AppendLine("    .btn-primary { background: var(--primary); color: #fff; }");
        sb.AppendLine("    .btn-secondary { background: transparent; border: 2px solid var(--primary); color: var(--primary); }");
        sb.AppendLine("    .grid { display: grid; gap: 24px; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); }");
        sb.AppendLine("    .card { background: var(--surface); border-radius: var(--radius); padding: 28px; border: 1px solid rgba(15,23,42,0.08); }");
        sb.AppendLine("    img { max-width: 100%; height: auto; border-radius: var(--radius); }");
        sb.AppendLine("  </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");

        foreach (var block in blocks)
        {
            sb.AppendLine(RenderBlock(block));
        }

        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }

    private static string RenderBlock(BlockNode block)
    {
        var styleAttr = BuildInlineStyle(block.Styles);
        var type = block.Type.ToLowerInvariant();

        return type switch
        {
            BlockTypes.Navbar => RenderNavbar(block, styleAttr),
            BlockTypes.Hero => RenderHero(block, styleAttr),
            BlockTypes.Heading => $"<section class=\"container\" style=\"padding:24px 24px 8px;{styleAttr}\"><h2 style=\"font-size:2rem;font-weight:700;\">{Enc(GetString(block, "text", "Section Heading"))}</h2></section>",
            BlockTypes.Text => $"<section class=\"container\" style=\"padding:12px 24px;{styleAttr}\"><p style=\"font-size:1.05rem;opacity:.88;\">{Enc(GetString(block, "text", "Write your story here."))}</p></section>",
            BlockTypes.Image => RenderImage(block, styleAttr),
            BlockTypes.Button => RenderButton(block, styleAttr),
            BlockTypes.Features => RenderFeatures(block, styleAttr),
            BlockTypes.Cards => RenderCards(block, styleAttr),
            BlockTypes.Pricing => RenderPricing(block, styleAttr),
            BlockTypes.Testimonials => RenderTestimonials(block, styleAttr),
            BlockTypes.ContactForm => RenderContactForm(block, styleAttr),
            BlockTypes.Columns => RenderColumns(block, styleAttr),
            BlockTypes.Divider => $"<div class=\"container\" style=\"padding:20px 24px;{styleAttr}\"><hr style=\"border:none;border-top:1px solid rgba(15,23,42,0.12);\" /></div>",
            BlockTypes.Footer => RenderFooter(block, styleAttr),
            _ => $"<section class=\"container\" style=\"padding:20px 24px;{styleAttr}\">{Enc(GetString(block, "text", ""))}</section>"
        };
    }

    private static string RenderNavbar(BlockNode block, string styleAttr)
    {
        var brand = Enc(GetString(block, "brand", "SiteForge"));
        var ctaText = Enc(GetString(block, "ctaText", "Get Started"));
        var ctaUrl = SafeUrl(GetString(block, "ctaUrl", "#"));
        var links = GetStringList(block, "links", ["Features", "Pricing", "Contact"]);
        var linksHtml = string.Join("", links.Select(l => $"<a href=\"#{Enc(l.ToLowerInvariant())}\" style=\"color:inherit;text-decoration:none;font-weight:500;\">{Enc(l)}</a>"));

        return $"""
            <header style="border-bottom:1px solid rgba(15,23,42,0.08);padding:16px 0;{styleAttr}">
              <div class="container" style="display:flex;align-items:center;justify-content:space-between;gap:24px;flex-wrap:wrap;">
                <strong style="font-size:1.25rem;color:var(--primary);">{brand}</strong>
                <nav style="display:flex;gap:24px;align-items:center;">{linksHtml}</nav>
                <a class="btn btn-primary" href="{ctaUrl}">{ctaText}</a>
              </div>
            </header>
            """;
    }

    private static string RenderHero(BlockNode block, string styleAttr)
    {
        var badge = Enc(GetString(block, "badge", "Built with SiteForge"));
        var headline = Enc(GetString(block, "headline", "Build websites visually in minutes"));
        var subheadline = Enc(GetString(block, "subheadline", "Drag, drop, customize, and publish responsive sites powered by .NET 8 DDD."));
        var primaryCta = Enc(GetString(block, "primaryCtaText", "Start Building"));
        var primaryUrl = SafeUrl(GetString(block, "primaryCtaUrl", "#"));
        var secondaryCta = Enc(GetString(block, "secondaryCtaText", "Learn More"));

        return $"""
            <section style="padding:84px 0;text-align:center;{styleAttr}">
              <div class="container">
                <span style="display:inline-block;padding:6px 14px;border-radius:999px;background:var(--surface);color:var(--primary);font-size:.875rem;font-weight:600;margin-bottom:20px;">{badge}</span>
                <h1 style="font-size:clamp(2.25rem,5vw,3.75rem);line-height:1.1;font-weight:800;max-width:820px;margin:0 auto 20px;">{headline}</h1>
                <p style="font-size:1.2rem;opacity:.8;max-width:640px;margin:0 auto 32px;">{subheadline}</p>
                <div style="display:flex;gap:14px;justify-content:center;flex-wrap:wrap;">
                  <a class="btn btn-primary" href="{primaryUrl}">{primaryCta}</a>
                  <a class="btn btn-secondary" href="#features">{secondaryCta}</a>
                </div>
              </div>
            </section>
            """;
    }

    private static string RenderImage(BlockNode block, string styleAttr)
    {
        var src = SafeUrl(GetString(block, "src", "https://images.unsplash.com/photo-1498050108023-c5249f4df085?w=1200"));
        var alt = Enc(GetString(block, "alt", "Showcase image"));
        var caption = Enc(GetString(block, "caption", ""));
        var captionHtml = string.IsNullOrEmpty(caption) ? "" : $"<figcaption style=\"margin-top:10px;font-size:.9rem;opacity:.7;text-align:center;\">{caption}</figcaption>";

        return $"<figure class=\"container\" style=\"padding:24px;{styleAttr}\"><img src=\"{src}\" alt=\"{alt}\" style=\"width:100%;object-fit:cover;max-height:480px;\" />{captionHtml}</figure>";
    }

    private static string RenderButton(BlockNode block, string styleAttr)
    {
        var label = Enc(GetString(block, "label", "Click Me"));
        var url = SafeUrl(GetString(block, "url", "#"));
        var align = SafeCss(GetString(block, "align", "center"));
        return $"<div class=\"container\" style=\"padding:20px 24px;text-align:{align};{styleAttr}\"><a class=\"btn btn-primary\" href=\"{url}\">{label}</a></div>";
    }

    private static string RenderFeatures(BlockNode block, string styleAttr)
    {
        var title = Enc(GetString(block, "title", "Everything you need to launch fast"));
        var items = GetObjectList(block, "items");
        var cards = items.Count > 0
            ? string.Join("", items.Select(item =>
                $"<div class=\"card\"><h3 style=\"font-size:1.2rem;margin-bottom:8px;\">{Enc(item.GetValueOrDefault("title", "Feature"))}</h3><p style=\"opacity:.8;\">{Enc(item.GetValueOrDefault("description", "Feature description."))}</p></div>"))
            : "<div class=\"card\"><h3>Drag &amp; Drop</h3><p>Compose responsive layouts visually.</p></div>";

        return $"""
            <section id="features" style="padding:64px 0;{styleAttr}">
              <div class="container">
                <h2 style="font-size:2rem;font-weight:700;text-align:center;margin-bottom:36px;">{title}</h2>
                <div class="grid">{cards}</div>
              </div>
            </section>
            """;
    }

    private static string RenderCards(BlockNode block, string styleAttr) => RenderFeatures(block, styleAttr);

    private static string RenderPricing(BlockNode block, string styleAttr)
    {
        var title = Enc(GetString(block, "title", "Simple, transparent pricing"));
        var plans = GetObjectList(block, "plans");
        var html = string.Join("", plans.Select(plan =>
            $"""
            <div class="card" style="display:flex;flex-direction:column;gap:12px;">
              <h3 style="font-size:1.25rem;">{Enc(plan.GetValueOrDefault("name", "Pro"))}</h3>
              <div style="font-size:2.25rem;font-weight:800;color:var(--primary);">{Enc(plan.GetValueOrDefault("price", "$29/mo"))}</div>
              <p style="opacity:.8;">{Enc(plan.GetValueOrDefault("description", "Ideal for growing teams."))}</p>
              <a class="btn btn-primary" href="#contact" style="text-align:center;margin-top:auto;">Choose Plan</a>
            </div>
            """));

        return $"""
            <section id="pricing" style="padding:64px 0;{styleAttr}">
              <div class="container">
                <h2 style="font-size:2rem;font-weight:700;text-align:center;margin-bottom:36px;">{title}</h2>
                <div class="grid">{html}</div>
              </div>
            </section>
            """;
    }

    private static string RenderTestimonials(BlockNode block, string styleAttr)
    {
        var title = Enc(GetString(block, "title", "Loved by creators"));
        var quote = Enc(GetString(block, "quote", "We launched our entire marketing site in one afternoon without touching CSS."));
        var author = Enc(GetString(block, "author", "Alex Rivera, Product Lead"));

        return $"""
            <section style="padding:64px 0;{styleAttr}">
              <div class="container">
                <h2 style="font-size:2rem;font-weight:700;text-align:center;margin-bottom:28px;">{title}</h2>
                <blockquote class="card" style="max-width:740px;margin:0 auto;text-align:center;">
                  <p style="font-size:1.25rem;font-style:italic;margin-bottom:16px;">&ldquo;{quote}&rdquo;</p>
                  <footer style="font-weight:600;color:var(--primary);">&mdash; {author}</footer>
                </blockquote>
              </div>
            </section>
            """;
    }

    private static string RenderContactForm(BlockNode block, string styleAttr)
    {
        var title = Enc(GetString(block, "title", "Get in touch"));
        var buttonText = Enc(GetString(block, "buttonText", "Send Message"));

        return $"""
            <section id="contact" style="padding:64px 0;{styleAttr}">
              <div class="container" style="max-width:600px;">
                <div class="card">
                  <h2 style="font-size:1.75rem;margin-bottom:20px;">{title}</h2>
                  <form style="display:grid;gap:14px;">
                    <input type="text" placeholder="Your name" style="padding:12px;border-radius:var(--radius);border:1px solid #cbd5e1;" />
                    <input type="email" placeholder="you@example.com" style="padding:12px;border-radius:var(--radius);border:1px solid #cbd5e1;" />
                    <textarea rows="4" placeholder="Tell us about your project..." style="padding:12px;border-radius:var(--radius);border:1px solid #cbd5e1;"></textarea>
                    <button type="submit" class="btn btn-primary">{buttonText}</button>
                  </form>
                </div>
              </div>
            </section>
            """;
    }

    private static string RenderColumns(BlockNode block, string styleAttr)
    {
        var childrenHtml = string.Join("", block.Children.Select(RenderBlock));
        return $"<section class=\"container\" style=\"padding:24px;{styleAttr}\"><div class=\"grid\">{childrenHtml}</div></section>";
    }

    private static string RenderFooter(BlockNode block, string styleAttr)
    {
        var copyright = Enc(GetString(block, "copyright", "© 2026 Built with SiteForge Website Builder."));
        return $"""
            <footer style="padding:36px 0;border-top:1px solid rgba(15,23,42,0.08);text-align:center;opacity:.75;{styleAttr}">
              <div class="container">{copyright}</div>
            </footer>
            """;
    }

    private static string GetString(BlockNode block, string key, string fallback)
    {
        if (block.Props.TryGetValue(key, out var element) && element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? fallback;
        }

        return fallback;
    }

    private static List<string> GetStringList(BlockNode block, string key, List<string> fallback)
    {
        if (block.Props.TryGetValue(key, out var element) && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString() ?? string.Empty)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();
        }

        return fallback;
    }

    private static List<Dictionary<string, string>> GetObjectList(BlockNode block, string key)
    {
        var result = new List<Dictionary<string, string>>();
        if (!block.Props.TryGetValue(key, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in item.EnumerateObject())
            {
                dict[prop.Name] = prop.Value.ToString();
            }

            result.Add(dict);
        }

        return result;
    }

    private static string BuildInlineStyle(Dictionary<string, string> styles)
    {
        if (styles is null || styles.Count == 0) return string.Empty;
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "backgroundColor", "color", "paddingTop", "paddingBottom", "textAlign"
        };

        var sb = new StringBuilder();
        foreach (var (k, v) in styles)
        {
            if (!allowed.Contains(k) || string.IsNullOrWhiteSpace(v)) continue;
            var cssProp = k switch
            {
                "backgroundColor" => "background-color",
                "paddingTop" => "padding-top",
                "paddingBottom" => "padding-bottom",
                "textAlign" => "text-align",
                _ => k.ToLowerInvariant()
            };
            sb.Append($"{cssProp}:{SafeCss(v)};");
        }

        return sb.ToString();
    }

    private static string Enc(string value) => WebUtility.HtmlEncode(value);

    private static string SafeCss(string value) =>
        value.Replace("<", "").Replace(">", "").Replace("\"", "").Replace(";", "");

    private static string SafeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "#";
        var trimmed = url.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith('#') ||
            trimmed.StartsWith('/'))
        {
            return Enc(trimmed);
        }

        return "#";
    }
}
