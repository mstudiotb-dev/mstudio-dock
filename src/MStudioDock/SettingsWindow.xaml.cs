using System.Windows;
using MStudioDock.Models;
using MStudioDock.Services;

namespace MStudioDock;

public partial class SettingsWindow : Window
{
    private readonly DockConfig _cfg;
    public bool Saved { get; private set; }

    public SettingsWindow(DockConfig cfg)
    {
        InitializeComponent();
        _cfg = cfg;
        IconSizeSlider.Value = cfg.IconSize;
        MagnifySlider.Value = cfg.MagnifyScale;
        MagnifyOnCheck.IsChecked = cfg.MagnifyOn;
        GlassSlider.Value = cfg.GlassOpacity;
        DwmCheck.IsChecked = cfg.DwmAcrylic;
        AutoHideCheck.IsChecked = cfg.AutoHide;
        AutoStartCheck.IsChecked = AutoStartService.IsEnabled();
        PosBottom.IsChecked = cfg.Position == DockPosition.Bottom;
        PosLeft.IsChecked = cfg.Position == DockPosition.Left;
        PosRight.IsChecked = cfg.Position == DockPosition.Right;
        ShowClockCheck.IsChecked = cfg.ShowClock;
        ShowWeatherCheck.IsChecked = cfg.ShowWeather;
        ShowMusicCheck.IsChecked = cfg.ShowMusic;
        ShowStatsCheck.IsChecked = cfg.ShowStats;
        ShowPomodoroCheck.IsChecked = cfg.ShowPomodoro;
        ShowSearchCheck.IsChecked = cfg.ShowSearch;
        ShowClipboardCheck.IsChecked = cfg.ShowClipboard;
        ShowScreenshotCheck.IsChecked = cfg.ShowScreenshot;

        SaveButton.Click += (_, _) =>
        {
            _cfg.IconSize = (int)IconSizeSlider.Value;
            _cfg.MagnifyScale = MagnifySlider.Value;
            _cfg.MagnifyOn = MagnifyOnCheck.IsChecked == true;
            _cfg.GlassOpacity = GlassSlider.Value;
            _cfg.DwmAcrylic = DwmCheck.IsChecked == true;
            _cfg.AutoHide = AutoHideCheck.IsChecked == true;
            _cfg.Position = PosLeft.IsChecked == true ? DockPosition.Left
                : PosRight.IsChecked == true ? DockPosition.Right : DockPosition.Bottom;
            _cfg.ShowClock = ShowClockCheck.IsChecked == true;
            _cfg.ShowWeather = ShowWeatherCheck.IsChecked == true;
            _cfg.ShowMusic = ShowMusicCheck.IsChecked == true;
            _cfg.ShowStats = ShowStatsCheck.IsChecked == true;
            _cfg.ShowPomodoro = ShowPomodoroCheck.IsChecked == true;
            _cfg.ShowSearch = ShowSearchCheck.IsChecked == true;
            _cfg.ShowClipboard = ShowClipboardCheck.IsChecked == true;
            _cfg.ShowScreenshot = ShowScreenshotCheck.IsChecked == true;
            AutoStartService.SetEnabled(AutoStartCheck.IsChecked == true);
            Saved = true;
            Close();
        };
        CancelButton.Click += (_, _) => Close();
    }
}
