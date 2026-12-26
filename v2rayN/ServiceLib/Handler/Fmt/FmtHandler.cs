namespace ServiceLib.Handler.Fmt;

public class FmtHandler
{
    private static readonly string _tag = "FmtHandler";

    public static string? GetShareUri(ProfileItem item)
    {
        try
        {
            var url = item.ConfigType switch
            {
                EConfigType.VMess => VmessFmt.ToUri(item),
                EConfigType.Shadowsocks => ShadowsocksFmt.ToUri(item),
                EConfigType.Tsubasa => TsubasaFmt.ToUri(item),
                EConfigType.SOCKS => SocksFmt.ToUri(item),
                EConfigType.Trojan => TrojanFmt.ToUri(item),
                EConfigType.VLESS => VLESSFmt.ToUri(item),
                EConfigType.Hysteria2 => Hysteria2Fmt.ToUri(item),
                EConfigType.TUIC => TuicFmt.ToUri(item),
                EConfigType.WireGuard => WireguardFmt.ToUri(item),
                EConfigType.Anytls => AnytlsFmt.ToUri(item),
                EConfigType.Naive => NaiveFmt.ToUri(item),
                _ => null,
            };

            return url;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return string.Empty;
        }
    }

    public static ProfileItem? ResolveConfig(string config, out string msg)
    {
        msg = ResUI.ConfigurationFormatIncorrect;

        try
        {
            var str = config.TrimEx();
            if (str.IsNullOrEmpty())
            {
                msg = ResUI.FailedReadConfiguration;
                return null;
            }

            if (OperatingSystem.IsWindows() && str.StartsWith("tsubasa://", StringComparison.OrdinalIgnoreCase))
            {
                return TsubasaFmt.Resolve(str);
            }
            if (str.StartsWith(Global.ProtocolShares[EConfigType.VMess]))
            {
                return VmessFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.Shadowsocks]))
            {
                return ShadowsocksFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.SOCKS])
                    || str.StartsWith(Global.SOCKS5Protocol)
                    || str.StartsWith(Global.SOCKS4Protocol))
            {
                return SocksFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.Trojan]))
            {
                return TrojanFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.VLESS]))
            {
                return VLESSFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.Hysteria2])
                    || str.StartsWith(Global.Hysteria2ProtocolShare))
            {
                return Hysteria2Fmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.Hysteria2RealmProtocolShare)
                || str.StartsWith(Global.Hysteria2HttpRealmProtocolShare))
            {
                return Hysteria2Fmt.ResolveRealm(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.TUIC]))
            {
                return TuicFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.WireGuard]))
            {
                return WireguardFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.Anytls]))
            {
                return AnytlsFmt.Resolve(str, out msg);
            }
            else if (str.StartsWith(Global.ProtocolShares[EConfigType.Naive])
                     || str.StartsWith(Global.NaiveHttpsProtocolShare)
                     || str.StartsWith(Global.NaiveQuicProtocolShare))
            {
                return NaiveFmt.Resolve(str, out msg);
            }
            else
            {
                msg = ResUI.NonvmessOrssProtocol;
                return null;
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            msg = ResUI.Incorrectconfiguration;
            return null;
        }
    }
}

internal static class TsubasaFmt
{
    public static ProfileItem? Resolve(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var u) || u.Scheme != "tsubasa"
            || u.Port is < 1 or > 65535 || u.UserInfo.Length == 0 || u.AbsolutePath is not ("" or "/")
            || u.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6)
            || text.Contains('\\') || Regex.IsMatch(text, "%(?![0-9a-fA-F]{2})"))
            return null;

        var password = Uri.UnescapeDataString(u.UserInfo);
        var name = Uri.UnescapeDataString(u.Fragment.TrimStart('#'));
        if (password.Any(char.IsControl) || name.Any(char.IsControl)) return null;
        var query = System.Web.HttpUtility.ParseQueryString(u.Query);
        if (query.AllKeys.Any(k => k is not ("transport" or "obfs"))
            || (query["transport"] ?? "udp").ToLowerInvariant() != "udp") return null;
        var obfs = (query["obfs"] ?? "none").ToLowerInvariant();
        if (obfs is not ("none" or "tls")) return null;
        return new ProfileItem
        {
            ConfigType = EConfigType.Tsubasa, Address = u.IdnHost, Port = u.Port,
            Password = password, Username = obfs, Remarks = name.Length == 0 ? u.Host : name
        };
    }

    public static string ToUri(ProfileItem item)
    {
        var host = item.Address.Contains(':') ? $"[{item.Address}]" : item.Address;
        return $"tsubasa://{Uri.EscapeDataString(item.Password)}@{host}:{item.Port}?transport=udp&obfs={item.Username}#{Uri.EscapeDataString(item.Remarks)}";
    }
}
