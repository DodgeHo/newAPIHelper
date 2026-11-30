using System.Text.Json;
using NewAPIHelper.Windows.Models;

namespace NewAPIHelper.Windows.Services;

internal sealed class ConfigStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string ConfigDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "newAPIHelper",
        "Windows");

    private string LegacyConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodexHelper",
        "Windows",
        "config.json");

    public string ConfigPath => Path.Combine(ConfigDirectory, "config.json");

    public AppConfig Load()
    {
        AppConfig config;
        try
        {
            var sourcePath = File.Exists(ConfigPath) ? ConfigPath : LegacyConfigPath;
            config = File.Exists(sourcePath)
                ? JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(sourcePath), SerializerOptions) ?? new AppConfig()
                : new AppConfig();
        }
        catch
        {
            config = new AppConfig();
        }

        config.AccessToken = CredentialStore.ReadToken();
        Normalize(config);
        return config;
    }

    public void Save(AppConfig config)
    {
        Normalize(config);
        Directory.CreateDirectory(ConfigDirectory);

        var temporaryPath = ConfigPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(config, SerializerOptions));
        File.Move(temporaryPath, ConfigPath, true);
        CredentialStore.WriteToken(config.AccessToken);
    }

    internal static void Normalize(AppConfig config)
    {
        config.DisplayName = string.IsNullOrWhiteSpace(config.DisplayName) ? "newAPI" : config.DisplayName.Trim();
        config.BaseUrl = config.BaseUrl.Trim().TrimEnd('/');
        config.UserId = config.UserId.Trim();
        config.Unit = string.IsNullOrWhiteSpace(config.Unit) ? "$" : config.Unit.Trim();
        config.TimeoutSeconds = Math.Clamp(config.TimeoutSeconds, 1, 120);
        config.RefreshIntervalMinutes = Math.Clamp(config.RefreshIntervalMinutes, 0, 1440);
        config.LowBalanceThreshold = Math.Max(0m, config.LowBalanceThreshold);
        config.MediumBalanceThreshold = Math.Max(0m, config.MediumBalanceThreshold);
        if (config.LowBalanceThreshold > config.MediumBalanceThreshold)
        {
            (config.LowBalanceThreshold, config.MediumBalanceThreshold) =
                (config.MediumBalanceThreshold, config.LowBalanceThreshold);
        }

        if (config.FloatingBackgroundOpacityPercent <= 0)
        {
            config.FloatingBackgroundOpacityPercent = config.FloatingWindowOpacityPercent;
        }
        config.FloatingBackgroundOpacityPercent = Math.Clamp(config.FloatingBackgroundOpacityPercent, 35, 100);
        config.FloatingTextOpacityPercent = Math.Clamp(config.FloatingTextOpacityPercent, 50, 100);
        config.FloatingWindowOpacityPercent = config.FloatingBackgroundOpacityPercent;

        config.FloatingBackgroundColor = FloatingThemes.NormalizeHex(
            config.FloatingBackgroundColor,
            FloatingThemes.DefaultBackgroundColor);
        config.FloatingPrimaryTextColor = FloatingThemes.NormalizeHex(
            config.FloatingPrimaryTextColor,
            FloatingThemes.DefaultPrimaryTextColor);
        config.FloatingAccentColor = FloatingThemes.NormalizeHex(
            config.FloatingAccentColor,
            FloatingThemes.DefaultAccentColor);
        config.FloatingSecondaryTextColor = FloatingThemes.NormalizeHex(
            config.FloatingSecondaryTextColor,
            FloatingThemes.DefaultSecondaryTextColor);
        config.FloatingThemePreset = FloatingThemes.ResolvePresetId(
            config.FloatingBackgroundColor,
            config.FloatingPrimaryTextColor,
            config.FloatingAccentColor,
            config.FloatingSecondaryTextColor);

        if (config.QuotaDivisor <= 0) config.QuotaDivisor = 500000m;
    }
}
