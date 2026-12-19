using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WpfBrush = System.Windows.Media.Brush;
using CodexFocus.Core.Settings;
using CodexFocus.Windows.Windows;
using Microsoft.Web.WebView2.Core;

namespace CodexFocus.Windows;

public partial class EmbeddedDouyinWindow : Window
{
    private const int TitleBarHeight = 30;
    private const int FrameHorizontalPadding = 12; // 1px border + 5px margin on left & right
    private const int FrameBottomPadding = 6;      // 1px border + 5px margin on bottom
    private const int WmSizing = 0x0214;
    private const int WmszLeft = 1;
    private const int WmszRight = 2;
    private const int WmszTop = 3;
    private const int WmszTopLeft = 4;
    private const int WmszTopRight = 5;
    private const int WmszBottom = 6;
    private const int WmszBottomLeft = 7;
    private const int WmszBottomRight = 8;

    private static readonly WpfBrush ActiveBadgeBg = CreateFrozenBrush("#2563EB");
    private static readonly WpfBrush TransparentBrush = System.Windows.Media.Brushes.Transparent;
    private static readonly WpfBrush ActiveFg = System.Windows.Media.Brushes.White;
    private static readonly WpfBrush InactiveFg = CreateFrozenBrush("#CBD5E1");

    private readonly AppSettings settings;
    private readonly Action<bool> onTopmostChanged;
    private readonly Action<bool> onPureModeChanged;
    private readonly Action<bool> onHideControlsChanged;
    private readonly Action<bool> onLockRatioChanged;
    private readonly Action<string> log;
    private bool webViewReady;
    private HwndSource? hwndSource;

