namespace ServiceLib.Models.Dto;

public partial class ProfileItemModel : ReactiveObject
{
    [Reactive]
    public partial bool IsActive { get; set; }
    public string IndexId { get; set; }
    public EConfigType ConfigType { get; set; }
    public string Remarks { get; set; }
    public string Address { get; set; }
    public int Port { get; set; }
    public string Network { get; set; }
    public string StreamSecurity { get; set; }
    public string Subid { get; set; }
    public string SubRemarks { get; set; }
    public int Sort { get; set; }

    [Reactive]
    public partial int Delay { get; set; }

    [Reactive]
    public partial string? TestDetail { get; set; }

    [Reactive]
    public partial decimal Speed { get; set; }

    [Reactive]
    public partial string DelayVal { get; set; }

    [Reactive]
    public partial string SpeedVal { get; set; }

    [Reactive]
    public partial string IpInfo { get; set; }

    [Reactive]
    public partial string TodayUp { get; set; }

    [Reactive]
    public partial string TodayDown { get; set; }

    [Reactive]
    public partial string TotalUp { get; set; }

    [Reactive]
    public partial string TotalDown { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string Endpoint => ConfigType.IsComplexType() ? "—" : FormatEndpoint(Address, Port);

    public static string FormatEndpoint(string? address, int port)
    {
        if (string.IsNullOrWhiteSpace(address)) return "—";
        var host = address.Trim();
        if (port <= 0) return host;
        // Include brackets only when an IPv6 address is followed by a port.
        if (host.Contains(':') && !host.StartsWith('[')) host = $"[{host}]";
        return $"{host}:{port}";
    }

    public string GetSummary()
    {
        var summary = $"[{ConfigType}] {Remarks}";
        if (!ConfigType.IsComplexType())
        {
            summary += $"({Address}:{Port})";
        }

        return summary;
    }
}
