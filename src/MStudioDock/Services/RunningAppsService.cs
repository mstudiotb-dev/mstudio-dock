using System.Diagnostics;
using System.Windows.Threading;

namespace MStudioDock.Services;

/// <summary>1 ảnh chụp Process.GetProcesses mỗi 3 giây; chỉ phát sự kiện khi tập hợp tiến trình đổi.</summary>
public sealed class RunningAppsService
{
    public event Action? Changed;
    private HashSet<string> _running = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };

    public void Start()
    {
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        try
        {
            var now = await Task.Run(() =>
                Process.GetProcesses()
                    .Select(p => { try { return p.ProcessName.ToLowerInvariant(); } catch { return ""; } })
                    .Where(n => n.Length > 0)
                    .ToHashSet());
            if (!now.SetEquals(_running)) { _running = now; Changed?.Invoke(); }
        }
        catch (Exception ex) { Logger.Log("RunningApps lỗi: " + ex.Message); }
    }

    public bool IsRunning(string processName) =>
        !string.IsNullOrWhiteSpace(processName) && _running.Contains(processName.ToLowerInvariant());
}
