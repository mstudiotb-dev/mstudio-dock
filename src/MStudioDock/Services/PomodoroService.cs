using System.Media;
using System.Windows.Threading;

namespace MStudioDock.Services;

public sealed class PomodoroService
{
    public event Action<TimeSpan, bool>? Tick; // còn lại, đang chạy?
    public event Action<bool>? Completed;      // true = hết giờ tập trung, false = hết giờ nghỉ

    public TimeSpan FocusDuration { get; set; } = TimeSpan.FromMinutes(25);
    public TimeSpan BreakDuration { get; set; } = TimeSpan.FromMinutes(5);
    public bool IsRunning { get; private set; }
    public bool IsFocusPhase { get; private set; } = true;
    public TimeSpan Remaining { get; private set; }

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public PomodoroService()
    {
        Remaining = FocusDuration;
        _timer.Tick += (_, _) =>
        {
            Remaining -= TimeSpan.FromSeconds(1);
            if (Remaining <= TimeSpan.Zero)
            {
                bool wasFocus = IsFocusPhase;
                IsFocusPhase = !IsFocusPhase;
                Remaining = IsFocusPhase ? FocusDuration : BreakDuration;
                try { SystemSounds.Exclamation.Play(); } catch { }
                Completed?.Invoke(wasFocus);
            }
            Tick?.Invoke(Remaining, IsRunning);
        };
    }

    public void Start() { IsRunning = true; _timer.Start(); Tick?.Invoke(Remaining, true); }
    public void Pause() { IsRunning = false; _timer.Stop(); Tick?.Invoke(Remaining, false); }
    public void Toggle() { if (IsRunning) Pause(); else Start(); }
    public void Reset()
    {
        Pause(); IsFocusPhase = true; Remaining = FocusDuration;
        Tick?.Invoke(Remaining, false);
    }
}
