namespace ServiceLib.Handler.Data;

// Keep the original row (including protocol extras) in the same local database.
// Only interactive deletions and explicit cleanup go here, never normal subscription refreshes.
public static class ProfileBin
{
    private static void Prepare(SQLiteConnection db)
    {
        db.Execute("CREATE TABLE IF NOT EXISTS ProfileRecycle AS SELECT *, 0 AS RemovedAt FROM ProfileItem WHERE 0");
        db.Execute("CREATE UNIQUE INDEX IF NOT EXISTS RecycleKey ON ProfileRecycle(IndexId)");
    }

    public static async Task<int> Move(IEnumerable<string> ids, bool protectActive = true,
        string? group = null, Func<string,bool>? stillEligible = null)
    {
        var keys = ids.Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray();
        if (keys.Length == 0) return 0;
        var count = 0;
        var stamp = DateTime.UtcNow.Ticks;
        await SQLiteHelper.Instance.Transaction(db =>
        {
            Prepare(db);
            foreach (var id in keys)
            {
                if ((protectActive && ConfigTextHandler.Config.IndexId == id) || stillEligible?.Invoke(id) == false) continue;
                var saved = db.Execute("INSERT OR IGNORE INTO ProfileRecycle SELECT *, ? FROM ProfileItem WHERE IndexId=? AND (?='' OR Subid=?)",
                    stamp, id, group ?? "", group ?? "");
                if (saved != 1) continue;
                count += db.Execute("DELETE FROM ProfileItem WHERE IndexId=?", id);
            }
        });
        return count;
    }

    public static async Task<int> Count()
    {
        int count = 0;
        await SQLiteHelper.Instance.Transaction(db =>
        {
            Prepare(db);
            count = db.ExecuteScalar<int>("SELECT count(*) FROM ProfileRecycle");
        });
        return count;
    }

    public static async Task<List<KeyValuePair<string,string>>> List()
    {
        var rows = await SQLiteHelper.Instance.QueryAsync<ProfileItem>(
            "SELECT Remarks,ConfigType FROM ProfileRecycle ORDER BY RemovedAt DESC LIMIT 200");
        return rows.Select(p => KeyValuePair.Create(p.Remarks, p.ConfigType.ToString())).ToList();
    }

    public static async Task<int> Restore(bool all)
    {
        var count = 0;
        await SQLiteHelper.Instance.Transaction(db =>
        {
            Prepare(db);
            var fields = string.Join(",", db.GetTableInfo("ProfileItem").Select(c => "[" + c.Name.Replace("]", "]]") + "]"));
            var keys = db.QueryScalars<string>("SELECT IndexId FROM ProfileRecycle WHERE ?=1 OR RemovedAt=(SELECT MAX(RemovedAt) FROM ProfileRecycle)",all ? 1 : 0);
            foreach (var key in keys)
            {
                if (db.Execute($"INSERT OR IGNORE INTO ProfileItem ({fields}) SELECT {fields} FROM ProfileRecycle WHERE IndexId=?",key) != 1) continue;
                db.Execute("UPDATE ProfileItem SET Subid='',IsSub=0 WHERE IndexId=? AND Subid<>'' AND NOT EXISTS (SELECT 1 FROM SubItem WHERE Id=ProfileItem.Subid)",key);
                count += db.Execute("DELETE FROM ProfileRecycle WHERE IndexId=?",key);
            }
        });
        return count;
    }

    public static Task Empty() => SQLiteHelper.Instance.Transaction(db =>
    {
        Prepare(db);
        db.Execute("DELETE FROM ProfileRecycle");
    });
}

// A cached -1 is presentation data, never authorization to delete a profile.
public sealed class ProbeBatch
{
    private readonly ConcurrentDictionary<string, bool> _samples = new();
    private long _finished;
    public void Record(string id, int delay) => _samples[id] = delay >= 0;
    public void Finish(bool cancelled) => Interlocked.Exchange(ref _finished, cancelled ? 0 : Environment.TickCount64 + 600000);
    public bool CanClean => Interlocked.Read(ref _finished) > Environment.TickCount64 && _samples.Values.Any(ok => ok);
    public bool Failed(string id) => _samples.TryGetValue(id, out var ok) && !ok;
    public int FailedCount => _samples.Values.Count(ok => !ok);
    public void Invalidate(string id) => _samples.TryRemove(id, out _);
}

public static class R3Text
{
    public static string Pick(string zh, string en) =>
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? zh : en;
}
