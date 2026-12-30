using System.Diagnostics;
using System.IO.Compression;

namespace AmazTool;

internal class UpgradeApp
{
    public static void Upgrade(string fileName)
    {
        Console.WriteLine($"{Resx.Resource.StartUnzipping}\n{fileName}");

        Utils.Waiting(5);

        if (!File.Exists(fileName))
        {
            Console.WriteLine(Resx.Resource.UpgradeFileNotFound);
            return;
        }

        Console.WriteLine(Resx.Resource.TryTerminateProcess);
        try
        {
            var existing = Process.GetProcessesByName(Utils.V2rayN);
            foreach (var pp in existing)
            {
                var path = pp.MainModule?.FileName ?? "";
                if (path.Equals(Utils.GetPath("v2rayN.exe"), StringComparison.OrdinalIgnoreCase))
                {
                    pp?.Kill();
                    pp?.WaitForExit(1000);
                }
            }
        }
        catch (Exception ex)
        {
            // Access may be denied without admin right. The user may not be an administrator.
            Console.WriteLine(Resx.Resource.FailedTerminateProcess + ex.StackTrace);
        }

        Console.WriteLine(Resx.Resource.StartUnzipping);
        try
        {
            InstallPackage(fileName, Utils.StartupPath());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"{Resx.Resource.FailedUpgrade} {ex.Message}");
            Environment.ExitCode = 1;
            return;
        }
        Console.WriteLine(Resx.Resource.Restartv2rayN);
        Utils.StartV2RayN();
    }

    internal static void InstallPackage(string zip, string root)
    {
        var staging = Path.Combine(root, ".update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var files = new List<(string Source, string Target)>();
            using var archive = ZipFile.OpenRead(zip);
            var required = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "v2rayN.exe", "v2rayN.dll", "ServiceLib.dll", "AmazTool.exe" };
            foreach (var entry in archive.Entries)
            {
                if (entry.Name.Length == 0) continue;
                var parts = entry.FullName.Split('/');
                if (parts.Length < 2 || parts[0] != "v2rayN-windows-64" ||
                    parts.Any(p => p.Length == 0 || p.TrimEnd(' ', '.') != p || p.Contains('\\') || p.Contains(':')))
                    throw new InvalidDataException(entry.FullName);
                if (new[] { "guiConfigs", "binConfigs", "guiLogs", "guiTemps", "guiBackups", "guiFonts" }
                    .Contains(parts[1], StringComparer.OrdinalIgnoreCase)) continue;
                var relative = Path.Combine(parts[1..]);
                var target = Path.GetFullPath(Path.Combine(root, relative));
                if (!Utils.IsPathUnderDirectory(root, target)) throw new InvalidDataException(relative);
                var path = root;
                foreach (var part in parts.Skip(1))
                {
                    path = Path.Combine(path, part);
                    if ((Directory.Exists(path) || File.Exists(path)) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                        throw new InvalidDataException(relative);
                }
                if (parts[1].Equals("bin", StringComparison.OrdinalIgnoreCase) && File.Exists(target)) continue;
                if (entry.Length == 0) continue;
                var temp = Path.Combine(staging, Guid.NewGuid().ToString("N"));
                entry.ExtractToFile(temp);
                if (new FileInfo(temp).Length != entry.Length) throw new InvalidDataException(relative);
                required.Remove(relative);
                files.Add((temp, target));
            }
            if (required.Count != 0) throw new InvalidDataException(string.Join(", ", required));
            ServiceLib.Services.FileBatch.Install(files.OrderBy(x => x.Target.Equals(Utils.GetExePath(), StringComparison.OrdinalIgnoreCase)));
        }
        finally
        {
            try { Directory.Delete(staging, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
