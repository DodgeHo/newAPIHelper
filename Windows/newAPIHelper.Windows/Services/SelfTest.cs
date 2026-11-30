using NewAPIHelper.Windows.Models;

namespace NewAPIHelper.Windows.Services;

internal static class SelfTest
{
    public static int Run()
    {
        const string sample = """
        {
          "success": true,
          "data": {
            "group": "pro",
            "quota": 1500000,
            "used_quota": 500000
          }
        }
        """;

        try
        {
            var snapshot = QuotaClient.ParseResponse(sample, 500000m, "$");
            Assert(snapshot.PlanName == "pro", "plan name");
            Assert(snapshot.Remaining == 3m, "remaining quota");
            Assert(snapshot.Used == 1m, "used quota");
            Assert(snapshot.Total == 4m, "total quota");
            Assert(QuotaClient.BuildEndpoint("https://example.com/").AbsoluteUri == "https://example.com/api/user/self", "endpoint");

            var defaults = new AppConfig();
            Assert(defaults.DisplayName == "newAPI", "default display name");
            Assert(defaults.LowBalanceThreshold == 10m, "default low threshold");
            Assert(defaults.MediumBalanceThreshold == 50m, "default medium threshold");
            Assert(!defaults.FloatingShowUsageLine, "usage line hidden by default");
            Assert(UiPalette.ForRemaining(9.99m, 10m, 50m) == UiPalette.Critical, "critical threshold color");
            Assert(UiPalette.ForRemaining(10m, 10m, 50m) == UiPalette.Warning, "low threshold boundary color");
            Assert(UiPalette.ForRemaining(30m, 10m, 50m) == UiPalette.Warning, "medium range color");
            Assert(UiPalette.ForRemaining(50m, 10m, 50m) == UiPalette.Warning, "medium threshold boundary color");
            Assert(UiPalette.ForRemaining(50.01m, 10m, 50m) == UiPalette.Success, "healthy threshold color");
            var swapped = new AppConfig { LowBalanceThreshold = 80m, MediumBalanceThreshold = 20m };
            ConfigStore.Normalize(swapped);
            Assert(swapped.LowBalanceThreshold == 20m && swapped.MediumBalanceThreshold == 80m, "threshold ordering");
            var oldConfig = System.Text.Json.JsonSerializer.Deserialize<AppConfig>("{\"DisplayName\":\"old\"}")!;
            Assert(oldConfig.LowBalanceThreshold == 10m && oldConfig.MediumBalanceThreshold == 50m, "legacy config defaults");
            Assert(defaults.FloatingThemePreset == FloatingThemes.DefaultId, "default floating theme");
            Assert(FloatingThemes.Presets.Count >= 5, "floating theme preset count");
            Assert(
                FloatingThemes.NormalizeHex("45d2c4", "#000000") == "#45D2C4",
                "floating color normalization");
            Assert(
                FloatingThemes.ResolvePresetId(
                    FloatingThemes.DefaultBackgroundColor,
                    FloatingThemes.DefaultPrimaryTextColor,
                    FloatingThemes.DefaultAccentColor,
                    FloatingThemes.DefaultSecondaryTextColor) == FloatingThemes.DefaultId,
                "floating preset detection");
            Console.WriteLine("Windows self-test passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Windows self-test failed: {exception.Message}");
            return 1;
        }
    }

    private static void Assert(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException($"Assertion failed: {name}");
    }
}
