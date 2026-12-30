using System.Security.Cryptography;

namespace ServiceLib.Services;

// All files are staged first. Move originals aside on the same volume and
// retain any backups that cannot be restored (for example, after an ACL change).
public static class FileBatch
{
    private static byte[] Digest(string p)
    {
        using var input = File.OpenRead(p);
        return SHA256.HashData(input);
    }

    public static bool Install(IEnumerable<(string Source, string Target)> files)
    {
        var plan = new List<(string Source, string Target, byte[] Hash)>();
        var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (src, dest) in files)
        {
            if (!destinations.Add(Path.GetFullPath(dest)) || new FileInfo(src).Length == 0)
                throw new InvalidDataException(Path.GetFileName(dest));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            var hash = Digest(src);
            if (File.Exists(dest) && Digest(dest).SequenceEqual(hash)) continue;
            plan.Add((src, dest, hash));
        }
        var applied = new Stack<(string Target, string? Backup, string Source)>();
        try
        {
            foreach (var (src, dest, hash) in plan)
            {
                string? backup = null;
                if (File.Exists(dest))
                {
                    backup = dest + "." + Guid.NewGuid().ToString("N") + ".old";
                    File.Move(dest, backup);
                }
                applied.Push((dest, backup, src));
                File.Move(src, dest);
                if (!Digest(dest).SequenceEqual(hash)) throw new IOException(Path.GetFileName(dest));
            }
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            foreach (var (dest, backup, src) in applied)
            {
                try
                {
                    if (!File.Exists(src) && File.Exists(dest)) File.Move(dest, src);
                    if (backup != null) File.Move(backup, dest);
                }
                catch (Exception ex) { errors.Add(ex); }
            }
            if (errors.Count > 1) throw new AggregateException(errors);
            throw;
        }
        foreach (var (_, backup, _) in applied)
            if (backup != null)
                try { File.Delete(backup); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return plan.Count > 0;
    }
}
