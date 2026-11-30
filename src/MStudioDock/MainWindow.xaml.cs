using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using MStudioDock.Models;
using MStudioDock.Services;

namespace MStudioDock;

public partial class MainWindow : Window
{
    private readonly ConfigService _configService = new();
    private DockConfig Cfg => _configService.Config;

    private readonly WeatherService _weather = new();
    private readonly MediaService _media = new();
    private readonly SystemStatsService _stats = new();
    private readonly PomodoroService _pomodoro = new();
    private readonly SearchService _search = new();
    private readonly ClipboardService _clipboard = new();
    private readonly RunningAppsService _running = new();

    private System.Windows.Forms.NotifyIcon? _tray;

    private TextBlock? _clockText;
    private TextBlock? _weatherText;
    private TextBlock? _musicTitle;
    private Button? _playButton;
    private TextBlock? _statsText;
    private Button? _pomodoroButton;

    private readonly List<(FrameworkElement El, ScaleTransform Scale)> _magnifyItems = new();
    private readonly Dictionary<AppItem, Ellipse> _runningDots = new();
    private Point _mousePos;
    private bool _mouseInside;
    private DateTime _lastRender = DateTime.MinValue;
    private int _lastClockMinute = -1;
    private Point _dragStart;
    private bool _hidden;

    private static readonly string[] GroupColors = { "#FF22D3EE", "#FFE879F9", "#FFF59E0B", "#FF34D399" };

    public MainWindow()
    {
        InitializeComponent();
        _configService.Load();

        Loaded += async (_, _) =>
        {
            BuildDock();
            ApplyPosition();
            SetupTray();
            DwmService.SetAcrylic(this, Cfg.DwmAcrylic);
            _stats.Start();
            _clipboard.Start();
            _running.Start();
            await _media.InitAsync();
            await _search.BuildIndexAsync();
            await _weather.RefreshAsync(force: true);
        };

        // Đồng hồ: chỉ cập nhật chữ khi phút đổi
        var clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        clockTimer.Tick += (_, _) => UpdateClock();
        clockTimer.Start();

        // Thời tiết: làm mới mỗi 30 phút (service tự cache)
        var weatherTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
        weatherTimer.Tick += async (_, _) => await _weather.RefreshAsync();
        weatherTimer.Start();

        _weather.Updated += info => Dispatcher.Invoke(() =>
        {
            if (_weatherText != null)
                _weatherText.Text = info == null ? "Thái Bình —" : $"Thái Bình {info.TempC:0}°C · {info.Text}";
        });
        _media.Changed += () => Dispatcher.Invoke(UpdateMusic);
        _stats.Updated += (cpu, ram, gpu) => Dispatcher.Invoke(() =>
        {
            if (_statsText != null)
                _statsText.Text = gpu.HasValue ? $"CPU {cpu}%  RAM {ram}%  GPU {gpu}%" : $"CPU {cpu}%  RAM {ram}%";
        });
        _pomodoro.Tick += (remain, running) => Dispatcher.Invoke(() =>
        {
            if (_pomodoroButton != null)
                _pomodoroButton.Content = $"{remain:mm\\:ss}{(running ? " ⏸" : " ▶")}";
        });
        _pomodoro.Completed += wasFocus => Dispatcher.Invoke(() =>
            _tray?.ShowBalloonTip(4000, "MStudio Dock",
                wasFocus ? "Hết 25 phút tập trung — nghỉ 5 phút nhé anh!" : "Hết giờ nghỉ — quay lại làm việc nào!",
                System.Windows.Forms.ToolTipIcon.Info));
        _running.Changed += () => Dispatcher.Invoke(UpdateRunningDots);
        _clipboard.Changed += () => Dispatcher.Invoke(RefreshClipboardList);

        MouseMove += (_, e) => { _mousePos = e.GetPosition(DockPanel); _mouseInside = true; };
        MouseEnter += (_, _) => { _mouseInside = true; if (_hidden) ShowDock(); };
        MouseLeave += (_, _) => { _mouseInside = false; ResetMagnify(); if (Cfg.AutoHide) HideDock(); };

        // Phóng to icon theo khung hình (tối đa ~60fps), không vẽ lại canvas mỗi mousemove
        CompositionTarget.Rendering += OnRendering;

        SizeChanged += (_, _) => ApplyPosition();

        SearchBox.TextChanged += (_, _) => RefreshSearchResults();
        SearchResults.MouseDoubleClick += (_, _) => LaunchSearchSelection();
        ClipboardList.MouseDoubleClick += (_, _) =>
        {
            int idx = ClipboardList.SelectedIndex;
            if (idx >= 0 && idx < _clipboard.History.Count)
            {
                _clipboard.Copy(_clipboard.History[idx]); // copy bản đầy đủ, không phải chữ hiển thị rút gọn
                ClipboardPopup.IsOpen = false;
            }
        };
    }

