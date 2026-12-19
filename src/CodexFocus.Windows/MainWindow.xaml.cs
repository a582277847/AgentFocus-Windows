using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows;
using CodexFocus.Windows.ViewModels;
using Forms = System.Windows.Forms;

namespace CodexFocus.Windows;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel viewModel;
    private readonly Forms.NotifyIcon trayIcon;
    private readonly DouyinPinOverlayWindow pinOverlay;
    private bool forceExit;

    public MainWindow()
    {
        InitializeComponent();
        viewModel = new MainWindowViewModel();
        DataContext = viewModel;

        trayIcon = CreateTrayIcon();
        pinOverlay = new DouyinPinOverlayWindow(
            () => viewModel.PinnedDouyinHandle,
            () => viewModel.DouyinAlwaysOnTop,
            () => viewModel.DouyinAlwaysOnTop = !viewModel.DouyinAlwaysOnTop);
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        Icon icon;
        try
        {
            var iconUri = new Uri("pack://application:,,,/Assets/AppIcon.ico");
            using var stream = System.Windows.Application.GetResourceStream(iconUri)?.Stream;
            icon = stream is not null ? new Icon(stream) : SystemIcons.Application;
        }
        catch
        {
            icon = SystemIcons.Application;
        }

        var menu = new Forms.ContextMenuStrip();
        var showMainItem = new Forms.ToolStripMenuItem("显示主窗口", null, (_, _) => Dispatcher.Invoke(RestoreFromTray));
        var toggleMonitorItem = new Forms.ToolStripMenuItem("监听中（点击暂停）", null, (_, _) => Dispatcher.Invoke(() => viewModel.ToggleMonitoring()));
        var toggleDouyinItem = new Forms.ToolStripMenuItem("隐藏/显示抖音小窗", null, (_, _) => Dispatcher.Invoke(() => viewModel.ToggleDouyinWindowVisibility()));
        var portraitItem = new Forms.ToolStripMenuItem("切换 9:16 竖屏", null, (_, _) => Dispatcher.Invoke(() => viewModel.SetPortraitRatioCommand.Execute(null)));
        var landscapeItem = new Forms.ToolStripMenuItem("切换 16:9 横屏", null, (_, _) => Dispatcher.Invoke(() => viewModel.SetLandscapeRatioCommand.Execute(null)));
        var lockRatioItem = new Forms.ToolStripMenuItem("拖动锁定比例", null, (_, _) => Dispatcher.Invoke(() => viewModel.DouyinAspectRatioLocked = !viewModel.DouyinAspectRatioLocked));
        var topmostItem = new Forms.ToolStripMenuItem("小窗置顶", null, (_, _) => Dispatcher.Invoke(() => viewModel.DouyinAlwaysOnTop = !viewModel.DouyinAlwaysOnTop));
        var monitorAgItem = new Forms.ToolStripMenuItem("监听 反重力", null, (_, _) => Dispatcher.Invoke(() => viewModel.MonitorAntigravity = !viewModel.MonitorAntigravity));
        var monitorCxItem = new Forms.ToolStripMenuItem("监听 GPT / Codex", null, (_, _) => Dispatcher.Invoke(() => viewModel.MonitorCodex = !viewModel.MonitorCodex));
        var monitorOrcaItem = new Forms.ToolStripMenuItem("监听 Orca", null, (_, _) => Dispatcher.Invoke(() => viewModel.MonitorOrca = !viewModel.MonitorOrca));
        var resetCloseItem = new Forms.ToolStripMenuItem("重置关闭提示", null, (_, _) => Dispatcher.Invoke(() => viewModel.CloseBehavior = "Ask"));
        var exitItem = new Forms.ToolStripMenuItem("退出程序", null, (_, _) => Dispatcher.Invoke(ExitApplication));

        menu.Items.Add(showMainItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(toggleMonitorItem);
        menu.Items.Add(monitorAgItem);
        menu.Items.Add(monitorCxItem);
        menu.Items.Add(monitorOrcaItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(toggleDouyinItem);
        menu.Items.Add(portraitItem);
        menu.Items.Add(landscapeItem);
        menu.Items.Add(lockRatioItem);
        menu.Items.Add(topmostItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(resetCloseItem);
        menu.Items.Add(exitItem);

        menu.Opening += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                toggleMonitorItem.Checked = viewModel.IsMonitoring;
                toggleMonitorItem.Text = viewModel.IsMonitoring ? "总监听已开启（点击暂停）" : "总监听已暂停（点击开启）";

                monitorAgItem.Checked = viewModel.MonitorAntigravity;
                monitorCxItem.Checked = viewModel.MonitorCodex;
                monitorOrcaItem.Checked = viewModel.MonitorOrca;

                var douyinVisible = viewModel.IsDouyinWindowVisible;
                toggleDouyinItem.Text = douyinVisible ? "隐藏抖音小窗" : "显示 / 打开抖音小窗";

                portraitItem.Checked = !viewModel.IsLandscapeMode;
                landscapeItem.Checked = viewModel.IsLandscapeMode;
                lockRatioItem.Checked = viewModel.DouyinAspectRatioLocked;
                topmostItem.Checked = viewModel.DouyinAlwaysOnTop;
            });
        };

        var notifyIcon = new Forms.NotifyIcon
        {
            Icon = icon,
            Text = "Agent Focus Windows（反重力 + GPT + Orca）",
            Visible = true,
            ContextMenuStrip = menu
        };
        notifyIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
        return notifyIcon;
    }

    public void BringToFront()
    {
        RestoreFromTray();
    }

    private void RestoreFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void MinimizeToTray()
    {
        Hide();
        trayIcon.BalloonTipTitle = "Agent Focus Windows";
        trayIcon.BalloonTipText = "已最小化到右下角托盘继续后台监听，双击图标可恢复窗口。";
        trayIcon.ShowBalloonTip(1800);
    }

    private void ExitApplication()
    {
        forceExit = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!forceExit)
        {
            if (viewModel.CloseBehavior == "MinimizeToTray")
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }

            if (viewModel.CloseBehavior == "Exit")
            {
                base.OnClosing(e);
                return;
            }

            var dialog = new CloseConfirmDialog { Owner = this };
            var confirmed = dialog.ShowDialog() == true;
            if (!confirmed)
            {
                e.Cancel = true;
                return;
            }

            if (dialog.RememberChoice)
            {
                viewModel.CloseBehavior = dialog.ShouldMinimizeToTray ? "MinimizeToTray" : "Exit";
            }

            if (dialog.ShouldMinimizeToTray)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        pinOverlay.StopTracking();
        viewModel.CloseDouyinWindowOnExit();
        trayIcon.Visible = false;
        trayIcon.Dispose();
        viewModel.Dispose();
        base.OnClosed(e);
    }
}
