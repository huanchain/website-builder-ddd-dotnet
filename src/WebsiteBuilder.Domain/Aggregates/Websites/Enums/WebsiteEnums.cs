namespace WebsiteBuilder.Domain.Aggregates.Websites.Enums;

public enum WebsiteStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}

public static class BlockTypes
{
    public const string Navbar = "navbar";
    public const string Hero = "hero";
    public const string Heading = "heading";
    public const string Text = "text";
    public const string Image = "image";
    public const string Button = "button";
    public const string Features = "features";
    public const string Cards = "cards";
    public const string Pricing = "pricing";
    public const string Testimonials = "testimonials";
    public const string ContactForm = "contact-form";
    public const string Columns = "columns";
    public const string Divider = "divider";
    public const string Footer = "footer";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Navbar, Hero, Heading, Text, Image, Button, Features,
        Cards, Pricing, Testimonials, ContactForm, Columns, Divider, Footer
    };
}
