using System.Text.Json.Serialization;

namespace NewAPIHelper.Windows.Models;

internal sealed class AppConfig
{
    public string DisplayName { get; set; } = "newAPI";
    public string BaseUrl { get; set; } = "https://ai.composiastack.com";
    public string UserId { get; set; } = "47";
    public int TimeoutSeconds { get; set; } = 10;
    public int RefreshIntervalMinutes { get; set; } = 10;
    public decimal QuotaDivisor { get; set; } = 500000m;
    public string Unit { get; set; } = "$";
    public decimal LowBalanceThreshold { get; set; } = 10m;
    public decimal MediumBalanceThreshold { get; set; } = 50m;
    public bool LaunchAtStartup { get; set; }
    public bool StartMinimized { get; set; }
    public bool ShowFloatingWindow { get; set; } = true;

    // Kept for migration from the first Windows build.
    public int FloatingWindowOpacityPercent { get; set; } = 88;
    public int FloatingBackgroundOpacityPercent { get; set; }
    public int FloatingTextOpacityPercent { get; set; } = 100;
    public bool FloatingShowUsageLine { get; set; }
    public bool FloatingShowPercentageGauge { get; set; } = true;
    public string FloatingThemePreset { get; set; } = FloatingThemes.DefaultId;
    public string FloatingBackgroundColor { get; set; } = FloatingThemes.DefaultBackgroundColor;
    public string FloatingPrimaryTextColor { get; set; } = FloatingThemes.DefaultPrimaryTextColor;
    public string FloatingAccentColor { get; set; } = FloatingThemes.DefaultAccentColor;
    public string FloatingSecondaryTextColor { get; set; } = FloatingThemes.DefaultSecondaryTextColor;
    public int? FloatingWindowX { get; set; }
    public int? FloatingWindowY { get; set; }

    [JsonIgnore]
    public string AccessToken { get; set; } = string.Empty;
}
