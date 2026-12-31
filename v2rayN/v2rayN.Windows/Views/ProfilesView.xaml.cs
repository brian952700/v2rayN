using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using v2rayN.Base;
using Point = System.Windows.Point;

namespace v2rayN.Views;

public partial class ProfilesView
{
    private static Config _config;
    private static readonly string _tag = "ProfilesView";

    public ProfilesView()
    {
        InitializeComponent();
        lstGroup.MaxHeight = Math.Floor(SystemParameters.WorkArea.Height * 0.20 / 44) * 44;

        _config = ConfigTextHandler.Config;

        btnAutofitColumnWidth.Click += BtnAutofitColumnWidth_Click;
        txtServerFilter.PreviewKeyDown += TxtServerFilter_PreviewKeyDown;
        lstProfiles.PreviewKeyDown += LstProfiles_PreviewKeyDown;
        lstProfiles.SelectionChanged += LstProfiles_SelectionChanged;
        lstProfiles.LoadingRow += LstProfiles_LoadingRow;
        menuSelectAll.Click += menuSelectAll_Click;

        if (_config.UiItem.EnableDragDropSort)
        {
            lstProfiles.AllowDrop = true;
            lstProfiles.PreviewMouseLeftButtonDown += LstProfiles_PreviewMouseLeftButtonDown;
            lstProfiles.MouseMove += LstProfiles_MouseMove;
            lstProfiles.DragEnter += LstProfiles_DragEnter;
            lstProfiles.Drop += LstProfiles_Drop;
        }

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.ProfileItems, v => v.lstProfiles.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedProfile, v => v.lstProfiles.SelectedItem).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.lstGroup.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSub, v => v.lstGroup.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ServerFilter, v => v.txtServerFilter.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSubCmd, v => v.btnAddSub).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditSubCmd, v => v.btnEditSub).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.editProfile).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.deleteProfile).DisposeWith(disposables);
            //servers delete
            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.menuEditServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.menuRemoveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveDuplicateServerCmd, v => v.menuRemoveDuplicateServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveInsecureServerCmd, v => v.menuRemoveInsecureServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CopyServerCmd, v => v.menuCopyServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SetDefaultServerCmd, v => v.menuSetDefaultServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ShareServerCmd, v => v.menuShareServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupAllServerCmd, v => v.menuGenGroupAllServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupRegionServerCmd, v => v.menuGenGroupRegionServer).DisposeWith(disposables);

            //servers move
            this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.cmbMoveToGroup.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedMoveToGroup, v => v.cmbMoveToGroup.SelectedItem).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.MoveTopCmd, v => v.menuMoveTop).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveUpCmd, v => v.menuMoveUp).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveDownCmd, v => v.menuMoveDown).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveBottomCmd, v => v.menuMoveBottom).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.TestProgress, v => v.testProgress.Text).DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.Testing)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(b =>
                {
                    cancelTests.Visibility = b ? Visibility.Visible : Visibility.Collapsed;
                    btnFastRealPing.Visibility = menuMixedTestServer.Visibility = batchMenu.Visibility =
                        b ? Visibility.Collapsed : Visibility.Visible;
                    _lastWidth = -1;
                    FitSummary();
                }).DisposeWith(disposables);

            //servers ping
            this.BindCommand(ViewModel, vm => vm.SpeedServerCmd, v => v.menuMixedTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.TcpingServerCmd, v => v.menuTcpingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RealPingServerCmd, v => v.menuRealPingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UdpTestServerCmd, v => v.menuUdpTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SpeedServerCmd, v => v.menuSpeedServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SortServerResultCmd, v => v.menuSortServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveInvalidServerResultCmd, v => v.menuRemoveInvalidServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RealPingServerCmd, v => v.btnFastRealPing).DisposeWith(disposables);

            //servers export
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigCmd, v => v.menuExport2ClientConfig).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigClipboardCmd, v => v.menuExport2ClientConfigClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlCmd, v => v.menuExport2ShareUrl).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlBase64Cmd, v => v.menuExport2ShareUrlBase64).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2InnerUriCmd, v => v.menuExport2InnerUri).DisposeWith(disposables);

            ViewModel.ShowYesNoInteraction.RegisterHandler(interaction =>
            {
                var message = interaction.Input;
                var result = UI.ShowYesNo(message) == MessageBoxResult.Yes;
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.SaveFileDialogInteraction.RegisterHandler(async interaction =>
            {
                var viewModel = ViewModel;
                if (viewModel is null)
                {
                    interaction.SetOutput(false);
                    return;
                }
                var profileItem = interaction.Input;
                if (UI.SaveFileDialog(out var fileName, "Config|*.json") != true)
                {
                    interaction.SetOutput(false);
                    return;
                }
                await viewModel.Export2ClientConfigResult(fileName, profileItem);
                interaction.SetOutput(true);
            }).DisposeWith(disposables);

            ViewModel.SetClipboardDataInteraction.RegisterHandler(interaction =>
            {
                var strData = interaction.Input;
                WindowsUtils.SetClipboardData(strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ProfilesFocusInteraction.RegisterHandler(interaction =>
            {
                lstProfiles.Focus();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ShareServerInteraction.RegisterHandler(async interaction =>
            {
                var url = interaction.Input;
                if (url.IsNullOrEmpty())
                {
                    interaction.SetOutput(RxVoid.Default);
                    return;
                }
                await ShareServer(url);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshServersBizInteraction.RegisterHandler(interaction =>
            {
                Application.Current?.Dispatcher.Invoke(RefreshServersBiz, DispatcherPriority.Normal);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.AdjustMainLvColWidthInteraction.RegisterHandler(interaction =>
            {
                AutofitColumnWidth();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);
        });

        RestoreUI();
        _details = lstProfiles.Columns.OfType<MyDGTextColumn>()
            .ToDictionary(c => c, c => (c.Width, c.Visibility));
        lstProfiles.SizeChanged += (_, _) => FitSummary();
        FitSummary();
    }

    // Adaptive columns are a view only. Keep original widths and visibility for
    // full-detail mode and never save a narrow window's hidden columns.
    private readonly Dictionary<MyDGTextColumn, (DataGridLength Width, Visibility Visibility)> _details;
    private bool _showDetails;
    private int _lastWidth = -1;
    private bool? _iconsOnly;
    private bool? _inline;

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != FontSizeProperty || _details == null) return;
        _lastWidth = -1;
        FitSummary();
    }

    private void OpenAdd(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.ShowAddMenu(addProfile);

    private void OpenDiagnostics(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.OpenDiagnostics(sender, e);

    private void ShowGroupTools(object sender, RoutedEventArgs e)
    {
        groupTools.ContextMenu.PlacementTarget = groupTools;
        groupTools.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        groupTools.ContextMenu.IsOpen = true;
    }

    private void CancelTests(object sender, RoutedEventArgs e) => ViewModel?.ServerSpeedtestStop();
    private void ShowTestMenu(object sender, RoutedEventArgs e)
    {
        var menu = batchMenu.ContextMenu;
        menu.PlacementTarget = batchMenu;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }
    private async void ListPing(object sender, RoutedEventArgs e) => await ViewModel!.ServerSpeedtest(ESpeedActionType.FastRealping);
    private async void ListSpeed(object sender, RoutedEventArgs e) => await ViewModel!.ServerSpeedtest(ESpeedActionType.Mixedtest);
    private async void OpenBin(object sender, RoutedEventArgs e)
    {
        if (!DialogHost.IsDialogOpen("RootDialog") && ViewModel != null)
            await DialogHost.Show(new ClientToolsView(ViewModel), "RootDialog");
    }

    private void SwitchColumns(object sender, RoutedEventArgs e)
    {
        _showDetails = !_showDetails;
        foreach (var (column, layout) in _details.ToArray())
        {
            if (_showDetails)
            {
                column.Width = layout.Width;
                column.Visibility = layout.Visibility;
            }
            else _details[column] = (column.Width, column.Visibility);
        }
        columnLabel.Text = _showDetails ? ShellText.Summary : ShellText.Details;
        System.Windows.Automation.AutomationProperties.SetName(columnMode, columnLabel.Text);
        btnAutofitColumnWidth.Visibility = _showDetails ? Visibility.Visible : Visibility.Collapsed;
        _lastWidth = -1;
        FitSummary();
    }

    private void FitSummary()
    {
        int width = (int)Math.Floor(lstProfiles.ActualWidth);
        if (width < 1 || _lastWidth == width) return;
        _lastWidth = width;
        bool tiny = width < 550;
        txtServerFilter.MaxWidth = FontSize > 16 ? 292 : 240;
        bool icons = width < 940 + Math.Max(0, FontSize - 14) * 32 ||
            (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "zh" && width < 1190);
        if (_iconsOnly != icons)
        {
            _iconsOnly = icons;
            panel.Resources["ToolWords"] = icons ? Visibility.Collapsed : Visibility.Visible;
            panel.Resources["ToolInset"] = icons ? new Thickness(6, 0, 6, 0) : new Thickness(10, 5, 10, 5);
        }
        topTools.Margin = tiny ? new Thickness(8, 8, 8, 0) : new Thickness(24, 16, 16, 0);
        subTools.Margin = tiny ? new Thickness(8, 4, 8, 4) : new Thickness(24, 8, 16, 9);
        table.Margin = tiny ? new Thickness(4,0,4,6) : new Thickness(12,0,12,12);
        testProgress.Visibility = ViewModel?.Testing == true && width >= 600 ? Visibility.Visible : Visibility.Collapsed;
        nodeCount.Visibility = width >= 645 ? Visibility.Visible : Visibility.Collapsed;
        groupLabel.Visibility = tiny ? Visibility.Collapsed : Visibility.Visible;
        columnMode.ToolTip = columnLabel.Text;
        columnMode.Visibility = width < 300 && !_showDetails ? Visibility.Collapsed : Visibility.Visible;
        diagnostics.Visibility = width < 380 ? Visibility.Collapsed : Visibility.Visible;
        scanNode.Visibility = pasteNode.Visibility = width < 440 ? Visibility.Collapsed : Visibility.Visible;
        editProfile.Visibility = deleteProfile.Visibility = width < 350 ? Visibility.Collapsed : Visibility.Visible;
        lstProfiles.CanUserResizeColumns = _showDetails;
        lstProfiles.CanUserReorderColumns = _showDetails;
        var inline = width < 685;
        if (_inline != inline)
        {
            _inline = inline;
            panel.Resources["InlineEndpoint"] = inline ? Visibility.Visible : Visibility.Collapsed;
        }
        lstProfiles.MinRowHeight = _showDetails ? 42 : inline ? 72 : 56;
        lstProfiles.RowHeaderWidth = tiny ? 36 : 48;
        if (_showDetails)
        {
            aliasColumn.Visibility = endpointColumn.Visibility = delayColumn.Visibility = speedColumn.Visibility = Visibility.Collapsed;
            return;
        }
        foreach (var col in _details.Keys) col.Visibility = Visibility.Collapsed;
        var available = Math.Max(125, width - (int)lstProfiles.RowHeaderWidth - (int)SystemParameters.VerticalScrollBarWidth - 2);
        int delay = Math.Clamp((int)(available * .15), width < 430 ? 88 : 100, 145);
        int speed = width >= 470 ? Math.Clamp((int)(available * .22), 122, 264) : 0;
        int endpoint = inline ? 0 : Math.Clamp((int)(available * .31), 196, 450);
        void Show(DataGridColumn column, int size)
        {
            column.Visibility = size == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (size > 0) column.Width = new DataGridLength(size);
        }
        Show(aliasColumn, Math.Max(54, available - delay - speed - endpoint));
        Show(endpointColumn, endpoint);
        Show(delayColumn, delay);
        Show(speedColumn, speed);
    }

    #region Event

    public async Task ShareServer(string url)
    {
        var img = QRCodeWindowsUtils.GetQRCode(url);
        var dialog = new QrcodeView()
        {
            imgQrcode = { Source = img },
            txtContent = { Text = url },
        };

        await DialogHost.Show(dialog, "RootDialog");
    }

    public void RefreshServersBiz()
    {
        if (lstProfiles.SelectedIndex >= 0)
        {
            lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, null);
        }
    }

    private void LstProfiles_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
            ViewModel.SelectedProfiles = lstProfiles.SelectedItems.Cast<ProfileItemModel>().ToList();
            int count = ViewModel.SelectedProfiles.Count;
            testLabel.Text = count > 0 ? $"{ShellText.Test} ({count})" : ShellText.Test;
            speedLabel.Text = count > 0 ? $"{ShellText.Speed} ({count})" : ShellText.Speed;
        }
    }

    private void LstProfiles_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Header = $"{e.Row.GetIndex() + 1}";
    }

    private void LstProfiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridRow { Item: ProfileItemModel item } || ViewModel == null) return;
        e.Handled = true;
        if (_config.UiItem.DoubleClick2Activate)
        {
            _ = ViewModel.SetDefaultServer(item.IndexId);
        }
        else
        {
            ViewModel?.EditServerAsync();
        }
    }

    private void LstProfiles_ColumnHeader_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridColumnHeader colHeader || colHeader.TabIndex < 0 || colHeader.Column == null)
        {
            return;
        }

        var colName = (colHeader.Column as MyDGTextColumn)?.ExName ?? colHeader.Column.SortMemberPath;
        ViewModel?.SortServer(colName);
    }

    private void menuSelectAll_Click(object sender, RoutedEventArgs e)
    {
        lstProfiles.SelectAll();
    }

    private void LstProfiles_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.A:
                    menuSelectAll_Click(null, null);
                    e.Handled = true;
                    break;

                case Key.C:
                    ViewModel?.Export2ShareUrlAsync(false);
                    e.Handled = true;
                    break;

                case Key.D:
                    ViewModel?.EditServerAsync();
                    e.Handled = true;
                    break;

                case Key.F:
                    ViewModel?.ShareServerAsync();
                    e.Handled = true;
                    break;

                case Key.O:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Tcping);
                    e.Handled = true;
                    break;

                case Key.R:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Realping);
                    e.Handled = true;
                    break;

                case Key.T:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Speedtest);
                    e.Handled = true;
                    break;

                case Key.E:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Mixedtest);
                    e.Handled = true;
                    break;
            }
        }
        else if (Keyboard.Modifiers == ModifierKeys.None)
        {
            switch (e.Key)
            {
                case Key.Enter:
                    ViewModel?.SetDefaultServer();
                    e.Handled = true;
                    break;

                case Key.Delete:
                case Key.Back:
                    ViewModel?.RemoveServerAsync();
                    e.Handled = true;
                    break;

                case Key.T:
                    ViewModel?.MoveServer(EMove.Top);
                    e.Handled = true;
                    break;

                case Key.U:
                    ViewModel?.MoveServer(EMove.Up);
                    e.Handled = true;
                    break;

                case Key.D:
                    ViewModel?.MoveServer(EMove.Down);
                    e.Handled = true;
                    break;

                case Key.B:
                    ViewModel?.MoveServer(EMove.Bottom);
                    e.Handled = true;
                    break;

                case Key.Escape:
                    ViewModel?.ServerSpeedtestStop();
                    e.Handled = true;
                    break;
            }
        }
    }

    private void BtnAutofitColumnWidth_Click(object sender, RoutedEventArgs e)
    {
        AutofitColumnWidth();
    }

    private void AutofitColumnWidth()
    {
        try
        {
            if (!_showDetails) SwitchColumns(this, new RoutedEventArgs());
            foreach (var it in _details.Keys)
            {
                it.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    internal void FocusFilter()
    {
        txtServerFilter.Focus();
        txtServerFilter.SelectAll();
    }

    private void TxtServerFilter_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Return)
        {
            ViewModel?.RefreshServers();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (txtServerFilter.Text.Length > 0) txtServerFilter.Clear();
            else lstProfiles.Focus();
            e.Handled = true;
        }
    }

    #endregion Event

    #region UI

    private void RestoreUI()
    {
        try
        {
            var lvColumnItem = _config.UiItem.MainColumnItem.OrderBy(t => t.Index).ToList();
            var displayIndex = 0;
            foreach (var item in lvColumnItem)
            {
                foreach (var item2 in lstProfiles.Columns.OfType<MyDGTextColumn>())
                {
                    if (item2.ExName == item.Name)
                    {
                        if (item.Width < 0)
                        {
                            item2.Visibility = Visibility.Hidden;
                        }
                        else
                        {
                            item2.Width = item.Width;
                            item2.DisplayIndex = displayIndex++;
                        }
                        if (item.Name.StartsWith("to", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.Visibility = _config.GuiItem.EnableStatistics ? Visibility.Visible : Visibility.Hidden;
                        }
                        if (item.Name.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.Visibility = _config.SpeedTestItem.IPAPIUrl.IsNotEmpty() && !_config.UiItem.HideColumnIpInfo ? Visibility.Visible : Visibility.Hidden;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void StorageUI()
    {
        try
        {
            List<ColumnItem> lvColumnItem = [];
            foreach (var item2 in lstProfiles.Columns.OfType<MyDGTextColumn>())
            {
                var saved = _details[item2];
                lvColumnItem.Add(new()
                {
                    Name = item2.ExName,
                    Width = _showDetails
                        ? (int)(item2.Visibility == Visibility.Visible ? item2.ActualWidth : -1)
                        : saved.Visibility == Visibility.Visible ? (int)(saved.Width.IsAbsolute ? saved.Width.Value : double.IsFinite(saved.Width.DisplayValue) ? Math.Max(60, saved.Width.DisplayValue) : 100) : -1,
                    Index = item2.DisplayIndex
                });
            }
            _config.UiItem.MainColumnItem = lvColumnItem;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    #endregion UI

    #region Drag and Drop

    private Point startPoint = new();
    private int startIndex = -1;
    private ProfileItemModel? _dragCandidate;
    private readonly string formatData = "ProfileItemModel";

    /// <summary>
    /// Helper to search up the VisualTree
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="current"></param>
    /// <returns></returns>
    private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
    {
        do
        {
            if (current is T)
            {
                return (T)current;
            }
            current = current is FrameworkContentElement content
                ? content.Parent : VisualTreeHelper.GetParent(current);
        }
        while (current != null);
        return null;
    }

    private void LstProfiles_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragCandidate = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource)?.Item as ProfileItemModel;
        startPoint = e.GetPosition(null);
    }

    private void LstProfiles_MouseMove(object sender, MouseEventArgs e)
    {
        // Get the current mouse position
        var mousePos = e.GetPosition(null);
        var diff = startPoint - mousePos;

        if (e.LeftButton == MouseButtonState.Pressed &&
            (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                   Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance))
        {
            var candidate = _dragCandidate;
            _dragCandidate = null;
            if (candidate == null || lstProfiles.SelectedItems.Count != 1 || lstProfiles.SelectedItem != candidate) return;
            startIndex = lstProfiles.Items.IndexOf(candidate);
            if (startIndex < 0) return;
            try
            {
                var data = new DataObject(formatData, candidate);
                DragDrop.DoDragDrop(lstProfiles, data, DragDropEffects.Move);
            }
            finally { startIndex = -1; }
        }
    }

    private void LstProfiles_DragEnter(object sender, DragEventArgs e)
    {
        if (startIndex < 0 || !e.Data.GetDataPresent(formatData))
        {
            e.Effects = DragDropEffects.None;
        }
    }

    private void LstProfiles_Drop(object sender, DragEventArgs e)
    {
        if (startIndex >= 0 && startIndex < lstProfiles.Items.Count && e.Data.GetDataPresent(formatData) &&
            ReferenceEquals(e.Data.GetData(formatData), lstProfiles.Items[startIndex]))
        {
            // Get the drop Item destination
            if (sender is not DataGrid listView)
            {
                return;
            }

            var listViewItem = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource);
            if (listViewItem == null)
            {
                // Abort
                e.Effects = DragDropEffects.None;
                return;
            }
            // Find the data behind the Item
            var item = (ProfileItemModel)listView.ItemContainerGenerator.ItemFromContainer(listViewItem);
            if (item == null)
            {
                return;
            }
            // Move item into observable collection
            // (this will be automatically reflected to lstView.ItemsSource)
            e.Effects = DragDropEffects.Move;

            ViewModel?.MoveServerTo(startIndex, item);

            startIndex = -1;
        }
    }

    #endregion Drag and Drop
}
