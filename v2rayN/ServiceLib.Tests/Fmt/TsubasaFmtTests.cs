namespace ServiceLib.Tests.Fmt;

public class TsubasaFmtTests
{
    [Test]
    [Arguments("example.org")]
    [Arguments("[2001:db8::1]")]
    public async Task RoundTrip(string host)
    {
        if (!OperatingSystem.IsWindows()) return;
        var uri = $"tsubasa://p%40ss%3A%2B@{host}:15300?transport=udp&obfs=tls#%E6%B5%8B";
        var node = FmtHandler.ResolveConfig(uri, out _);
        await node.Should().NotBeNull();
        await node!.Password.Should().BeEqualTo("p@ss:+");
        await node.Remarks.Should().BeEqualTo("测");
        await FmtHandler.GetShareUri(node).Should().BeEqualTo(uri);
    }

    [Test]
    [Arguments("tsubasa://pw@host:0")]
    [Arguments("tsubasa://host:443")]
    [Arguments("tsubasa://pw@host:443?transport=tcp")]
    [Arguments("tsubasa://pw@host:443?obfs=unknown")]
    [Arguments("tsubasa://pw@host:443?via=relay")]
    public async Task Invalid(string link)
    {
        await FmtHandler.ResolveConfig(link, out _).Should().BeNull();
    }
}

public class TsubasaUpdateTests
{
    [Test]
    [Arguments("312.26", 2, true)]
    [Arguments("313.01", 2, true)]
    [Arguments("312.26", 1, false)]
    [Arguments("320.01", 2, false)]
    [Arguments("312.25", 2, false)]
    [Arguments("312.24", 2, false)]
    public async Task ProtocolAndRollback(string next, int wire, bool allowed)
    {
        var current = ServiceLib.Services.TsubasaUpdates.Parse("yamabiko 312.25 (wire protocol 2; go1.27.5 windows/amd64; fec gfni)");
        await ServiceLib.Services.TsubasaUpdates.Compatible(current, (Version.Parse(next), wire)).Should().BeEqualTo(allowed);
    }

    [Test]
    public async Task UpdateSource()
    {
        await ServiceLib.Global.CoreUrls[ServiceLib.Enums.ECoreType.v2rayN].Should().BeEqualTo("brian952700/v2rayN");
    }
}
