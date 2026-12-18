using Windows.Media.Control;

namespace CodexFocus.Windows.Windows;

public enum MediaPlaybackCheck
{
    Unknown,
    Playing,
    Paused
}

public sealed class WindowsMediaController
{
    public async Task<MediaPlaybackCheck> GetDouyinPlaybackStateAsync()
    {
        var session = await FindDouyinMediaSessionAsync().ConfigureAwait(false);
        if (session is null)
        {
            return MediaPlaybackCheck.Unknown;
        }

        var status = session.GetPlaybackInfo().PlaybackStatus;
        return status switch
        {
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => MediaPlaybackCheck.Playing,
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused => MediaPlaybackCheck.Paused,
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped => MediaPlaybackCheck.Paused,
            _ => MediaPlaybackCheck.Unknown
        };
    }

    public async Task<bool> TryPlayDouyinAsync()
    {
        var session = await FindDouyinMediaSessionAsync().ConfigureAwait(false);
        if (session is null)
        {
            return false;
        }

        var status = session.GetPlaybackInfo().PlaybackStatus;
        if (status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
        {
            return true;
        }

        return await session.TryPlayAsync();
    }

    public async Task<bool> TryPauseDouyinAsync()
    {
        var session = await FindDouyinMediaSessionAsync().ConfigureAwait(false);
        if (session is null)
        {
            return false;
        }

        var status = session.GetPlaybackInfo().PlaybackStatus;
        if (status is GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused
            or GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped)
        {
            return true;
        }

        return await session.TryPauseAsync();
    }

    private static async Task<GlobalSystemMediaTransportControlsSession?> FindDouyinMediaSessionAsync()
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            if (manager is null)
            {
                return null;
            }

            var sessions = manager.GetSessions();
            GlobalSystemMediaTransportControlsSession? edgeFallback = null;

            foreach (var session in sessions)
            {
                var appId = session.SourceAppUserModelId ?? "";
                var isDouyinApp = appId.Contains("douyin", StringComparison.OrdinalIgnoreCase);
                var isBrowser = appId.Contains("msedge", StringComparison.OrdinalIgnoreCase) ||
                                appId.Contains("edge", StringComparison.OrdinalIgnoreCase) ||
                                appId.Contains("chrome", StringComparison.OrdinalIgnoreCase);

                if (isDouyinApp)
                {
                    return session;
                }

                if (isBrowser)
                {
                    try
                    {
                        var props = await session.TryGetMediaPropertiesAsync();
                        var title = props?.Title ?? "";
                        var artist = props?.Artist ?? "";
                        if (title.Contains("抖音", StringComparison.OrdinalIgnoreCase) ||
                            artist.Contains("抖音", StringComparison.OrdinalIgnoreCase))
                        {
                            return session;
                        }
                    }
                    catch
                    {
                    }

                    edgeFallback ??= session;
                }
            }

            return edgeFallback;
        }
        catch
        {
            return null;
        }
    }
}
