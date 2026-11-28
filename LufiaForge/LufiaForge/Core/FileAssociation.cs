using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LufiaForge.Core;

// .lfproj files open in lufia forge on a double click. written for this windows user only (HKCU), no admin needed.
// the installer's hooks add it and take it off again, and every start of an installed copy puts it back if it's
// missing or points at an exe that isn't there any more
public static class FileAssociation
{
    private const string ProgId = "LufiaForge.Project";
    // where under HKCU the keys go (tests point it at a key of their own)
    public static string ClassesKey { get; set; } = @"Software\Classes";

    private static string OpenCommand(string exe) => $"\"{exe}\" \"%1\"";

    // the exe that's running now (for an installed copy that's ...\LufiaForge\current\LufiaForge.exe, it stays put across updates)
    public static string? RunningExe => Environment.ProcessPath;

    // true if double clicking a project starts this exe
    public static bool PointsAt(string exe)
    {
        using var command = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{ProgId}\shell\open\command");
        using var extension = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{LufiaProject.Extension}");
        return command?.GetValue("") as string == OpenCommand(exe) && extension?.GetValue("") as string == ProgId;
    }

    // the exe the association starts now, or null if there's none
    public static string? CurrentExe()
    {
        using var command = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{ProgId}\shell\open\command");
        if (command?.GetValue("") is not string text || !text.StartsWith('"')) return null;
        int end = text.IndexOf('"', 1);
        return end > 1 ? text[1..end] : null;
    }

    public static void Register(string exe)
    {
        using (var extension = Registry.CurrentUser.CreateSubKey($@"{ClassesKey}\{LufiaProject.Extension}"))
        {
            extension.SetValue("", ProgId);
            using var openWith = extension.CreateSubKey("OpenWithProgids");
            openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
        using (var progId = Registry.CurrentUser.CreateSubKey($@"{ClassesKey}\{ProgId}"))
        {
            progId.SetValue("", "Lufia Forge project");
            using (var icon = progId.CreateSubKey("DefaultIcon")) icon.SetValue("", $"\"{exe}\",0");
            using var command = progId.CreateSubKey(@"shell\open\command");
            command.SetValue("", OpenCommand(exe));
        }
        TellExplorer();
    }

    public static void Unregister()
    {
        Registry.CurrentUser.DeleteSubKeyTree($@"{ClassesKey}\{ProgId}", false);
        using (var extension = Registry.CurrentUser.OpenSubKey($@"{ClassesKey}\{LufiaProject.Extension}", true))
        {
            if (extension?.GetValue("") as string == ProgId) extension.DeleteValue("", false);
            using var openWith = extension?.OpenSubKey("OpenWithProgids", true);
            openWith?.DeleteValue(ProgId, false);
        }
        TellExplorer();
    }

    // true for a copy the installer put there (velopack keeps Update.exe one folder up from current\)
    public static bool IsInstalled(string exe) =>
        Path.GetDirectoryName(Path.GetDirectoryName(exe)) is { } root && File.Exists(Path.Combine(root, "Update.exe"));

    // on every start of an installed copy: put it back if there's none or the exe it starts is gone. a build run from
    // the repo never registers itself
    public static void Repair()
    {
        try
        {
            if (RunningExe is not { } exe || !IsInstalled(exe) || PointsAt(exe)) return;
            if (CurrentExe() is { } other && File.Exists(other)) return;
            Register(exe);
        }
        catch (Exception) { }   // no registry access: double clicking just won't work, the app still does
    }

    // the project to open from the command line (a double clicked file), or null
    public static string? ProjectFromArgs(IEnumerable<string> args) =>
        args.FirstOrDefault(a => a.EndsWith(LufiaProject.Extension, StringComparison.OrdinalIgnoreCase) && File.Exists(a)) is { } path ? Path.GetFullPath(path) : null;

    // explorer reads the new icon and open command right away
    private static void TellExplorer()
    {
        try { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch (Exception) { }
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
