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
        menu.Items.Add("显示主窗口", null, (_, _) => Dispatcher.Invoke(RestoreFromTray));
        menu.Items.Add("重置关闭提示", null, (_, _) => Dispatcher.Invoke(() => viewModel.CloseBehavior = "Ask"));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出程序", null, (_, _) => Dispatcher.Invoke(ExitApplication));

        var notifyIcon = new Forms.NotifyIcon
        {
            Icon = icon,
            Text = "Agent Focus Windows（反重力 + GPT）",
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
