namespace ServiceLib.Services;

public partial class UpdateService(DownloadService downloadService, Config config, Func<bool, string, Task> updateFunc)
{
    private readonly Config? _config = config;
    private readonly Func<bool, string, Task>? _updateFunc = updateFunc;
    private static readonly string _tag = "UpdateService";

    private GitHubReleaseSource ReleaseSource => field ??= new(downloadService, progress => UpdateFunc(false, GetProgressMsg(progress)));

    public async Task CheckUpdateGuiN(bool preRelease, CancellationToken cancellationToken = default)
    {
        var result = await CheckUpdateAsync(ECoreType.v2rayN, preRelease, cancellationToken);
        if (!result.Success)
        {
            await UpdateFunc(false, result.Msg);
            return;
        }
        try
        {
            var package = await TsubasaUpdates.DownloadApp(downloadService, result.Version!.ToString(), cancellationToken);
            await UpdateFunc(true, Utils.UrlEncode(package));
        }
        catch (Exception ex) { await UpdateFunc(false, ex.Message); }
    }

    public async Task CheckUpdateCore(ECoreType type, bool preRelease, CancellationToken cancellationToken = default)
    {
        var url = string.Empty;
        var fileName = string.Empty;

        downloadService.UpdateCompleted += (sender2, args) =>
        {
            if (args.Success)
            {
                _ = UpdateFunc(false, ResUI.MsgDownloadV2rayCoreSuccessfully);
                _ = UpdateFunc(false, ResUI.MsgUnpacking);

                try
                {
                    _ = UpdateFunc(true, fileName);
                }
                catch (Exception ex)
                {
                    _ = UpdateFunc(false, ex.Message);
                }
            }
            else
            {
                _ = UpdateFunc(false, args.Msg);
            }
        };
        downloadService.Error += (sender2, args) =>
        {
            var ex = args.GetException();
            var message = ex.Message;
            if (ex.InnerException != null)
            {
                message += " | " + ex.InnerException.Message;
            }
            _ = UpdateFunc(false, message);
        };

        await UpdateFunc(false, string.Format(ResUI.MsgStartUpdating, type));
        var result = await CheckUpdateAsync(type, preRelease, cancellationToken);
        if (result.Success)
        {
            await UpdateFunc(false, string.Format(ResUI.MsgParsingSuccessfully, type));
            await UpdateFunc(false, result.Msg);

            url = result.Url!;
            var ext = url.Contains(".tar.gz") ? ".tar.gz" : Path.GetExtension(url);
            fileName = Utils.GetTempPath(Utils.GetGuid() + ext);
            await downloadService.DownloadFileAsync(new() { FileUrl = url, FilePath = fileName }, cancellationToken);
        }
        else
        {
            if (!result.Msg.IsNullOrEmpty())
            {
                await UpdateFunc(false, result.Msg);
            }
        }
    }

    public async Task<UpdateResult> CheckHasUpdateOnly(ECoreType type, bool preRelease, CancellationToken cancellationToken = default)
    {
        if (!CoreInfoManager.Instance.IsCheckUpdateSupported(type))
        {
            return new UpdateResult(false, ResUI.MsgNotSupport);
        }

        if (type == ECoreType.Yamabiko)
        {
            try { return await TsubasaUpdates.Check(downloadService, false, cancellationToken); }
            catch (Exception ex) { return new UpdateResult(false, ex.Message); }
        }
        var checkPreRelease = CoreInfoManager.Instance.GetCheckPreRelease(type, preRelease);
        return await CheckUpdateAsync(type, checkPreRelease, cancellationToken);
    }