    // ------------------------------------------------------------------ Dock UI
    public void BuildDock()
    {
        DockPanel.Children.Clear();
        _magnifyItems.Clear();
        _runningDots.Clear();
        DockPanel.Orientation = Cfg.Position == DockPosition.Bottom ? Orientation.Horizontal : Orientation.Vertical;
        DockBorder.Opacity = Cfg.GlassOpacity;

        if (Cfg.ShowClock) DockPanel.Children.Add(MakeClockWidget());
        if (Cfg.ShowWeather) DockPanel.Children.Add(MakeWeatherWidget());
        AddSeparator();

        // Nhóm app (folder) mở popover
        for (int i = 0; i < Cfg.Groups.Count; i++)
        {
            string group = Cfg.Groups[i];
            var apps = Cfg.Apps.Where(a => a.Group == group).ToList();
            if (apps.Count > 0) DockPanel.Children.Add(MakeGroupButton(group, apps, GroupColors[i % GroupColors.Length]));
        }
        // App không thuộc nhóm nào
        foreach (var app in Cfg.Apps.Where(a => string.IsNullOrEmpty(a.Group)))
            DockPanel.Children.Add(MakeAppButton(app));

        AddSeparator();
        if (Cfg.ShowMusic) DockPanel.Children.Add(MakeMusicWidget());
        if (Cfg.ShowStats) DockPanel.Children.Add(MakeStatsWidget());
        if (Cfg.ShowPomodoro) DockPanel.Children.Add(MakePomodoroWidget());
        if (Cfg.ShowSearch) DockPanel.Children.Add(MakeToolButton("🔍", "Tìm file / app", () =>
        {
            RefreshSearchResults(); SearchPopup.IsOpen = true; SearchBox.Focus();
        }));
        if (Cfg.ShowClipboard) DockPanel.Children.Add(MakeToolButton("📋", "Clipboard", () =>
        {
            RefreshClipboardList(); ClipboardPopup.IsOpen = true;
        }));
        if (Cfg.ShowScreenshot) DockPanel.Children.Add(MakeToolButton("📸", "Chụp màn hình", async () => await TakeScreenshotAsync()));
        DockPanel.Children.Add(MakeToolButton("⚙", "Cài đặt MStudio Dock", OpenSettings));

        DockBorder.ContextMenu = BuildDockContextMenu();
        UpdateClock(force: true);
        UpdateMusic();
        UpdateRunningDots();
    }

