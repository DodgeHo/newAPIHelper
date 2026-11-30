using System.Runtime.InteropServices;
using NewAPIHelper.Windows.Services;

namespace NewAPIHelper.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            return SelfTest.Run();
        }

        using var singleInstance = new Mutex(
            initiallyOwned: true,
            name: "Global\\newAPIHelper.Windows.SingleInstance",
            createdNew: out var createdNew);
        if (!createdNew)
        {
            ActivateExistingWindow();
            return 0;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }

    private static void ActivateExistingWindow()
    {
        var window = NativeMethods.FindWindow(null, "newAPIHelper");
        if (window == IntPtr.Zero) return;

        if (NativeMethods.IsIconic(window))
        {
            NativeMethods.ShowWindow(window, NativeMethods.SwRestore);
        }

        NativeMethods.ShowWindow(window, NativeMethods.SwShow);
        NativeMethods.SetForegroundWindow(window);
    }

    private static class NativeMethods
    {
        public const int SwShow = 5;
        public const int SwRestore = 9;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindWindow(string? className, string? windowName);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr windowHandle, int command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr windowHandle);
    }
}