    public async Task<List<string>> CheckHasUpdateOnlyAll(CancellationToken cancellationToken = default)
    {
        var msgs = new List<string>();
        foreach (var type in CoreInfoManager.Instance.GetCheckUpdateCoreTypes())
        {
            if (!(_config.CheckUpdateItem.SelectedCoreTypes?.Contains(type.ToString()) ?? true))
            {
                continue;
            }

            var preRelease = _config.CheckUpdateItem.CheckPreReleaseCoreTypes?.Contains(type.ToString()) ?? false;
            var result = await CheckHasUpdateOnly(type, preRelease, cancellationToken);
            if (result.Success && result.Version != null)
            {
                var msg = result.Msg ?? string.Format(ResUI.MsgCheckUpdateHasNewVersion, type, result.Version);
                msgs.Add(msg);
                AppManager.Instance.SetLastCheckUpdateResult(type, msg);
            }
            else
            {
                AppManager.Instance.SetLastCheckUpdateResult(type, result.Msg);
            }
        }
        return msgs;
    }

    public async Task UpdateGeoFileAll(CancellationToken cancellationToken = default)
    {
        var requests = new List<FileDownloadRequest>();
        requests.AddRange(GetGeoFilesRequest());
        requests.AddRange(GetOtherFilesRequest());
        requests.AddRange(await GetSrsFileAllRequest());
        // NOTE: srs files are more small, so we reverse the order to ensure a good download experience for the user.
        requests.Reverse();
        try
        {
            var changed = await DownloadGeoFiles(requests, cancellationToken);
            await UpdateFunc(changed, changed ? string.Format(ResUI.MsgDownloadGeoFileSuccessfully, "geo")
                : R3Text.Pick("规则已是最新", "Rules up to date"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logging.SaveLog(_tag, ex);
            await UpdateFunc(false, R3Text.Pick("规则更新失败 · ", "Rule update failed · ") + ex.Message);
        }
    }

    #region CheckUpdate private

    private async Task<UpdateResult> CheckUpdateAsync(ECoreType type, bool preRelease, CancellationToken cancellationToken = default)
    {
        if (type == ECoreType.v2rayN && !CoreInfoManager.Instance.IsCheckUpdateSupported(type))
        {
            return new UpdateResult(false, ResUI.MsgNotSupport);
        }

        try
        {
            var result = await GetRemoteVersion(type, preRelease, cancellationToken);
            if (!result.Success || result.Version is null)
            {
                return result;
            }
            return await ParseDownloadUrl(type, result, cancellationToken);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            await UpdateFunc(false, ex.Message);
            return new UpdateResult(false, ex.Message);
        }
    }

    private async Task<UpdateResult> GetRemoteVersion(ECoreType type, bool preRelease, CancellationToken cancellationToken = default)
    {
        var coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
        if (coreInfo == null)
        {
            return new UpdateResult(false, "");
        }

        var tagName = await ReleaseSource.GetLatestTag(coreInfo, preRelease, cancellationToken);
        if (string.IsNullOrEmpty(tagName))
        {
            return new UpdateResult(false, "");
        }
        return new UpdateResult(true, SemanticVersion.ParseOrZero(tagName));
    }

    private static string GetProgressMsg(GitHubReleaseProgress progress)
    {
        switch (progress.Stage)
        {
            case EGitHubReleaseStage.LatestRedirect:
                return string.Format(ResUI.MsgCheckUpdateViaLatest, progress.CoreType);

            case EGitHubReleaseStage.ReleasesApi:
                return string.Format(ResUI.MsgCheckUpdateViaApi, progress.CoreType);

            case EGitHubReleaseStage.ReleasesApiFailed:
                return string.Format(ResUI.MsgCheckUpdateViaApiFailed, progress.CoreType);

            case EGitHubReleaseStage.GitRefs:
                return string.Format(ResUI.MsgCheckUpdateViaGitRefs, progress.CoreType);

            case EGitHubReleaseStage.GitRefsFailed:
                return string.Format(ResUI.MsgCheckUpdateViaGitRefsFailed, progress.CoreType);

            default:
                return string.Empty;
        }
    }

    [GeneratedRegex(@"v?(?<version>\d+\.\d+\.\d+(?:-[0-9a-zA-Z.-]+)?(?:\+[0-9a-zA-Z.-]+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex SemVerRegex();

    private async Task<SemanticVersion> GetCoreVersion(ECoreType type, CancellationToken cancellationToken = default)
    {
        try
        {
            var coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
            var filePath = string.Empty;
            foreach (var name in coreInfo.CoreExes)
            {
                var vName = Utils.GetBinPath(Utils.GetExeName(name), coreInfo.CoreType.ToString());
                if (File.Exists(vName))
                {
                    filePath = vName;
                    break;
                }
            }

            if (!File.Exists(filePath))
            {
                var msg = string.Format(ResUI.NotFoundCore, @"", "", "");
                //ShowMsg(true, msg);
                return SemanticVersion.Zero;
            }

            var result = await Utils.GetCliWrapOutput(filePath, coreInfo.VersionArg, cancellationToken);
            var echo = result ?? "";
            var version = SemVerRegex().Match(echo).Groups["version"].Value;
            return SemanticVersion.ParseOrZero(version);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            await UpdateFunc(false, ex.Message);
            return SemanticVersion.Zero;
        }
    }

    private async Task<UpdateResult> ParseDownloadUrl(ECoreType type, UpdateResult result, CancellationToken cancellationToken = default)
    {
        try
        {
            var version = result.Version ?? new SemanticVersion(0, 0, 0);
            var coreInfo = CoreInfoManager.Instance.GetCoreInfo(type);
            var coreUrl = await GetUrlFromCore(coreInfo) ?? string.Empty;
            SemanticVersion curVersion;
            string message;
            string? url;
            switch (type)
            {
                case ECoreType.v2fly:
                case ECoreType.Xray:
                case ECoreType.v2fly_v5:
                case ECoreType.mihomo:
                    {
                        curVersion = await GetCoreVersion(type, cancellationToken);
                        message = string.Format(ResUI.IsLatestCore, type, curVersion.ToStandardVersionString("v"));
                        url = string.Format(coreUrl, version);
                        break;
                    }

                case ECoreType.sing_box:
                    {
                        curVersion = await GetCoreVersion(type, cancellationToken);
                        message = string.Format(ResUI.IsLatestCore, type, curVersion.ToStandardVersionString("v"));
                        url = string.Format(coreUrl, version, version.ToString().RemovePrefix("v"));
                        break;
                    }
                case ECoreType.v2rayN:
                    {
                        curVersion = SemanticVersion.ParseOrZero(Utils.GetVersionInfo());
                        message = string.Format(ResUI.IsLatestN, type, curVersion.ToStandardVersionString("v"));
                        url = string.Format(coreUrl, version);
                        break;
                    }
                default:
                    throw new ArgumentException("Type");
            }

            if (curVersion >= version && !version.Equals(new SemanticVersion(0, 0, 0)))
            {
                return new UpdateResult(false, message);
            }

            if (version.Equals(SemanticVersion.Zero)) return new UpdateResult(false, R3Text.Pick("无法识别版本", "Unknown version"));
            result.Msg = $"{curVersion} → {version}";
            result.Url = url;
            return result;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            await UpdateFunc(false, ex.Message);
            return new UpdateResult(false, ex.Message);
        }
    }

    private async Task<string?> GetUrlFromCore(CoreInfo? coreInfo)
    {
        string? url;
        if (Utils.IsWindows())
        {
            url = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.Arm64 => coreInfo?.DownloadUrlWinArm64,
                Architecture.X64 => coreInfo?.DownloadUrlWin64,
                _ => null,
            };

            //Check for avalonia desktop windows version
            if (coreInfo?.CoreType == ECoreType.v2rayN
                && File.Exists(Path.Combine(Utils.GetBaseDirectory(), "libHarfBuzzSharp.dll")))
            {
                url = url?.Replace(".zip", "-desktop.zip");
            }
        }
        else if (Utils.IsLinux())
        {
            url = coreInfo?.GetLinuxDownloadUrl(RuntimeInformation.ProcessArchitecture);
        }
        else if (Utils.IsMacOS())
        {
            url = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.Arm64 => coreInfo?.DownloadUrlOSXArm64,
                Architecture.X64 => coreInfo?.DownloadUrlOSX64,
                _ => null,
            };
        }
        else
        {
            return await Task.FromResult("");
        }

        if (coreInfo?.CoreType != ECoreType.v2rayN)
        {
            return url;
        }

#if V2RAYN_IS_AOT
        url = url?.Replace(".zip", "-aot.zip");
#endif

        return url;
    }

    #endregion CheckUpdate private

    #region Geo private

    private List<FileDownloadRequest> GetGeoFilesRequest()
    {
        var geoUrl = string.IsNullOrEmpty(_config?.RoutingBasicItem.GeoSourceUrl)
            ? Global.GeoUrl
            : _config.RoutingBasicItem.GeoSourceUrl;

        List<string> files = ["geosite", "geoip"];
        return
        [
            .. from geoName in files
            let fileName = $"{geoName}.dat"
            let targetPath = Utils.GetBinPath($"{fileName}")
            let url = string.Format(geoUrl, geoName)
            select new FileDownloadRequest()
            {
                FileUrl = url,
                FilePath = targetPath,
                DisplayFileName = fileName,
            },
        ];
    }

    private List<FileDownloadRequest> GetOtherFilesRequest()
    {
        //If it is not in China area, no update is required
        if (_config.RoutingBasicItem.GeoSourceUrl.IsNotEmpty())
        {
            return [];
        }

        return
        [
            .. Global.OtherGeoUrls.Select(url =>
            {
                var fileName = Path.GetFileName(url);
                var targetPath = Utils.GetBinPath($"{fileName}");
                return new FileDownloadRequest()
                {
                    FileUrl = url,
                    FilePath = targetPath,
                    DisplayFileName = fileName,
                };
            }),
        ];
    }

    private async Task<List<FileDownloadRequest>> GetSrsFileAllRequest()
    {
        var geoipFiles = new List<string>();
        var geoSiteFiles = new List<string>();

        // Collect from routing rules
        var routingItems = await ConfigDbQuery.RoutingItems();
        foreach (var routing in routingItems)
        {
            var rules = JsonUtils.Deserialize<List<RulesItem>>(routing.RuleSet);
            foreach (var item in rules ?? [])
            {
                AddPrefixedItems(item.Ip, Global.GeoIPPrefix, geoipFiles);
                AddPrefixedItems(item.Domain, Global.GeoSitePrefix, geoSiteFiles);
            }
        }

        // Collect from DNS configuration
        var dnsItem = await ConfigDbQuery.GetDNSItem(ECoreType.sing_box);
        if (dnsItem != null)
        {
            ExtractDnsRuleSets(dnsItem.NormalDNS, geoipFiles, geoSiteFiles);
            ExtractDnsRuleSets(dnsItem.TunDNS, geoipFiles, geoSiteFiles);
        }

        // Append default items
        geoSiteFiles.AddRange(["google", "cn", "geolocation-cn", "category-ads-all"]);

        // Download files
        var path = Utils.GetBinPath("srss");
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        return
        [
            .. geoipFiles.Distinct().Select(f => (type: "geoip", file: f))
                .Concat(geoSiteFiles.Distinct().Select(f => (type: "geosite", file: f)))
                .Select(item => GetSrsFileRequest(item.type, item.file))
                .OfType<FileDownloadRequest>(),
        ];
    }

    private void AddPrefixedItems(List<string>? items, string prefix, List<string> output)
    {
        if (items == null)
        {
            return;
        }

        foreach (var item in items)
        {
            if (!string.IsNullOrEmpty(item) && item.StartsWith(prefix))
            {
                output.Add(item.Substring(prefix.Length));
            }
        }
    }

    private void ExtractDnsRuleSets(string? dnsJson, List<string> geoipFiles, List<string> geoSiteFiles)
    {
        if (string.IsNullOrEmpty(dnsJson))
        {
            return;
        }

        try
        {
            var dns = JsonUtils.Deserialize<Dns4Sbox>(dnsJson);
            if (dns?.rules != null)
            {
                foreach (var rule in dns.rules)
                {
                    ExtractSrsRuleSets(rule, geoipFiles, geoSiteFiles);
                }
            }
        }
        catch { }
    }

    private void ExtractSrsRuleSets(Rule4Sbox? rule, List<string> geoipFiles, List<string> geoSiteFiles)
    {
        if (rule == null)
        {
            return;
        }

        AddPrefixedItems(rule.rule_set, "geosite-", geoSiteFiles);
        AddPrefixedItems(rule.rule_set, "geoip-", geoipFiles);

        // Handle nested rules recursively
        if (rule.rules != null)
        {
            foreach (var nestedRule in rule.rules)
            {
                ExtractSrsRuleSets(nestedRule, geoipFiles, geoSiteFiles);
            }
        }
    }

    private FileDownloadRequest? GetSrsFileRequest(string type, string srsName)
    {
        if (!SrsFileHelper.TryGetManagedSrsPath(Utils.GetBinPath("srss"), type, srsName, out var targetPath))
        {
            Logging.SaveLog(_tag, new InvalidDataException($"Skipping unsafe SRS rule-set name '{srsName}' for type '{type}'."));
            return null;
        }

        var srsUrl = string.IsNullOrEmpty(_config?.RoutingBasicItem?.SrsSourceUrl)
                        ? Global.SingboxRulesetUrl
                        : _config.RoutingBasicItem.SrsSourceUrl;

        var fileName = $"{type}-{srsName}.srs";
        var url = string.Format(srsUrl, type, $"{type}-{srsName}", srsName);

        return new FileDownloadRequest()
        {
            FileUrl = url,
            FilePath = targetPath,
            DisplayFileName = fileName,
        };
    }

    private async Task<bool> DownloadGeoFiles(List<FileDownloadRequest> requests, CancellationToken ct)
    {
        var jobs = requests.DistinctBy(r => r.FilePath, StringComparer.OrdinalIgnoreCase)
            .Select(r => (r.FilePath, Download: r with { FilePath = Utils.GetTempPath(Utils.GetGuid()) })).ToList();
        if (jobs.Count == 0) return false;
        Exception? error = null;
        var complete = false;
        void Failed(object? sender, ErrorEventArgs args) => error = args.GetException();
        void Progress(object? sender, UpdateResult result)
        {
            if (result.Success) complete = true;
            else _ = UpdateFunc(false, result.Msg);
        }
        downloadService.UpdateCompleted += Progress;
        downloadService.Error += Failed;
        try
        {
            await downloadService.DownloadSmallFilesAsync(jobs.Select(j => j.Download).ToList(), ct);
            ct.ThrowIfCancellationRequested();
            if (error != null) throw error;
            if (!complete) throw new IOException(R3Text.Pick("下载未完成", "Incomplete download"));
            foreach (var job in jobs)
            {
                using var stream = File.OpenRead(job.Download.FilePath);
                var head = new byte[64];
                var prefix = Encoding.ASCII.GetString(head, 0, stream.Read(head)).TrimStart();
                if (stream.Length < 8 || prefix.StartsWith('<'))
                    throw new InvalidDataException(Path.GetFileName(job.FilePath));
            }
            return FileBatch.Install(jobs.Select(j => (j.Download.FilePath, j.FilePath)));
        }
        finally
        {
            downloadService.UpdateCompleted -= Progress;
            downloadService.Error -= Failed;
            foreach (var job in jobs)
                try { File.Delete(job.Download.FilePath); } catch (IOException) { }
        }
    }

    #endregion Geo private

    private async Task UpdateFunc(bool notify, string msg)
    {
        await _updateFunc?.Invoke(notify, msg);
    }
}
