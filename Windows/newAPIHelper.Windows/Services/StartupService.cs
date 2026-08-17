using Microsoft.Win32;

namespace NewAPIHelper.Windows.Services;

internal static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "newAPIHelper";
    private const string LegacyValueName = "CodexHelper";

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, true)
            ?? throw new InvalidOperationException("无法打开 Windows 开机启动注册表项。");

        key.DeleteValue(LegacyValueName, false);
        if (!enabled)
        {
            key.DeleteValue(ValueName, false);
            return;
        }

        var processPath = Environment.ProcessPath ?? string.Empty;
        var assemblyPath = Environment.GetCommandLineArgs()[0];
        var command = Path.GetFileName(processPath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase)
            ? $"\"{processPath}\" \"{assemblyPath}\""
            : $"\"{processPath}\"";
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }
}
