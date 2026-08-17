using System.Drawing;
using System.Globalization;

namespace NewAPIHelper.Windows.Models;

internal sealed record FloatingTheme(
    string Id,
    string Name,
    string BackgroundColor,
    string PrimaryTextColor,
    string AccentColor,
    string SecondaryTextColor);

internal static class FloatingThemes
{
    public const string CustomId = "custom";
    public const string DefaultId = "midnight-mint";
    public const string DefaultBackgroundColor = "#181B1F";
    public const string DefaultPrimaryTextColor = "#F7F9FA";
    public const string DefaultAccentColor = "#45D2C4";
    public const string DefaultSecondaryTextColor = "#8B969E";

    public static IReadOnlyList<FloatingTheme> Presets { get; } =
    [
        new(
            DefaultId,
            "深夜薄荷",
            DefaultBackgroundColor,
            DefaultPrimaryTextColor,
            DefaultAccentColor,
            DefaultSecondaryTextColor),
        new(
            "frost-blue",
            "霜白海蓝",
            "#F4F7F9",
            "#17212B",
            "#2478D4",
            "#687681"),
        new(
            "obsidian-gold",
            "曜石金",
            "#111316",
            "#FFF8E8",
            "#E5B84B",
            "#AAA18D"),
        new(
            "deep-sea-coral",
            "深海珊瑚",
            "#13242B",
            "#F5FBFC",
            "#FF786C",
            "#9BB1B8"),
        new(
            "graphite-lime",
            "石墨青柠",
            "#1B1C22",
            "#FAFAFC",
            "#A8D84E",
            "#A5A7B2")
    ];

    public static FloatingTheme Default => Presets[0];

    public static FloatingTheme Custom { get; } = new(
        CustomId,
        "自定义",
        DefaultBackgroundColor,
        DefaultPrimaryTextColor,
        DefaultAccentColor,
        DefaultSecondaryTextColor);

    public static IReadOnlyList<FloatingTheme> Choices { get; } = [.. Presets, Custom];

    public static FloatingTheme? Find(string? id)
    {
        return Presets.FirstOrDefault(theme => string.Equals(theme.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public static string ResolvePresetId(
        string backgroundColor,
        string primaryTextColor,
        string accentColor,
        string secondaryTextColor)
    {
        var matching = Presets.FirstOrDefault(theme =>
            ColorsEqual(theme.BackgroundColor, backgroundColor) &&
            ColorsEqual(theme.PrimaryTextColor, primaryTextColor) &&
            ColorsEqual(theme.AccentColor, accentColor) &&
            ColorsEqual(theme.SecondaryTextColor, secondaryTextColor));

        return matching?.Id ?? CustomId;
    }

    public static string NormalizeHex(string? value, string fallback)
    {
        if (TryParseColor(value, out var color)) return ToHex(color);
        if (TryParseColor(fallback, out color)) return ToHex(color);
        return "#000000";
    }

    public static Color ParseColor(string? value, string fallback)
    {
        if (TryParseColor(value, out var color)) return color;
        return TryParseColor(fallback, out color) ? color : Color.Black;
    }

    public static string ToHex(Color color)
    {
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private static bool ColorsEqual(string left, string right)
    {
        return string.Equals(
            NormalizeHex(left, "#000000"),
            NormalizeHex(right, "#000000"),
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseColor(string? value, out Color color)
    {
        color = Color.Empty;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var hex = value.Trim().TrimStart('#');
        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            return false;
        }

        color = Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        return true;
    }
}
