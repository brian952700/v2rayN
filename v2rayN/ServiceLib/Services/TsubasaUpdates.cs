using System.IO.Compression;
using System.Security.Cryptography;

namespace ServiceLib.Services;

public static class TsubasaUpdates
{
    private const string Upstream = "AFK-in-RL/yamabiko";
    private const string AppZip = "v2rayN-windows-64.zip";
    private static string Installed => Utils.GetBinPath("yamabiko.exe", "yamabiko");

    public static (Version Release, int Wire) Parse(string output)
    {
        var m = Regex.Match(output, @"^yamabiko (\d+\.\d+) \(wire protocol (\d+);[^\r\n]*windows/amd64\b");
        if (!m.Success) throw new InvalidDataException("无法识别 Yamabiko 的版本、架构或线协议，已保留原文件。");
        return (Version.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
    }

    public static bool Compatible((Version Release, int Wire) current, (Version Release, int Wire) next) =>
        current.Wire == next.Wire && current.Release.Major / 10 == next.Release.Major / 10 && next.Release > current.Release;

    private static async Task<(Version Release, int Wire)> ReadVersion(string exe, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        return Parse(await Utils.GetCliWrapOutput(exe, "-version", timeout.Token) ?? "");
    }

    private static HttpClient Client(DownloadService service)
    {
        var client = new HttpClient(service.Handler, false) { Timeout = TimeSpan.FromMinutes(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("v2rayN-Tsubasa/1.0");
        return client;
    }

    private static async Task Download(HttpClient client, JsonElement release, string repo, string name, string path, CancellationToken ct)
    {
        var asset = release.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        var expected = asset.GetProperty("digest").GetString();
        var tag = release.GetProperty("tag_name").GetString();
        var url = $"https://github.com/{repo}/releases/download/{tag}/{name}";
        if (asset.GetProperty("browser_download_url").GetString() != url || expected == null ||
            !Regex.IsMatch(expected, "^sha256:[a-fA-F0-9]{64}$")) throw new InvalidDataException("更新来源或 SHA-256 不可用。");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromMinutes(12));
        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        response.EnsureSuccessStatusCode();
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        await response.Content.CopyToAsync(file, deadline.Token);
        file.Position = 0;
        var digest = Convert.ToHexString(await SHA256.HashDataAsync(file, deadline.Token));
        if (!expected[7..].Equals(digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("SHA-256 校验失败，未安装。");
    }

    public static async Task<string> DownloadApp(DownloadService service, string tag, CancellationToken ct)
    {
        if (!Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+$")) throw new InvalidDataException("无效的发布标签。");
        var repo = Global.CoreUrls[ECoreType.v2rayN];
        using var client = Client(service);
        using var release = JsonDocument.Parse(await client.GetStringAsync($"https://api.github.com/repos/{repo}/releases/tags/{tag}", ct));
        var path = Utils.GetTempPath(Utils.GetGuid() + ".zip");
        try
        {
            if (release.RootElement.GetProperty("tag_name").GetString() != tag) throw new InvalidDataException(tag);
            await Download(client, release.RootElement, repo, AppZip, path, ct);
            using var zip = ZipFile.OpenRead(path);
            foreach (var e in zip.Entries)
            {
                var parts = e.FullName.Split('/');
                if (parts.Length < 2 || parts[0] != "v2rayN-windows-64" || parts.Any(x => x is ".." or ".")
                    || e.FullName.Contains('\\') || e.FullName.Contains(':')
                    || Regex.IsMatch(parts[1], @"^(guiConfigs|binConfigs|guiLogs)$", RegexOptions.IgnoreCase))
                    throw new InvalidDataException("更新包目录不符合要求。");
            }
            foreach (var f in new[] { "v2rayN.exe", "ServiceLib.dll", "AmazTool.exe" })
                if (zip.GetEntry("v2rayN-windows-64/" + f) is not { Length: > 0 }) throw new InvalidDataException(f);
            return path;
        }
        catch { File.Delete(path); throw; }
    }

    public static async Task<UpdateResult> Check(DownloadService service, bool stage, CancellationToken ct)
    {
        var current = await ReadVersion(Installed, ct);
        using var client = Client(service);
        using var releases = JsonDocument.Parse(await client.GetStringAsync($"https://api.github.com/repos/{Upstream}/releases?per_page=30", ct));
        var best = current.Release;
        JsonElement selected = default;
        bool skipped = false;
        foreach (var r in releases.RootElement.EnumerateArray())
        {
            if (r.GetProperty("draft").GetBoolean() || r.GetProperty("prerelease").GetBoolean()) continue;
            var tag = r.GetProperty("tag_name").GetString() ?? "";
            if (!Regex.IsMatch(tag, @"^v\d+\.\d+$") || !Version.TryParse(tag[1..], out var v) || v <= best) continue;
            if (v.Major / 10 != current.Release.Major / 10) { skipped = true; continue; }
            if (!r.GetProperty("assets").EnumerateArray().Any(a => a.GetProperty("name").GetString() == $"yamabiko-{tag[1..]}-windows-amd64.zip")) continue;
            best = v;
            selected = r;
        }
        var status = $"{current.Release.Major}.{current.Release.Minor:D2} · 协议 {current.Wire}";
        if (best == current.Release) return new(false, status + (skipped ? " · 已跳过跨代更新" : " · 未找到新版"));
        // Keep leading zeros from the exact release tag for both the asset and the UI.
        var releaseText = selected.GetProperty("tag_name").GetString()![1..];
        if (!stage) return new UpdateResult(true, new SemanticVersion(releaseText))
            { Msg = $"{status} → {releaseText} · " + R3Text.Pick("安装前验证协议","Protocol check before install") };
        var name = $"yamabiko-{releaseText}-windows-amd64.zip";
        var path = Utils.GetTempPath(Utils.GetGuid() + ".zip");
        var candidate = Installed + "." + Guid.NewGuid().ToString("N") + ".exe";
        try
        {
            await Download(client, selected, Upstream, name, path, ct);
            using var zip = ZipFile.OpenRead(path);
            var entry = zip.Entries.Single(e => e.Name == "yamabiko.exe");
            if (entry.Length is <= 0 or > 256 * 1024 * 1024) throw new InvalidDataException(name);
            entry.ExtractToFile(candidate);
            var next = await ReadVersion(candidate, ct);
            if (next.Release != best || !Compatible(current, next)) throw new InvalidDataException("线协议或版本不匹配，已保留原内核。");
            return new UpdateResult(true, $"{status} → {releaseText}") { Url = candidate };
        }
        catch { File.Delete(candidate); throw; }
        finally { File.Delete(path); }
    }

    public static async Task Install(string candidate)
    {
        var exe = Installed;
        if (!Regex.IsMatch(candidate, "^" + Regex.Escape(exe) + @"\.[a-f0-9]{32}\.exe$")) throw new InvalidDataException();
        try
        {
            if (!Compatible(await ReadVersion(exe, default), await ReadVersion(candidate, default)))
                throw new InvalidDataException("协议或版本已变化，取消安装。");
            File.Replace(candidate, exe, exe + ".bak");
        }
        finally { File.Delete(candidate); }
    }
}
