using Windows.Media.Control;

namespace MStudioDock.Services;

/// <summary>Nhạc đang phát qua Windows Media Session (Spotify, trình duyệt, MstudioTB Music...).</summary>
public sealed class MediaService
{
    public event Action? Changed;
    public string Title { get; private set; } = "";
    public string Artist { get; private set; } = "";
    public bool IsPlaying { get; private set; }
    public bool HasSession => _session != null;

    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;

    public async Task InitAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += async (_, _) => await AttachAsync();
            await AttachAsync();
        }
        catch (Exception ex) { Logger.Log("Media session không dùng được: " + ex.Message); }
    }

    private async Task AttachAsync()
    {
        try
        {
            if (_session != null)
            {
                _session.MediaPropertiesChanged -= OnMediaPropsChanged;
                _session.PlaybackInfoChanged -= OnPlaybackChanged;
            }
            _session = _manager?.GetCurrentSession();
            if (_session != null)
            {
                _session.MediaPropertiesChanged += OnMediaPropsChanged;
                _session.PlaybackInfoChanged += OnPlaybackChanged;
            }
            await RefreshAsync();
        }
        catch (Exception ex) { Logger.Log("Media Attach lỗi: " + ex.Message); }
    }

    private async void OnMediaPropsChanged(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => await RefreshAsync();
    private async void OnPlaybackChanged(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => await RefreshAsync();

    private async Task RefreshAsync()
    {
        try
        {
            if (_session == null) { Title = ""; Artist = ""; IsPlaying = false; Changed?.Invoke(); return; }
            var props = await _session.TryGetMediaPropertiesAsync();
            Title = props?.Title ?? "";
            Artist = props?.Artist ?? "";
            var info = _session.GetPlaybackInfo();
            IsPlaying = info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            Changed?.Invoke();
        }
        catch (Exception ex) { Logger.Log("Media Refresh lỗi: " + ex.Message); }
    }

    public async Task PlayPauseAsync()
    {
        try { if (_session != null) await _session.TryTogglePlayPauseAsync(); await RefreshAsync(); }
        catch (Exception ex) { Logger.Log("PlayPause lỗi: " + ex.Message); }
    }

    public async Task NextAsync()
    {
        try { if (_session != null) await _session.TrySkipNextAsync(); await RefreshAsync(); }
        catch (Exception ex) { Logger.Log("Next lỗi: " + ex.Message); }
    }

    public async Task PreviousAsync()
    {
        try { if (_session != null) await _session.TrySkipPreviousAsync(); await RefreshAsync(); }
        catch (Exception ex) { Logger.Log("Previous lỗi: " + ex.Message); }
    }
}
