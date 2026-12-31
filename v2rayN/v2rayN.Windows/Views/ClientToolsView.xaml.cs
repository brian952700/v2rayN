using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Controls;
using static ServiceLib.Handler.Data.R3Text;

namespace v2rayN.Views;

public partial class ClientToolsView : UserControl
{
    private readonly ProfilesViewModel? _nodes;
    private readonly StatusBarViewModel? _status;
    private string _safeReport = "";

    public ClientToolsView(ProfilesViewModel nodes) : this(nodes, null) { }
    public ClientToolsView(StatusBarViewModel status) : this(null, status) { }
    private ClientToolsView(ProfilesViewModel? nodes, StatusBarViewModel? status)
    {
        InitializeComponent();
        _nodes = nodes;
        _status = status;
        title.Text = nodes == null ? ShellText.Diag : ShellText.Bin;
        glyph.Kind = nodes == null ? IconKind.Diagnostics : IconKind.Delete;
        primary.Content = nodes == null ? ShellText.Check : ShellText.Restore;
        secondary.Content = nodes == null ? ShellText.CopyInfo : ShellText.RestoreAll;
        empty.Visibility = nodes == null ? Visibility.Collapsed : Visibility.Visible;
        Loaded += async (_, _) => await Refresh();
    }

    private async Task Refresh()
    {
        actions.IsEnabled = false;
        try
        {
            if (_nodes != null)
            {
                int count = await ProfileBin.Count();
                note.Text = Pick($"本地保留 {count} 个节点。恢复时不会覆盖已有节点。清空后将无法通过回收站恢复。",
                    $"{count} local items. Restore keeps existing nodes. Emptying the bin cannot be undone.");
                list.ItemsSource = count == 0 ?
                    new[] { new KeyValuePair<string,string>(Pick("回收站为空","Recycle bin is empty"),"") }.ToList()
                    : await ProfileBin.List();
                actions.IsEnabled = count > 0;
                return;
            }
            note.Text = Pick("正在检查本地服务和当前出口…", "Checking local services and connectivity…");
            var cfg = ConfigTextHandler.Config;
            var id = cfg.IndexId;
            int port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
            var rows = new Dictionary<string,string>();
            var ok = Pick("正常", "OK");
            var bad = Pick("未就绪", "Not ready");
            rows[Pick("代理内核", "Core")] = CoreManager.Instance.IsLive ? ok : bad;
            var local = await Task.Run(() => IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(p => p.Port == port));
            rows[Pick("本地监听", "Listener")] = local ? $"{port}  ·  {ok}" : bad;
            rows["TUN"] = !cfg.TunModeItem.EnableTun ? Pick("关闭", "Off") :
                NetworkInterface.GetAllNetworkInterfaces().Any(n => n.OperationalStatus == OperationalStatus.Up &&
                (n.Name.Contains("tun", StringComparison.OrdinalIgnoreCase) || n.Description.Contains("wintun",StringComparison.OrdinalIgnoreCase)))
                    ? Pick("已发现活动虚拟网卡", "Active virtual adapter") : Pick("未识别到虚拟网卡", "No recognized adapter");
            var uri = Uri.TryCreate(cfg.SpeedTestItem.SpeedPingTestUrl, UriKind.Absolute, out var test) ? test : null;
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
                rows[Pick("系统 DNS", "System DNS")] = uri == null || IPAddress.TryParse(uri.Host,out _) ? "—" :
                    (await Dns.GetHostAddressesAsync(uri.Host,timeout.Token)).Length > 0 ? ok : bad;
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException) { rows[Pick("系统 DNS","System DNS")] = bad; }
            var result = local && _status != null && id == cfg.IndexId ? await _status.TestServerAvailability() : null;
            if (id != cfg.IndexId) { note.Text = Pick("节点已切换，请重新检测。","Node changed. Check again."); list.ItemsSource = null; return; }
            rows[Pick("真连接延迟", "Latency")] = result?.Time > 0 ? $"{result.Time} ms" : bad;
            _safeReport = "Fluent R3 " + Utils.GetVersionInfo() + Environment.NewLine + string.Join(Environment.NewLine, rows.Select(r => r.Key + " · " + r.Value));
            rows[Pick("出口信息", "Egress")] = result?.GetValidIp() ?? "—";
            list.ItemsSource = rows;
            note.Text = !local ? Pick("未检测到监听端口，请检查内核或重启服务。","Check core and restart the service.") :
                result?.Time > 0 ? Pick("当前出口可用。复制结果会省略出口信息。","Connection verified. Copy excludes egress information.") :
                Pick("本地已监听，请检查节点、DNS 和测试地址。","Check node, DNS and test URL.");
            actions.IsEnabled = true;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("Client tools",ex);
            note.Text = Pick("操作失败，请查看运行日志。", "Operation failed. Check logs.");
            actions.IsEnabled = _nodes == null;
        }
    }

    private async Task Change(bool all, bool erase)
    {
        if (_nodes == null) return;
        if (erase && UI.ShowYesNo(Pick("永久清空回收站中的全部节点？","Permanently empty the recycle bin?")) != MessageBoxResult.Yes) return;
        actions.IsEnabled = false;
        try
        {
            if (erase) await ProfileBin.Empty();
            else await _nodes.RestoreNodes(all);
            await Refresh();
        }
        catch (Exception ex) { Logging.SaveLog("Recycle",ex); note.Text = Pick("操作失败，原记录已保留。","Operation failed."); }
    }
    private async void Empty(object sender, RoutedEventArgs e) => await Change(false, true);
    private async void Primary(object sender, RoutedEventArgs e)
    {
        if (_nodes == null) await Refresh(); else await Change(false,false);
    }
    private async void Secondary(object sender, RoutedEventArgs e)
    {
        if (_nodes != null) await Change(true,false);
        else if (_safeReport.Length > 0) { WindowsUtils.SetClipboardData(_safeReport); note.Text = Pick("已复制脱敏结果。", "Redacted result copied."); }
    }
}
