using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using DeckZ.Classes;

[assembly: AssemblyVersion("1.0.2.3")]
[assembly: AssemblyFileVersion("1.0.2.3")]
[assembly: AssemblyInformationalVersion("1.0.2.3")]
[assembly: AssemblyCompany("Zhy54")]
[assembly: AssemblyTitle("DeckZ 1.0.2.3")]
[assembly: AssemblyProduct("DeckZ 1.0.2.3")]

internal static class PortableEntry
{
    // Keep the original argument quoting. The executable name may contain spaces.
    private static string Arguments()
    {
        string command = Environment.CommandLine.TrimStart();
        bool quoted = false;
        for (int i = 0; i < command.Length; i++)
        {
            if (command[i] == '"') quoted = !quoted;
            else if (!quoted && (command[i] == ' ' || command[i] == '\t'))
                return command.Substring(i + 1);
        }
        return "";
    }

    // Match ProfileLocation.Resolve before forwarding a conditional request.
    private static string ProfileRoot(string app)
    {
        string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeckZ");
        string binding = Path.Combine(local, "profile-binding.txt");
        if (File.Exists(Path.Combine(app, "deckz-test-profile"))) return Path.Combine(app, "TrialProfile");
        if (!File.Exists(binding)) return local;
        string[] paths = File.ReadAllLines(binding);
        if (paths.Length != 2 || !String.Equals(Path.GetFullPath(paths[0]).TrimEnd('\\'), app, StringComparison.OrdinalIgnoreCase)
            || !Path.IsPathRooted(paths[1]) || !File.Exists(Path.Combine(paths[1], "UserCache", "userSettings.json")))
            throw new IOException("Unavailable DeckZ profile");
        return Path.GetFullPath(paths[1]);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string app = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app");
        string exe = Path.Combine(app, "DeckZ.exe");
        try
        {
            using (var identity = WindowsIdentity.GetCurrent())
                if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return 5;
            if (!File.Exists(exe) || !File.Exists(Path.Combine(app, "DeckZ.dll")) ||
                !File.Exists(Path.Combine(app, "DeckZ.pri"))) return 2;
            if (Array.IndexOf(args, WinXAvailability.ConditionalShow) >= 0)
            {
                if (args.Length != 1) return 2;
                int status = WinXAvailability.Check(ProfileRoot(app));
                if (status != 0) return status;
            }
            if (args.Length > 1 && Array.IndexOf(args, WinXAvailability.Home) >= 0) return 2;
            using (Process.Start(new ProcessStartInfo(exe, Arguments())
            {
                WorkingDirectory = app,
                UseShellExecute = false
            })) { }
            return 0;
        }
        catch (Exception)
        {
            return 1;
        }
    }
}
