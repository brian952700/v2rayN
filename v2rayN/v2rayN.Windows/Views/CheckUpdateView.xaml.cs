namespace v2rayN.Views;

public partial class CheckUpdateView
{
    public CheckUpdateView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(x => x.ViewModel.IsBusy).ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(b => updatePanel.IsEnabled = !b).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CheckUpdateModels, v => v.lstCheckUpdates.ItemsSource).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.EnableUpdateViaProxy, v => v.togEnableUpdateViaProxy.IsChecked).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CheckOnlyCmd, v => v.btnCheckOnly).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CheckUpdateCmd, v => v.btnCheckUpdate).DisposeWith(disposables);
        });
    }

    private async void Retry(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CheckUpdateModel model } && ViewModel != null &&
            UI.ShowYesNo(ShellText.Retry + " · " + model.CoreTypeForStorage + "?") == MessageBoxResult.Yes)
        {
            try { await ViewModel.Retry(model); }
            catch (Exception ex) { Logging.SaveLog("Retry", ex); model.Remarks = R3Text.Pick("更新失败","Update failed"); }
        }
    }

    private void CopyInfo(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CheckUpdateModel m }) return;
        var msg = m.Remarks ?? "";
        // Whitelist only numeric versions and HTTP statuses, never raw paths, URLs or node secrets.
        var code = System.Text.RegularExpressions.Regex.Match(msg, @"(?<![\d.])[45]\d{2}(?![.\d])");
        var version = System.Text.RegularExpressions.Regex.Match(msg, @"^v?\d+\.\d+(?:\.\d+)?(?: · 协议 \d+)? → v?\d+\.\d+(?:\.\d+)?(?![.\d])");
        var text = version.Success ? version.Value : code.Success ? "HTTP " + code.Value :
            msg.Contains("失败") || msg.Contains("fail",StringComparison.OrdinalIgnoreCase) ? "Failed" : "Check log";
        WindowsUtils.SetClipboardData($"v2rayN {Utils.GetVersionInfo()} · {m.CoreTypeForStorage} · {text}");
        NoticeManager.Instance.Enqueue(R3Text.Pick("已复制脱敏结果", "Redacted result copied"));
    }
}
