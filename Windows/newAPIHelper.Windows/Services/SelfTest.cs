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
            Assert(snapshot.UsedPercent == 25, "used percent");
            Assert(QuotaClient.BuildEndpoint("https://example.com/").AbsoluteUri == "https://example.com/api/user/self", "endpoint");

            var defaults = new AppConfig();
            Assert(defaults.DisplayName == "newAPI", "default display name");
            Assert(defaults.FloatingShowPercentageGauge, "percentage gauge default");
            Assert(!defaults.FloatingShowUsageLine, "usage line hidden by default");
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
