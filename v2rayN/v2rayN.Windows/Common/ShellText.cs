namespace v2rayN.Common;

public static class ShellText
{
    public static string InUse => R3Text.Pick("当前使用的节点", "Active node");
    public static string Latency => R3Text.Pick("当前延迟", "Latency");
    public static string AliasType => R3Text.Pick("别名与类型", "Name and type");
    public static string Endpoint => R3Text.Pick("地址 : 端口", "Address : port");
    public static string DelayTitle => R3Text.Pick("延迟", "Latency");
    public static string SpeedTitle => R3Text.Pick("速度 (MB/s)", "Speed (MB/s)");
    public static string Edit => R3Text.Pick("编辑", "Edit");
    public static string Delete => R3Text.Pick("删除", "Delete");
    public static string On => R3Text.Pick("开", "On");
    public static string Off => R3Text.Pick("关", "Off");
    public static string Details => ResUI.ResourceManager.GetString("ShellDetails", ResUI.Culture) ?? "Details";
    public static string Summary => ResUI.ResourceManager.GetString("ShellSummary", ResUI.Culture) ?? "Summary";
    public static string Count => ResUI.ResourceManager.GetString("ShellCount", ResUI.Culture) ?? "{0} nodes";
    public static string Nodes => ResUI.ResourceManager.GetString("ShellNodes", ResUI.Culture) ?? "Nodes";
    public static string Log => ResUI.ResourceManager.GetString("ShellLog", ResUI.Culture) ?? "Activity log";
    public static string Add => ResUI.ResourceManager.GetString("ShellAdd", ResUI.Culture) ?? "Add node";
    public static string Import => ResUI.ResourceManager.GetString("ShellImport", ResUI.Culture) ?? "Import clipboard";
    private static string Locale => (ResUI.Culture ?? CultureInfo.CurrentUICulture).Name;
    private static bool Simplified => Locale is "zh-Hans" or "zh-CN" or "zh-SG";
    private static string? Label(string zh, string en) =>
        Simplified ? zh : Locale.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? en : null;

    public static string Scan => Label("扫码导入", "Scan QR") ?? R3Text.Pick("掃碼匯入", "Scan QR");
    // Keep the full localized command outside the languages with separate mode labels.
    public static string UpdateAll => Label("更新全部订阅", "Update all") ?? ResUI.menuSubUpdate;
    public static string UpdateAllProxy => Label("更新全部订阅", "Update all") ?? ResUI.menuSubUpdateViaProxy;
    public static string UpdateCurrent => Label("更新当前订阅", "Update current") ?? ResUI.menuSubGroupUpdate;
    public static string UpdateCurrentProxy => Label("更新当前订阅", "Update current") ?? ResUI.menuSubGroupUpdateViaProxy;
    public static string? DirectLabel => Label("直连", "Direct");
    public static string? ProxyLabel => Label("代理", "Proxy");
    public static string Find => ResUI.ResourceManager.GetString("ShellFind", ResUI.Culture) ?? "Search nodes";
    public static string Now => ResUI.ResourceManager.GetString("ShellNow", ResUI.Culture) ?? "Current node";
    public static string Test => ResUI.ResourceManager.GetString("ShellTest", ResUI.Culture) ?? "Test latency";
    public static string Speed => ResUI.ResourceManager.GetString("ShellSpeed", ResUI.Culture) ?? "Speed test";
    public static string Switch => ResUI.ResourceManager.GetString("ShellSwitch", ResUI.Culture) ?? "Collapse or expand navigation";
    public static string Empty => ResUI.ResourceManager.GetString("ShellEmpty", ResUI.Culture) ?? "No nodes to display";
    public static string EmptyHelp => ResUI.ResourceManager.GetString("ShellEmptyHelp", ResUI.Culture) ?? "Clear the filter or import a link with Ctrl+V";
    public static string Failed => ResUI.ResourceManager.GetString("ShellFailed", ResUI.Culture) ?? "Failed";
    public static string Refresh => ResUI.ResourceManager.GetString("ShellRefresh", ResUI.Culture) ?? "Test current connection";
    public static string Close => ResUI.ResourceManager.GetString("ShellClose", ResUI.Culture) ?? "Close";
    public static string ShortRouting => ResUI.ResourceManager.GetString("ShellShortRouting", ResUI.Culture) ?? "Routing";
    public static string Group => ResUI.ResourceManager.GetString("ShellGroup", ResUI.Culture) ?? "Groups";
    public static string Manual => ResUI.ResourceManager.GetString("ShellManual", ResUI.Culture) ?? "Add by protocol";
    public static string Tidy => ResUI.ResourceManager.GetString("ShellTidy", ResUI.Culture) ?? "Clean up nodes";
    public static string Include => ResUI.ResourceManager.GetString("ShellInclude", ResUI.Culture) ?? "Include";
    public static string Component => ResUI.ResourceManager.GetString("ShellComponent", ResUI.Culture) ?? "Component";
    public static string Preview => ResUI.ResourceManager.GetString("ShellPreview", ResUI.Culture) ?? "Pre-release";
    public static string Result => ResUI.ResourceManager.GetString("ShellResult", ResUI.Culture) ?? "Status";
    public static string SystemTheme => ResUI.ResourceManager.GetString("ShellSystemTheme", ResUI.Culture) ?? "Use system setting";
    public static string LightTheme => ResUI.ResourceManager.GetString("ShellLightTheme", ResUI.Culture) ?? "Light";
    public static string DarkTheme => ResUI.ResourceManager.GetString("ShellDarkTheme", ResUI.Culture) ?? "Dark";

    public static string Bin => R3Text.Pick("节点回收站", "Recycle bin");
    public static string Diag => R3Text.Pick("连接诊断", "Connection diagnostics");
    public static string Measure => R3Text.Pick("测选中延迟", "Selected latency");
    public static string Download => R3Text.Pick("测选中速度", "Selected speed");
    public static string Stop => R3Text.Pick("停止测试", "Stop tests");
    public static string Scope => R3Text.Pick("更多测试范围", "More test options");
    public static string ListPing => R3Text.Pick("测当前列表延迟", "Test list latency");
    public static string ListSpeed => R3Text.Pick("测当前列表速度", "Test list speed");
    public static string Retry => R3Text.Pick("单独检查并更新此项", "Check and update this component");
    public static string CopyInfo => R3Text.Pick("复制脱敏结果", "Copy redacted result");
    public static string Restore => R3Text.Pick("恢复上一次移除", "Undo last removal");
    public static string RestoreAll => R3Text.Pick("全部恢复", "Restore all");
    public static string ClearBin => R3Text.Pick("清空回收站", "Empty bin");
    public static string Check => R3Text.Pick("重新检测", "Check again");
    public static string Message => R3Text.Pick("查看测试详情", "View test details");
}

// Informational text in the trailing column is not a keyboard gesture.
public static class MenuHint
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.RegisterAttached("Text", typeof(string), typeof(MenuHint), new PropertyMetadata(null));

    public static string? GetText(DependencyObject item) => (string?)item.GetValue(TextProperty);
    public static void SetText(DependencyObject item, string? value) => item.SetValue(TextProperty, value);
}

// Optional leading label inside a non-editable picker. The entire field stays clickable.
public static class ChoiceLabel
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.RegisterAttached("Text", typeof(string), typeof(ChoiceLabel), new PropertyMetadata(null));

    public static string? GetText(DependencyObject item) => (string?)item.GetValue(TextProperty);
    public static void SetText(DependencyObject item, string? value) => item.SetValue(TextProperty, value);
}
