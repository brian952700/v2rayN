namespace ServiceLib.Tests.Fmt;

public class TsubasaR3Tests
{
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, true, false)]
    [Arguments(true, false, true)]
    public async Task GuardCleanup(bool hasGood, bool cancelled, bool allowed)
    {
        var batch = new ProbeBatch();
        batch.Record("failed", -1);
        if (hasGood) batch.Record("good", 120);
        await batch.CanClean.Should().BeEqualTo(false);
        batch.Finish(cancelled);
        await batch.CanClean.Should().BeEqualTo(allowed);
        batch.Invalidate("failed");
        await batch.Failed("failed").Should().BeEqualTo(false);
    }

    [Test]
    public async Task PreserveReleaseTag()
    {
        var tag = new SemanticVersion("313.05");
        await tag.ToString().Should().BeEqualTo("313.05");
    }

    [Test]
    public async Task RollbackOnSecondWrite()
    {
        var dir = Directory.CreateTempSubdirectory("r3-fixture-").FullName;
        try
        {
            var first = Path.Combine(dir, "first");
            var dest = Path.Combine(dir, "dest");
            var second = Path.Combine(dir, "second");
            File.WriteAllText(first,"new");
            File.WriteAllText(dest,"old");
            File.WriteAllText(second,"data");
            Directory.CreateDirectory(Path.Combine(dir, "blocked"));
            var failed = false;
            try { FileBatch.Install([(first, dest),(second, Path.Combine(dir, "blocked"))]); }
            catch (IOException) { failed = true; }
            catch (UnauthorizedAccessException) { failed = true; }
            await failed.Should().BeEqualTo(true);
            await File.ReadAllText(dest).Should().BeEqualTo("old");
            await File.ReadAllText(first).Should().BeEqualTo("new");
            await FileBatch.Install([(first, dest)]).Should().BeEqualTo(true);
            await File.ReadAllText(dest).Should().BeEqualTo("new");
            File.WriteAllText(first,"new");
            await FileBatch.Install([(first, dest)]).Should().BeEqualTo(false);
        }
        finally { Directory.Delete(dir,true); }
    }

    private sealed class Missing : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
                { RequestMessage = r, Content = new StringContent("offline") });
    }

    [Test]
    [NotInParallel]
    public async Task SyntheticCleanupAndGeoFailure()
    {
        if (Path.GetFullPath(Utils.StartupPath()) != Path.GetFullPath(AppContext.BaseDirectory) ||
            !Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetEntryAssembly()?.Location)!.StartsWith("ServiceLib.Tests"))
            throw new Exception("Run from an isolated test output.");
        if (!AppManager.Instance.InitApp()) throw new Exception("Init");
        var cfg = ConfigTextHandler.Config;
        var key = Guid.NewGuid().ToString("N");
        var items = Enumerable.Range(0,6).Select(i => new ProfileItem { IndexId = key + i,
            Subid = key, Remarks = $"test{i}", Address = "test.invalid", Password = "dummy",
            Port = 12345, ConfigType = EConfigType.Tsubasa, Username = "tls" }).ToList();
        cfg.IndexId = key + 0;
        await SQLiteHelper.Instance.InsertAsync(new SubItem { Id = key, Remarks = "test" });
        await SQLiteHelper.Instance.InsertAllAsync(items);
        var batch = new ProbeBatch();
        foreach (var t in items) batch.Record(t.IndexId,-1);
        batch.Finish(false);
        await (await ConfigDbHandler.RemoveInvalidServerResult(key,batch)).Should().BeEqualTo(0);
        batch.Record(key + 5, 10);
        await (await ConfigDbHandler.RemoveInvalidServerResult(key,batch,[key+"0",key+"1"])).Should().BeEqualTo(1);
        await (await ConfigDbQuery.ProfileModels(key,"")).Count.Should().BeEqualTo(5);
        await (await ProfileBin.Restore(false)).Should().BeEqualTo(1);
        await (await ConfigDbQuery.GetProfileItem(key + "1"))!.Password.Should().BeEqualTo("dummy");
        await (await ConfigDbQuery.ProfileModels(key,"")).Count.Should().BeEqualTo(6);
        cfg.RoutingBasicItem.GeoSourceUrl = "https://test.invalid/{0}";
        using var ds = new DownloadService { Handler = new Missing() };
        bool success = false;
        bool error = false;
        ds.Error += (_, _) => error = true;
        var update = new UpdateService(ds, cfg, (ok, _) => { success |= ok; return Task.CompletedTask; });
        await update.UpdateGeoFileAll();
        await error.Should().BeEqualTo(true);
        await success.Should().BeEqualTo(false);
        var messages = new List<string>();
        SpeedtestService? probes = null;
        probes = new SpeedtestService(cfg, r =>
        {
            if (string.IsNullOrEmpty(r.IndexId)) messages.Add(r.Delay!);
            else probes!.ExitLoop();
            return Task.CompletedTask;
        });
        await probes.RunLoop(ESpeedActionType.Realping, items);
        await messages.Count.Should().BeEqualTo(1);
        await (messages[0] == ResUI.SpeedtestingCompleted).Should().BeEqualTo(false);
        await probes.Batch.CanClean.Should().BeEqualTo(false);
    }
}