    public EmbeddedDouyinWindow(
        AppSettings settings,
        Action<bool> onTopmostChanged,
        Action<bool> onPureModeChanged,
        Action<bool> onHideControlsChanged,
        Action<bool> onLockRatioChanged,
        Action<string> log)
    {
        InitializeComponent();
        this.settings = settings;
        this.onTopmostChanged = onTopmostChanged;
        this.onPureModeChanged = onPureModeChanged;
        this.onHideControlsChanged = onHideControlsChanged;
        this.onLockRatioChanged = onLockRatioChanged;
        this.log = log;

        ApplyWindowChromeState();
        ApplyTargetSize(settings.DouyinTargetWidth, settings.DouyinTargetHeight);
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    public IntPtr WindowHandle => new WindowInteropHelper(this).Handle;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        hwndSource = HwndSource.FromHwnd(WindowHandle);
        hwndSource?.AddHook(WndProc);

        try
        {
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CodexFocusWindows",
                "WebView2");
            Directory.CreateDirectory(userDataFolder);

            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await WebView.EnsureCoreWebView2Async(env);

            var core = WebView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;

            await core.AddScriptToExecuteOnDocumentCreatedAsync(BuildBootstrapScript());
            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (!string.IsNullOrWhiteSpace(args.Uri))
                {
                    core.Navigate(args.Uri);
                }
            };
            core.NavigationCompleted += async (_, _) =>
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                await PushUiSettingsAsync();
            };

            webViewReady = true;
            var initialUrl = AppSettings.NormalizeUrl(settings.MiniWindowUrl);
            core.Navigate(initialUrl);
            log($"已启动内置小窗：{initialUrl}");
        }
        catch (Exception ex)
        {
            LoadingText.Text = $"内置小窗初始化失败：{ex.Message}";
            log($"内置抖音小窗初始化失败：{ex.Message}");
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        hwndSource?.RemoveHook(WndProc);
        hwndSource = null;
        webViewReady = false;
    }

    public void NavigateTo(string url)
    {
        var normalized = AppSettings.NormalizeUrl(url);
        settings.MiniWindowUrl = normalized;
        if (webViewReady && WebView.CoreWebView2 is not null)
        {
            WebView.CoreWebView2.Navigate(normalized);
            log($"内置小窗已切换至：{normalized}");
        }
    }

    public void ApplyWindowChromeState()
    {
        var title = string.IsNullOrWhiteSpace(settings.DouyinCustomTitle)
            ? "带薪思考 · 灵感缓存区"
            : settings.DouyinCustomTitle.Trim();
        Title = title;
        TitleTextBlock.Text = title;
        Topmost = settings.DouyinAlwaysOnTop;

        PinButton.Background = settings.DouyinAlwaysOnTop ? ActiveBadgeBg : TransparentBrush;
        PinButton.Foreground = settings.DouyinAlwaysOnTop ? ActiveFg : InactiveFg;

        PureModeButton.Background = settings.DouyinPureVideoMode ? ActiveBadgeBg : TransparentBrush;
        PureModeButton.Foreground = settings.DouyinPureVideoMode ? ActiveFg : InactiveFg;

        HideControlsButton.Background = settings.DouyinHideControls ? ActiveBadgeBg : TransparentBrush;
        HideControlsButton.Foreground = settings.DouyinHideControls ? ActiveFg : InactiveFg;

        LockRatioButton.Background = settings.DouyinAspectRatioLocked ? ActiveBadgeBg : TransparentBrush;
        LockRatioButton.Foreground = settings.DouyinAspectRatioLocked ? ActiveFg : InactiveFg;
    }

    public void ApplyTargetSize(int videoWidth, int videoHeight)
    {
        Width = Math.Clamp(videoWidth + FrameHorizontalPadding, 240, 1200);
        Height = Math.Clamp(videoHeight + TitleBarHeight + FrameBottomPadding, 180, 1400);
        _ = PushUiSettingsAsync();
    }

    public async Task PushUiSettingsAsync()
    {
        ApplyWindowChromeState();
        if (!webViewReady || WebView.CoreWebView2 is null)
        {
            return;
        }

        var isLandscape = settings.DouyinAspectWidth > settings.DouyinAspectHeight;
        var profile = isLandscape ? settings.LandscapeUi : settings.PortraitUi;
        var right = profile.RightScale.ToString("0.00", CultureInfo.InvariantCulture);
        var bottom = profile.BottomScale.ToString("0.00", CultureInfo.InvariantCulture);
        var ctrl = profile.ControlScale.ToString("0.00", CultureInfo.InvariantCulture);
        var pure = settings.DouyinPureVideoMode ? "1" : "0";
        var hideCtrl = settings.DouyinHideControls ? "1" : "0";

        var js = $$"""
            (() => {
              const root = document.documentElement;
              root.style.setProperty('--dy-mini-right-scale', '{{right}}');
              root.style.setProperty('--dy-mini-bottom-scale', '{{bottom}}');
              root.style.setProperty('--dy-mini-ctrl-scale', '{{ctrl}}');
              if ('{{pure}}' === '1') root.setAttribute('data-dy-pure-mode', '1');
              else root.removeAttribute('data-dy-pure-mode');
              if ('{{hideCtrl}}' === '1') root.setAttribute('data-dy-hide-controls', '1');
              else root.removeAttribute('data-dy-hide-controls');
            })();
            """;

        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(js);
        }
        catch
        {
        }
    }

    public async Task<MediaPlaybackCheck> GetPlaybackStateAsync()
    {
        if (!webViewReady || WebView.CoreWebView2 is null)
        {
            return MediaPlaybackCheck.Unknown;
        }

        const string js = """
            (() => {
              const videos = Array.from(document.querySelectorAll('video'));
              if (!videos.length) return 'unknown';
              const playing = videos.some(v => !v.paused && !v.ended && v.readyState >= 2);
              if (playing) return 'playing';
              const paused = videos.some(v => v.paused && v.readyState >= 1);
              return paused ? 'paused' : 'unknown';
            })();
            """;

        try
        {
            var raw = await WebView.CoreWebView2.ExecuteScriptAsync(js);
            var value = JsonSerializer.Deserialize<string>(raw);
            return value switch
            {
                "playing" => MediaPlaybackCheck.Playing,
                "paused" => MediaPlaybackCheck.Paused,
                _ => MediaPlaybackCheck.Unknown
            };
        }
        catch
        {
            return MediaPlaybackCheck.Unknown;
        }
    }

    public async Task<bool> TryPlayAsync()
    {
        if (!webViewReady || WebView.CoreWebView2 is null)
        {
            return false;
        }

        const string js = """
            (() => {
              const videos = Array.from(document.querySelectorAll('video'));
              if (!videos.length) return false;
              const alreadyPlaying = videos.some(v => !v.paused && !v.ended && v.readyState >= 2);
              if (alreadyPlaying) return true;
              const cx = window.innerWidth / 2, cy = window.innerHeight / 2;
              let best = null, bestDist = Infinity;
              for (const v of videos) {
                const r = v.getBoundingClientRect();
                if (r.width < 50 || r.height < 50) continue;
                const d = Math.hypot((r.left + r.right) / 2 - cx, (r.top + r.bottom) / 2 - cy);
                if (d < bestDist) { bestDist = d; best = v; }
              }
              const target = best || videos[0];
              if (!target) return false;
              const p = target.play();
              if (p && p.catch) p.catch(() => {});
              return true;
            })();
            """;

        try
        {
            var raw = await WebView.CoreWebView2.ExecuteScriptAsync(js);
            return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> TryPauseAsync()
    {
        if (!webViewReady || WebView.CoreWebView2 is null)
        {
            return false;
        }

        const string js = """
            (() => {
              const videos = Array.from(document.querySelectorAll('video'));
              if (!videos.length) return false;
              let pausedAny = false;
              for (const v of videos) {
                if (!v.paused) { v.pause(); pausedAny = true; }
              }
              return pausedAny || videos.length > 0;
            })();
            """;

        try
        {
            var raw = await WebView.CoreWebView2.ExecuteScriptAsync(js);
            return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public async Task SendKeyAsync(string key, int keyCode)
    {
        if (!webViewReady || WebView.CoreWebView2 is null)
        {
            return;
        }

        var js = $$"""
            (() => {
              const opts = { key: '{{key}}', code: 'Key{{key.ToUpperInvariant()}}', keyCode: {{keyCode}}, which: {{keyCode}}, bubbles: true, cancelable: true };
              document.dispatchEvent(new KeyboardEvent('keydown', opts));
              document.dispatchEvent(new KeyboardEvent('keyup', opts));
            })();
            """;
        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(js);
        }
        catch
        {
        }
    }

    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        var next = !settings.DouyinAlwaysOnTop;
        settings.DouyinAlwaysOnTop = next;
        ApplyWindowChromeState();
        onTopmostChanged(next);
    }

    private void PureModeButton_Click(object sender, RoutedEventArgs e)
    {
        var next = !settings.DouyinPureVideoMode;
        settings.DouyinPureVideoMode = next;
        _ = PushUiSettingsAsync();
        onPureModeChanged(next);
    }

    private void HideControlsButton_Click(object sender, RoutedEventArgs e)
    {
        var next = !settings.DouyinHideControls;
        settings.DouyinHideControls = next;
        _ = PushUiSettingsAsync();
        onHideControlsChanged(next);
    }

    private void LockRatioButton_Click(object sender, RoutedEventArgs e)
    {
        var next = !settings.DouyinAspectRatioLocked;
        settings.DouyinAspectRatioLocked = next;
        ApplyWindowChromeState();
        onLockRatioChanged(next);
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (webViewReady && WebView.CanGoBack)
        {
            WebView.GoBack();
        }
    }

    private void ReloadButton_Click(object sender, RoutedEventArgs e)
    {
        if (webViewReady)
        {
            WebView.CoreWebView2?.Reload();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmSizing && settings.DouyinAspectRatioLocked && settings.DouyinAspectWidth > 0 && settings.DouyinAspectHeight > 0)
        {
            var rect = Marshal.PtrToStructure<NativeRect>(lParam);
            var dpi = VisualTreeHelper.GetDpi(this);
            var chromeW = (int)Math.Round(FrameHorizontalPadding * dpi.DpiScaleX);
            var chromeH = (int)Math.Round((TitleBarHeight + FrameBottomPadding) * dpi.DpiScaleY);
            var ratio = (double)settings.DouyinAspectWidth / settings.DouyinAspectHeight;

            var edge = wParam.ToInt32();
            var width = Math.Max(240, rect.Right - rect.Left);
            var height = Math.Max(180, rect.Bottom - rect.Top);

            if (edge is WmszTop or WmszBottom)
            {
                var videoH = Math.Max(120, height - chromeH);
                var targetW = (int)Math.Round(videoH * ratio) + chromeW;
                rect.Right = rect.Left + targetW;
            }
            else
            {
                var videoW = Math.Max(180, width - chromeW);
                var targetH = (int)Math.Round(videoW / ratio) + chromeH;
                if (edge is WmszTopLeft or WmszTopRight)
                {
                    rect.Top = rect.Bottom - targetH;
                }
                else
                {
                    rect.Bottom = rect.Top + targetH;
                }
            }

            Marshal.StructureToPtr(rect, lParam, true);
            handled = true;
            return new IntPtr(1);
        }

        return IntPtr.Zero;
    }

    private static WpfBrush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private static string BuildBootstrapScript()
    {
        var cssJson = JsonSerializer.Serialize(EmbeddedDouyinCss);
        return $$"""
            (() => {
              const CSS = {{cssJson}};
              const isDouyin = () => (location.hostname || '').toLowerCase().includes('douyin.com');
              function injectStyle() {
                if (!isDouyin() || !document.head || document.getElementById('dy-embedded-mini-style')) return;
                const style = document.createElement('style');
                style.id = 'dy-embedded-mini-style';
                style.textContent = CSS;
                document.head.appendChild(style);
              }
              function tagOverlayElements() {
                if (!isDouyin()) return;
                const vw = window.innerWidth, vh = window.innerHeight;
                if (vw > 760 && vh > 620) return;
                document.querySelectorAll('div,button,a,span').forEach(el => {
                  const r = el.getBoundingClientRect();
                  if (r.width === 0 || r.height === 0) return;
                  const isSquare = Math.abs(r.width - r.height) <= 14;
                  const cls = typeof el.className === 'string' ? el.className.toLowerCase() : '';
                  const isTopLeftClose = r.left < 120 && r.top < 120 && r.width >= 24 && r.width <= 120 && isSquare
                    && (el.querySelector('svg') || cls.includes('close'))
                    && (el.innerText || '').trim().length <= 1;
                  if (isTopLeftClose) {
                    el.setAttribute('data-dy-mini-close', '1');
                  } else if (r.right > vw - 24 && r.top < 90 && r.width <= 130 && r.height <= 46 && (el.innerText || '').includes('消息')) {
                    el.setAttribute('data-dy-mini-msg', '1');
                  }
                });
              }
              let timer = null;
              function schedule() {
                if (timer) return;
                timer = setTimeout(() => { timer = null; injectStyle(); tagOverlayElements(); }, 180);
              }
              if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', () => { injectStyle(); tagOverlayElements(); });
              } else {
                injectStyle();
                tagOverlayElements();
              }
              new MutationObserver(schedule).observe(document.documentElement, { childList: true, subtree: true });
              window.addEventListener('resize', schedule);
            })();
            """;
    }

    private const string EmbeddedDouyinCss = """
        @media (max-width: 620px), (max-height: 520px) {
          .positionBox,
          [data-dy-mini-right="1"] {
            transform: scale(var(--dy-mini-right-scale, 0.58)) !important;
            transform-origin: right bottom !important;
            opacity: 0.82 !important;
            transition: opacity 0.15s ease, transform 0.12s ease !important;
          }
          .positionBox:hover,
          [data-dy-mini-right="1"]:hover {
            opacity: 1 !important;
          }
          .player-position-box-bottom,
          #video-info-wrap,
          [data-dy-mini-bottom="1"] {
            transform: scale(var(--dy-mini-bottom-scale, 0.68)) !important;
            transform-origin: left bottom !important;
            opacity: 0.85 !important;
            transition: opacity 0.15s ease, transform 0.12s ease !important;
          }
          .player-position-box-bottom:hover,
          #video-info-wrap:hover,
          [data-dy-mini-bottom="1"]:hover {
            opacity: 1 !important;
          }
          xg-controls,
          [data-dy-mini-controls="1"] {
            transform: scale(var(--dy-mini-ctrl-scale, 0.68)) !important;
            transform-origin: center bottom !important;
            transition: opacity 0.15s ease, transform 0.12s ease !important;
          }
          [data-dy-mini-close="1"] {
            transform: scale(0.36) !important;
            transform-origin: left top !important;
            opacity: 0.25 !important;
            transition: opacity 0.15s ease, transform 0.15s ease !important;
          }
          [data-dy-mini-close="1"]:hover {
            transform: scale(0.58) !important;
            opacity: 0.95 !important;
          }
          [data-dy-mini-msg="1"] {
            transform: scale(0.55) !important;
            transform-origin: right top !important;
            opacity: 0.2 !important;
            transition: opacity 0.15s ease !important;
          }
          [data-dy-mini-msg="1"]:hover {
            opacity: 0.95 !important;
          }
        }
        html[data-dy-pure-mode="1"] .positionBox,
        html[data-dy-pure-mode="1"] .immersive-player-switch-on-hide-interaction-area,
        html[data-dy-pure-mode="1"] .player-position-box-bottom,
        html[data-dy-pure-mode="1"] #video-info-wrap,
        html[data-dy-pure-mode="1"] [data-e2e="video-info"],
        html[data-dy-pure-mode="1"] .danmu,
        html[data-dy-pure-mode="1"] xg-danmu,
        html[data-dy-pure-mode="1"] .xgplayer-danmu,
        html[data-dy-pure-mode="1"] [data-e2e="video-switch-prev-arrow"],
        html[data-dy-pure-mode="1"] [data-e2e="video-switch-next-arrow"],
        html[data-dy-pure-mode="1"] [data-e2e="douyin-navigation"],
        html[data-dy-pure-mode="1"] [data-dy-mini-right="1"],
        html[data-dy-pure-mode="1"] [data-dy-mini-bottom="1"],
        html[data-dy-pure-mode="1"] [data-dy-mini-close="1"],
        html[data-dy-pure-mode="1"] [data-dy-mini-msg="1"] {
          opacity: 0 !important;
          visibility: hidden !important;
          pointer-events: none !important;
        }
        html[data-dy-pure-mode="1"] xg-controls,
        html[data-dy-pure-mode="1"] [data-dy-mini-controls="1"] {
          opacity: 0 !important;
          transition: opacity 0.2s ease !important;
        }
        html[data-dy-pure-mode="1"] xg-controls:hover,
        html[data-dy-pure-mode="1"] [data-dy-mini-controls="1"]:hover {
          opacity: 0.92 !important;
        }
        html[data-dy-hide-controls="1"] xg-controls,
        html[data-dy-hide-controls="1"] [data-dy-mini-controls="1"] {
          display: none !important;
        }
        @media (max-height: 500px) and (orientation: landscape) {
          html, body, #root, #douyin-right-container, #slidelist, .slider-video, .xgplayer, [data-e2e="feed-active-video"] {
            min-height: 0 !important;
            max-height: 100vh !important;
            overflow: hidden !important;
          }
          #douyin-header, [data-e2e="douyin-header"], header {
            display: none !important;
            height: 0 !important;
            min-height: 0 !important;
          }
          .xgplayer, xg-video-container {
            height: 100vh !important;
            max-height: 100vh !important;
            min-height: 0 !important;
            width: 100% !important;
            top: 0 !important;
            margin: 0 !important;
            padding: 0 !important;
          }
          xg-video-container video {
            width: 100% !important;
            height: 100% !important;
            max-height: 100vh !important;
            object-fit: contain !important;
            object-position: center center !important;
          }
          .positionBox, [data-dy-mini-right="1"] {
            bottom: 36px !important;
            top: auto !important;
            transform-origin: right bottom !important;
          }
        }
        """;
}
