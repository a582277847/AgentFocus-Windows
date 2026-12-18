using System.Net;
using System.Text;
using System.Text.Json;
using CodexFocus.Core.Settings;

namespace CodexFocus.Windows.Services;

public sealed class LocalUiConfigServer : IDisposable
{
    public const string Prefix = "http://127.0.0.1:18923/";

    private readonly HttpListener listener = new();
    private readonly CancellationTokenSource cts = new();
    private readonly Func<AppSettings> getSettings;
    private readonly Action<string> log;
    private bool started;

    public LocalUiConfigServer(Func<AppSettings> getSettings, Action<string> log)
    {
        this.getSettings = getSettings;
        this.log = log;
    }

    public void Start()
    {
        if (started)
        {
            return;
        }

        try
        {
            listener.Prefixes.Add(Prefix);
            listener.Start();
            started = true;
            _ = Task.Run(() => ListenLoopAsync(cts.Token));
        }
        catch (Exception ex)
        {
            log($"本地画面同步服务启动失败（不影响主功能）：{ex.Message}");
        }
    }

    private async Task ListenLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && listener.IsListening)
        {
            try
            {
                var context = await listener.GetContextAsync().ConfigureAwait(false);
                HandleRequest(context);
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
            }
        }
    }

    private void HandleRequest(HttpListenerContext context)
    {
        try
        {
            var settings = getSettings();
            var payload = new
            {
                pureVideoMode = settings.DouyinPureVideoMode,
                customTitle = settings.DouyinCustomTitle,
                portrait = new
                {
                    rightScale = settings.PortraitUi.RightScale,
                    bottomScale = settings.PortraitUi.BottomScale,
                    ctrlScale = settings.PortraitUi.ControlScale,
                    danmuScale = settings.PortraitUi.DanmuScale
                },
                landscape = new
                {
                    rightScale = settings.LandscapeUi.RightScale,
                    bottomScale = settings.LandscapeUi.BottomScale,
                    ctrlScale = settings.LandscapeUi.ControlScale,
                    danmuScale = settings.LandscapeUi.DanmuScale
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var bytes = Encoding.UTF8.GetBytes(json);

            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers["Access-Control-Allow-Origin"] = "*";
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
        }
        catch
        {
        }
        finally
        {
            try
            {
                context.Response.Close();
            }
            catch
            {
            }
        }
    }

    public void Dispose()
    {
        cts.Cancel();
        try
        {
            if (listener.IsListening)
            {
                listener.Stop();
            }

            listener.Close();
        }
        catch
        {
        }

        cts.Dispose();
    }
}