    private void AddSeparator()
    {
        var sep = new Border
        {
            Width = Cfg.Position == DockPosition.Bottom ? 1 : 24,
            Height = Cfg.Position == DockPosition.Bottom ? 36 : 1,
            Margin = new Thickness(6),
            Background = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255))
        };
        DockPanel.Children.Add(sep);
    }

    private FrameworkElement MakeClockWidget()
    {
        _clockText = new TextBlock { Foreground = Brushes.White, FontSize = 13, TextAlignment = TextAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
        return _clockText;
    }

    private FrameworkElement MakeWeatherWidget()
    {
        _weatherText = new TextBlock { Foreground = Brushes.White, FontSize = 12, Text = "Thái Bình —", Margin = new Thickness(6, 0, 6, 0) };
        return _weatherText;
    }

    private FrameworkElement MakeStatsWidget()
    {
        _statsText = new TextBlock { Foreground = Brushes.White, FontSize = 11, Text = "CPU —  RAM —", Margin = new Thickness(6, 0, 6, 0) };
        return _statsText;
    }

    private FrameworkElement MakeMusicWidget()
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) };
        _musicTitle = new TextBlock
        {
            Foreground = Brushes.White, FontSize = 11, MaxWidth = 150,
            TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
        };
        var prev = SmallButton("⏮", async () => await _media.PreviousAsync());
        _playButton = SmallButton("▶", async () => await _media.PlayPauseAsync());
        var next = SmallButton("⏭", async () => await _media.NextAsync());
        panel.Children.Add(_musicTitle);
        panel.Children.Add(prev);
        panel.Children.Add(_playButton);
        panel.Children.Add(next);
        return panel;
    }

    private FrameworkElement MakePomodoroWidget()
    {
        _pomodoroButton = SmallButton("25:00 ▶", () => _pomodoro.Toggle());
        _pomodoroButton.ToolTip = "Hẹn giờ tập trung 25 phút — chuột phải để đặt lại";
        _pomodoroButton.MouseRightButtonUp += (_, _) => _pomodoro.Reset();
        return _pomodoroButton;
    }

    private Button SmallButton(string text, Action onClick)
    {
        var b = new Button
        {
            Content = text, Foreground = Brushes.White, Background = Brushes.Transparent,
            BorderThickness = new Thickness(0), Padding = new Thickness(5, 2, 5, 2), Cursor = Cursors.Hand
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    private FrameworkElement MakeToolButton(string glyph, string tooltip, Action onClick)
    {
        var b = new Button
        {
            Content = glyph, FontSize = 20, Foreground = Brushes.White, Background = Brushes.Transparent,
            BorderThickness = new Thickness(0), Width = Cfg.IconSize, Height = Cfg.IconSize,
            Cursor = Cursors.Hand, ToolTip = tooltip
        };
        b.Click += (_, _) => onClick();
        RegisterMagnify(b);
        return b;
    }

    private FrameworkElement MakeGroupButton(string group, List<AppItem> apps, string colorHex)
    {
        var color = (Color)ColorConverter.ConvertFromString(colorHex);
        var grid = new Grid { Width = Cfg.IconSize, Height = Cfg.IconSize, Cursor = Cursors.Hand, ToolTip = group };
        grid.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = new LinearGradientBrush(color, Colors.Transparent, 45),
            BorderBrush = new SolidColorBrush(color), BorderThickness = new Thickness(1.2)
        });
        grid.Children.Add(new TextBlock
        {
            Text = group, Foreground = Brushes.White, FontSize = 10, FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap
        });
        grid.MouseLeftButtonUp += (_, _) =>
        {
            GroupPanel.Children.Clear();
            foreach (var app in apps) GroupPanel.Children.Add(MakeAppButton(app));
            GroupPopup.IsOpen = true;
        };
        RegisterMagnify(grid);
        return grid;
    }

    private FrameworkElement MakeAppButton(AppItem app)
    {
        var grid = new Grid { Width = Cfg.IconSize, Height = Cfg.IconSize + 8, Cursor = Cursors.Hand, ToolTip = app.Name, AllowDrop = true };
        var img = new Image { Source = IconService.GetIcon(app), Width = Cfg.IconSize, Height = Cfg.IconSize, VerticalAlignment = VerticalAlignment.Top };
        var dot = new Ellipse
        {
            Width = 6, Height = 6, Fill = Brushes.White, Visibility = Visibility.Hidden,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom
        };
        grid.Children.Add(img);
        grid.Children.Add(dot);
        _runningDots[app] = dot;

        grid.MouseLeftButtonUp += (_, _) => LaunchApp(app);
        grid.ContextMenu = BuildAppContextMenu(app);

        // Kéo-thả sắp xếp
        grid.MouseLeftButtonDown += (_, e) => _dragStart = e.GetPosition(null);
        grid.MouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _dragStart.X) < 6 && Math.Abs(pos.Y - _dragStart.Y) < 6) return;
            DragDrop.DoDragDrop(grid, app, DragDropEffects.Move);
        };
        grid.Drop += (_, e) =>
        {
            if (e.Data.GetData(typeof(AppItem)) is AppItem dragged && dragged != app)
            {
                int from = Cfg.Apps.IndexOf(dragged), to = Cfg.Apps.IndexOf(app);
                if (from >= 0 && to >= 0)
                {
                    Cfg.Apps.RemoveAt(from);
                    Cfg.Apps.Insert(to, dragged);
                    _configService.Save();
                    BuildDock();
                }
            }
        };

        RegisterMagnify(grid);
        return grid;
    }

    private ContextMenu BuildAppContextMenu(AppItem app)
    {
        var menu = new ContextMenu();
        var open = new MenuItem { Header = "Mở " + app.Name };
        open.Click += (_, _) => LaunchApp(app);
        var remove = new MenuItem { Header = "Xoá khỏi Dock" };
        remove.Click += (_, _) => { Cfg.Apps.Remove(app); _configService.Save(); BuildDock(); };
        menu.Items.Add(open);
        menu.Items.Add(remove);
        return menu;
    }

    private ContextMenu BuildDockContextMenu()
    {
        var menu = new ContextMenu();
        var add = new MenuItem { Header = "Thêm ứng dụng…" };
        add.Click += (_, _) => AddApp();
        var settings = new MenuItem { Header = "Cài đặt…" };
        settings.Click += (_, _) => OpenSettings();
        var autoStart = new MenuItem { Header = "Khởi động cùng Windows", IsCheckable = true, IsChecked = AutoStartService.IsEnabled() };
        autoStart.Click += (_, _) => AutoStartService.SetEnabled(autoStart.IsChecked);
        var exit = new MenuItem { Header = "Thoát MStudio Dock" };
        exit.Click += (_, _) => Close();
        menu.Items.Add(add);
        menu.Items.Add(settings);
        menu.Items.Add(autoStart);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        return menu;
    }

    // ------------------------------------------------------------------ Hành vi
    private void LaunchApp(AppItem app)
    {
        try
        {
            string path = app.ResolvedPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                MessageBox.Show($"App '{app.Name}' chưa được gán đường dẫn. Chuột phải nền Dock > Thêm ứng dụng để chọn file.",
                    "MStudio Dock", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            Process.Start(new ProcessStartInfo(path, app.Arguments) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Logger.Log($"Mở app '{app.Name}' lỗi: {ex.Message}");
            MessageBox.Show($"Không mở được '{app.Name}': {ex.Message}", "MStudio Dock", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AddApp()
    {
        var dlg = new OpenFileDialog { Filter = "Ứng dụng (*.exe;*.lnk)|*.exe;*.lnk|Tất cả (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;
        var app = new AppItem
        {
            Name = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName),
            Path = dlg.FileName,
            IconKey = "app",
            Group = ""
        };
        Cfg.Apps.Add(app);
        _configService.Save();
        BuildDock();
    }

    private void OpenSettings()
    {
        var win = new SettingsWindow(Cfg);
        win.ShowDialog();
        if (win.Saved)
        {
            _configService.Save();
            BuildDock();
            ApplyPosition();
            DwmService.SetAcrylic(this, Cfg.DwmAcrylic);
        }
    }

    private async Task TakeScreenshotAsync()
    {
        try
        {
            Hide();
            await Task.Delay(250);
            string file = ScreenshotService.CapturePrimaryScreen();
            Show();
            _tray?.ShowBalloonTip(4000, "MStudio Dock", "Đã lưu ảnh chụp: " + file, System.Windows.Forms.ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Show();
            Logger.Log("Chụp màn hình lỗi: " + ex.Message);
            MessageBox.Show("Chụp màn hình lỗi: " + ex.Message, "MStudio Dock", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshSearchResults()
    {
        SearchResults.Items.Clear();
        foreach (var e in _search.Search(SearchBox.Text))
            SearchResults.Items.Add(e);
        SearchResults.DisplayMemberPath = "Name";
    }

    private void LaunchSearchSelection()
    {
        if (SearchResults.SelectedItem is SearchService.Entry entry)
        {
            try { Process.Start(new ProcessStartInfo(entry.Path) { UseShellExecute = true }); }
            catch (Exception ex) { Logger.Log("Mở kết quả tìm kiếm lỗi: " + ex.Message); }
            SearchPopup.IsOpen = false;
        }
    }

    private void RefreshClipboardList()
    {
        ClipboardList.Items.Clear();
        foreach (string s in _clipboard.History)
            ClipboardList.Items.Add(s.Length > 90 ? s[..90] + "…" : s);
    }

    private void UpdateClock(bool force = false)
    {
        if (_clockText == null) return;
        var now = DateTime.Now;
        if (!force && now.Minute == _lastClockMinute) return;
        _lastClockMinute = now.Minute;
        _clockText.Text = $"{now:HH:mm}\n{now:dd/MM/yyyy} · {LunarCalendar.Format(now)}";
    }

    private void UpdateMusic()
    {
        if (_musicTitle != null)
            _musicTitle.Text = string.IsNullOrWhiteSpace(_media.Title)
                ? "Chưa có nhạc"
                : string.IsNullOrWhiteSpace(_media.Artist) ? _media.Title : $"{_media.Title} — {_media.Artist}";
        if (_playButton != null) _playButton.Content = _media.IsPlaying ? "⏸" : "▶";
    }

    private void UpdateRunningDots()
    {
        foreach (var (app, dot) in _runningDots)
            dot.Visibility = _running.IsRunning(app.ProcessName()) ? Visibility.Visible : Visibility.Hidden;
    }

    // ------------------------------------------------------------------ Phóng to + vị trí + tự ẩn
    private void RegisterMagnify(FrameworkElement el)
    {
        var scale = new ScaleTransform(1, 1);
        el.RenderTransform = scale;
        el.RenderTransformOrigin = new Point(0.5, 1.0);
        _magnifyItems.Add((el, scale));
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!Cfg.MagnifyOn || !_mouseInside) return;
        var now = DateTime.Now;
        if ((now - _lastRender).TotalMilliseconds < 16) return;
        _lastRender = now;

        bool vertical = Cfg.Position != DockPosition.Bottom;
        double sigma = Cfg.IconSize * 1.2;
        foreach (var (el, scale) in _magnifyItems)
        {
            try
            {
                var center = el.TranslatePoint(new Point(el.ActualWidth / 2, el.ActualHeight / 2), DockPanel);
                double dist = vertical ? Math.Abs(_mousePos.Y - center.Y) : Math.Abs(_mousePos.X - center.X);
                double s = 1 + (Cfg.MagnifyScale - 1) * Math.Exp(-(dist * dist) / (2 * sigma * sigma));
                scale.ScaleX = s;
                scale.ScaleY = s;
            }
            catch { /* phần tử đang tháo khỏi cây hiển thị thì bỏ qua */ }
        }
    }

    private void ResetMagnify()
    {
        foreach (var (_, scale) in _magnifyItems) { scale.ScaleX = 1; scale.ScaleY = 1; }
    }

    private void ApplyPosition()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var area = SystemParameters.WorkArea;
        switch (Cfg.Position)
        {
            case DockPosition.Bottom:
                Left = area.Left + (area.Width - ActualWidth) / 2;
                Top = area.Bottom - ActualHeight - 8;
                break;
            case DockPosition.Left:
                Left = area.Left + 8;
                Top = area.Top + (area.Height - ActualHeight) / 2;
                break;
            case DockPosition.Right:
                Left = area.Right - ActualWidth - 8;
                Top = area.Top + (area.Height - ActualHeight) / 2;
                break;
        }
    }

    private void HideDock()
    {
        _hidden = true;
        var t = new TranslateTransform();
        RenderTransform = t;
        double toX = Cfg.Position == DockPosition.Left ? -(ActualWidth - 6) : Cfg.Position == DockPosition.Right ? ActualWidth - 6 : 0;
        double toY = Cfg.Position == DockPosition.Bottom ? ActualHeight - 6 : 0;
        t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(toX, TimeSpan.FromMilliseconds(200)));
        t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(toY, TimeSpan.FromMilliseconds(200)));
    }

    private void ShowDock()
    {
        _hidden = false;
        if (RenderTransform is TranslateTransform t)
        {
            t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
            t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
        }
    }

    // ------------------------------------------------------------------ Tray
    private void SetupTray()
    {
        _tray = new System.Windows.Forms.NotifyIcon { Text = "MStudio Dock", Visible = true };
        try
        {
            string ico = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "hub.ico");
            _tray.Icon = File.Exists(ico) ? new System.Drawing.Icon(ico) : System.Drawing.SystemIcons.Application;
        }
        catch { _tray.Icon = System.Drawing.SystemIcons.Application; }

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Hiện / Ẩn Dock", null, (_, _) => { if (IsVisible) Hide(); else Show(); });
        menu.Items.Add("Cài đặt…", null, (_, _) => OpenSettings());
        menu.Items.Add("Thoát", null, (_, _) => Close());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => { Show(); Activate(); };
    }

    protected override void OnClosed(EventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
        _stats.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        base.OnClosed(e);
    }
}
