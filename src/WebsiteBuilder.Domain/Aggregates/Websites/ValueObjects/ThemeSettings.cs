using System.Text.RegularExpressions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

public sealed partial class ThemeSettings : ValueObject
{
    public string PrimaryColor { get; private set; } = "#2563eb";
    public string SecondaryColor { get; private set; } = "#7c3aed";
    public string BackgroundColor { get; private set; } = "#ffffff";
    public string SurfaceColor { get; private set; } = "#f8fafc";
    public string TextColor { get; private set; } = "#0f172a";
    public string FontFamily { get; private set; } = "Inter, system-ui, sans-serif";
    public int BorderRadiusPx { get; private set; } = 12;

    private ThemeSettings() { }

    private ThemeSettings(
        string primaryColor,
        string secondaryColor,
        string backgroundColor,
        string surfaceColor,
        string textColor,
        string fontFamily,
        int borderRadiusPx)
    {
        PrimaryColor = primaryColor;
        SecondaryColor = secondaryColor;
        BackgroundColor = backgroundColor;
        SurfaceColor = surfaceColor;
        TextColor = textColor;
        FontFamily = fontFamily;
        BorderRadiusPx = borderRadiusPx;
    }

    public static ThemeSettings Default() => new(
        "#2563eb",
        "#7c3aed",
        "#ffffff",
        "#f8fafc",
        "#0f172a",
        "Inter, system-ui, sans-serif",
        12);

    public static ThemeSettings Create(
        string primaryColor,
        string secondaryColor,
        string backgroundColor,
        string surfaceColor,
        string textColor,
        string fontFamily,
        int borderRadiusPx)
    {
        ValidateColor(primaryColor, nameof(primaryColor));
        ValidateColor(secondaryColor, nameof(secondaryColor));
        ValidateColor(backgroundColor, nameof(backgroundColor));
        ValidateColor(surfaceColor, nameof(surfaceColor));
        ValidateColor(textColor, nameof(textColor));

        if (string.IsNullOrWhiteSpace(fontFamily) || fontFamily.Length > 120)
        {
            throw new DomainException("Font family must be between 1 and 120 characters.", "INVALID_THEME");
        }

        if (borderRadiusPx is < 0 or > 48)
        {
            throw new DomainException("Border radius must be between 0 and 48 pixels.", "INVALID_THEME");
        }

        return new ThemeSettings(
            primaryColor.Trim(),
            secondaryColor.Trim(),
            backgroundColor.Trim(),
            surfaceColor.Trim(),
            textColor.Trim(),
            fontFamily.Trim(),
            borderRadiusPx);
    }

    private static void ValidateColor(string color, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(color) || !HexColorRegex().IsMatch(color.Trim()))
        {
            throw new DomainException($"'{fieldName}' must be a valid hex color (e.g. #2563eb).", "INVALID_COLOR");
        }
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return PrimaryColor;
        yield return SecondaryColor;
        yield return BackgroundColor;
        yield return SurfaceColor;
        yield return TextColor;
        yield return FontFamily;
        yield return BorderRadiusPx;
    }

    [GeneratedRegex(@"^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$", RegexOptions.Compiled)]
    private static partial Regex HexColorRegex();
}
