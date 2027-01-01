using System.Reflection;
using System.Text.RegularExpressions;
using WuberHelper.Core;

namespace WuberHelper;

internal static class Program
{
    internal const string OwnLock = @"Local\SoulcabHelper_SingleInstance";
    /// <summary>The lock the original Wuber Helper takes when it starts.</summary>
    internal const string OriginalHelperLock = @"Local\WuberHelper_SingleInstance";
    internal const string OriginalHelperRunsText =
        "The original Wuber Helper is running, and only one of the two can run at a time.\n\n" +
        "Quit it from its icon near the clock, and turn off its \"Start with Windows\". Then open Soulcab Helper again.";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0 && string.Equals(args[0], "--version", StringComparison.Ordinal))
        {
            Console.WriteLine(GetDisplayVersion());
            return 0;
        }

        // Before the single-instance check: the picture can be made while the Helper runs.
        if (args.Length > 0 && string.Equals(args[0], ScreenshotMode.Flag, StringComparison.Ordinal))
        {
            return ScreenshotMode.Run(args);
        }

        if (args.Length >= 2 && string.Equals(args[0], "--self-check-folder", StringComparison.Ordinal))
        {
            return RunSelfCheckFolder(args[1]);
        }

        using var singleInstance = new Mutex(true, OwnLock, out bool first);
        if (!first) return 0;
        // Both Helpers write the same data file for the game. Holding the original's lock keeps it from starting beside this one.
        using var originalHelper = new Mutex(true, OriginalHelperLock, out bool alone);
        if (!alone)
        {
            ApplicationConfiguration.Initialize();
            MessageBox.Show(OriginalHelperRunsText, "Soulcab Helper", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => LogUnhandledError("UI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LogUnhandledError("Domain", e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString() ?? "Unknown error"));
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
        return 0;
    }

    internal static int RunSelfCheckFolder(string folder)
    {
        GameInstallInfo info = GameFolders.Find(folder);
        if (!info.Found || string.IsNullOrWhiteSpace(info.ClientFolder))
        {
            Console.Error.WriteLine(info.Error ?? "Game folder not found.");
            return 1;
        }

        int parsedSnapshots = 0;
        foreach (string saved in info.SavedFiles)
        {
            if (SavedFileReader.ReadFile(saved).Success)
                parsedSnapshots++;
        }

        var sampleList = new RealmList(
            1,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            "EU-PvE",
            "H",
            [new ListEntry("Selfcheck", "driver", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 1411)]);
        var lists = new Dictionary<(string Realm, string Faction), RealmList>
        {
            [("EU-PvE", "H")] = sampleList
        };
        DataFileWriter.Write(info.ClientFolder, info.InterfaceVersion, lists, [("EU-PvE", "H")], helperVersion: GetDisplayVersion());
        string dataPath = Path.Combine(info.ClientFolder, "Interface", "AddOns", "WuberHelper", "Data.lua");
        Console.WriteLine($"Wrote {dataPath} (snapshots read: {parsedSnapshots})");
        return 0;
    }

    internal static string GetDisplayVersion()
    {
        Assembly asm = typeof(Program).Assembly;
        string? info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            int plus = info.IndexOf('+');
            return plus >= 0 ? info[..plus] : info;
        }
        return asm.GetName().Version?.ToString(3) ?? string.Empty;
    }

    /// <summary>The error log is kept under this size: past it, it becomes error.old.log (one old copy) and a new one starts.</summary>
    internal const long ErrorLogMaxBytes = 1024 * 1024;

    private static readonly object ErrorLogGate = new();
    private static readonly Regex WindowsUserPathPattern = new(@"[A-Za-z]:[/\\]Users[/\\][^/\\\s""':;,\)\]]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex WtfAccountSegmentPattern = new(@"(WTF[/\\]Account[/\\])([^/\\\s""':;,\)\]]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string RedactErrorText(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        string result = ReplacePath(text, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "<localappdata>");
        result = ReplacePath(result, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<user>");
        result = WindowsUserPathPattern.Replace(result, "<user>");
        result = WtfAccountSegmentPattern.Replace(result, "$1<account>");
        return result;
    }

    private static string ReplacePath(string text, string folder, string placeholder)
    {
        if (string.IsNullOrEmpty(folder)) return text;
        string result = text.Replace(folder, placeholder, StringComparison.OrdinalIgnoreCase);
        string slashFolder = folder.Replace('\\', '/');
        if (!string.Equals(slashFolder, folder, StringComparison.Ordinal))
            result = result.Replace(slashFolder, placeholder, StringComparison.OrdinalIgnoreCase);
        return result;
    }

    internal static void LogUnhandledError(string source, Exception ex, string? logPath = null)
    {
        try
        {
            string path = string.IsNullOrWhiteSpace(logPath)
                ? Path.Combine(HelperSettings.DataFolder, "error.log")
                : logPath;
            string line = $"[{DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ssZ}] [{source}] {RedactErrorText(ex.ToString())}{Environment.NewLine}";
            lock (ErrorLogGate)
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var existing = new FileInfo(path);
                if (existing.Exists && existing.Length >= ErrorLogMaxBytes)
                    File.Move(path, Path.ChangeExtension(path, ".old.log"), overwrite: true);
                File.AppendAllText(path, line);
            }
        }
        catch
        {
        }
    }
}
