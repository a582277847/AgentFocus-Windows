using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CodexFocus.Windows.Windows;
using MediaColor = System.Windows.Media.Color;

namespace CodexFocus.Windows;

public partial class DouyinPinOverlayWindow : Window
{
    private static readonly SolidColorBrush PinnedBg = Freeze(new SolidColorBrush(MediaColor.FromRgb(37, 99, 235)));
    private static readonly SolidColorBrush PinnedHoverBg = Freeze(new SolidColorBrush(MediaColor.FromRgb(29, 78, 216)));
    private static readonly SolidColorBrush UnpinnedBg = Freeze(new SolidColorBrush(MediaColor.FromArgb(1, 255, 255, 255)));
    private static readonly SolidColorBrush UnpinnedHoverBg = Freeze(new SolidColorBrush(MediaColor.FromArgb(40, 0, 0, 0)));
    private static readonly SolidColorBrush WhiteBrush = Freeze(new SolidColorBrush(Colors.White));
    private static readonly SolidColorBrush GrayBrush = Freeze(new SolidColorBrush(MediaColor.FromRgb(75, 85, 99)));

    private readonly Func<IntPtr> getDouyinHandle;
    private readonly Func<bool> getIsTopmost;
    private readonly Action toggleTopmost;
    private readonly DispatcherTimer syncTimer;
    private bool isHovered;
    private bool? renderedTopmost;
    private bool? renderedHovered;
    private IntPtr lastForeground;
    private IntPtr lastTargetHandle;

    public DouyinPinOverlayWindow(
        Func<IntPtr> getDouyinHandle,
        Func<bool> getIsTopmost,
        Action toggleTopmost)
    {
        InitializeComponent();
        this.getDouyinHandle = getDouyinHandle;
        this.getIsTopmost = getIsTopmost;
        this.toggleTopmost = toggleTopmost;

        syncTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(80)
        };
        syncTimer.Tick += SyncTimer_Tick;
        syncTimer.Start();
    }

    public void StopTracking()
    {
        syncTimer.Stop();
        Close();
    }

    private void SyncTimer_Tick(object? sender, EventArgs e)
    {
        var handle = getDouyinHandle();
        if (handle == IntPtr.Zero ||
            !NativeMethods.IsWindowVisible(handle) ||
            NativeMethods.IsIconic(handle) ||
            NativeMethods.IsZoomed(handle) ||
            !NativeMethods.GetWindowRect(handle, out var rect) ||
            rect.Width < 200 ||
            rect.Height < 100)
        {
            if (IsVisible)
            {
                Hide();
            }

            return;
        }

        var isTopmost = getIsTopmost();
        var foreground = NativeMethods.GetForegroundWindow();
        var selfHandle = new WindowInteropHelper(this).Handle;
        var shouldShow = isTopmost || foreground == handle || (selfHandle != IntPtr.Zero && foreground == selfHandle);

        if (!shouldShow)
        {
            if (IsVisible)
            {
                Hide();
            }

            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var scaleX = dpi.DpiScaleX <= 0 ? 1.0 : dpi.DpiScaleX;
        var scaleY = dpi.DpiScaleY <= 0 ? 1.0 : dpi.DpiScaleY;

        var targetLeft = (rect.Right / scaleX) - 174;
        var targetTop = (rect.Top / scaleY) + 3;
        var moved = Math.Abs(Left - targetLeft) > 0.5 || Math.Abs(Top - targetTop) > 0.5;
        if (moved)
        {
            Left = targetLeft;
            Top = targetTop;
        }

        var stateChanged = renderedTopmost != isTopmost || renderedHovered != isHovered;
        if (stateChanged)
        {
            UpdateVisualState(isTopmost);
        }

        var justShown = !IsVisible;
        if (justShown)
        {
            Show();
        }

        if (justShown || stateChanged || moved || foreground != lastForeground || handle != lastTargetHandle)
        {
            lastForeground = foreground;
            lastTargetHandle = handle;
            KeepAboveDouyin(selfHandle);
        }
    }

    private static void KeepAboveDouyin(IntPtr selfHandle)
    {
        if (selfHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.SetWindowPos(
            selfHandle,
            NativeMethods.HwndTopMost,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
        NativeMethods.SetWindowPos(
            selfHandle,
            IntPtr.Zero,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
    }

    private void UpdateVisualState(bool isTopmost)
    {
        renderedTopmost = isTopmost;
        renderedHovered = isHovered;

        if (isTopmost)
        {
            PinBorder.Background = isHovered ? PinnedHoverBg : PinnedBg;
            PinPath.Fill = WhiteBrush;
            PinBorder.ToolTip = "抖音小窗已置顶（点击取消置顶）";
        }
        else
        {
            PinBorder.Background = isHovered ? UnpinnedHoverBg : UnpinnedBg;
            PinPath.Fill = GrayBrush;
            PinBorder.ToolTip = "点击置顶抖音小窗";
        }
    }

    private void PinBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        toggleTopmost();
        UpdateVisualState(getIsTopmost());
        KeepAboveDouyin(new WindowInteropHelper(this).Handle);
    }

    private void PinBorder_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        isHovered = true;
        UpdateVisualState(getIsTopmost());
    }

    private void PinBorder_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        isHovered = false;
        UpdateVisualState(getIsTopmost());
    }

    private static SolidColorBrush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }
}
