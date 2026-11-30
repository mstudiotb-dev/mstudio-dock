using System.Windows;
using System.Windows.Threading;

namespace MStudioDock.Services;

/// <summary>Lịch sử clipboard (chữ), tối đa 30 mục, kiểm tra trên UI thread mỗi 800ms.</summary>
public sealed class ClipboardService
{
    public event Action? Changed;
    public List<string> History { get; } = new();

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(800) };
    private string _last = "";

    public void Start()
    {
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    private void Poll()
    {
        try
        {
            if (!Clipboard.ContainsText()) return;
            string text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || text == _last) return;
            _last = text;
            History.Remove(text);
            History.Insert(0, text);
            if (History.Count > 30) History.RemoveRange(30, History.Count - 30);
            Changed?.Invoke();
        }
        catch { /* clipboard đang bị app khác giữ thì bỏ qua lượt này */ }
    }

    public void Copy(string text)
    {
        try { Clipboard.SetText(text); _last = text; }
        catch (Exception ex) { Logger.Log("Clipboard Copy lỗi: " + ex.Message); }
    }

    public void Clear() { History.Clear(); Changed?.Invoke(); }
}
