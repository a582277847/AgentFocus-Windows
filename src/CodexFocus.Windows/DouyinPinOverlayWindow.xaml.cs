using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CodexFocus.Windows.Windows;
using MediaColor = System.Windows.Media.Color;

namespace CodexFocus.Windows;

public partial class DouyinPinOverlayWindow : Window
{
    private readonly Func<IntPtr> getDouyinHandle;
    private readonly Func<bool> getIsTopmost;
    private readonly Action toggleTopmost;
    private readonly DispatcherTimer syncTimer;
    private bool isHovered;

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
            Interval = TimeSpan.FromMilliseconds(60)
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
        var selfHandle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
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

        // Place right next to the minimize button on Edge app-mode title bar
        var targetLeft = (rect.Right / scaleX) - 174;
        var targetTop = (rect.Top / scaleY) + 3;

        if (Math.Abs(Left - targetLeft) > 0.5)
        {
            Left = targetLeft;
        }

        if (Math.Abs(Top - targetTop) > 0.5)
        {
            Top = targetTop;
        }

        UpdateVisualState(isTopmost);

        if (!IsVisible)
        {
            Show();
        }

        KeepAboveDouyin(selfHandle);
    }

    private void KeepAboveDouyin(IntPtr selfHandle)
    {
        if (selfHandle == IntPtr.Zero)
        {
            return;
        }

        // First ensure we are in the topmost band, then HWND_TOP (IntPtr.Zero) moves us
        // above any other topmost window (including the newly-topmost Douyin Edge window).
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
        if (isTopmost)
        {
            PinBorder.Background = new SolidColorBrush(isHovered
                ? MediaColor.FromRgb(29, 78, 216)
                : MediaColor.FromRgb(37, 99, 235));
            PinPath.Fill = new SolidColorBrush(Colors.White);
            PinBorder.ToolTip = "抖音小窗已置顶（点击取消置顶）";
        }
        else
        {
            PinBorder.Background = new SolidColorBrush(isHovered
                ? MediaColor.FromArgb(40, 0, 0, 0)
                : MediaColor.FromArgb(1, 255, 255, 255));
            PinPath.Fill = new SolidColorBrush(MediaColor.FromRgb(75, 85, 99));
            PinBorder.ToolTip = "点击置顶抖音小窗";
        }
    }

    private void PinBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        toggleTopmost();
        UpdateVisualState(getIsTopmost());
        var selfHandle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        KeepAboveDouyin(selfHandle);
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
}
