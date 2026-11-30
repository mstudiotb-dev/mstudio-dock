namespace MStudioDock.Models;

public enum DockPosition { Bottom, Left, Right }

public sealed class DockConfig
{
    public int IconSize { get; set; } = 48;
    public double MagnifyScale { get; set; } = 1.55;
    public bool MagnifyOn { get; set; } = true;
    public double GlassOpacity { get; set; } = 0.88;
    public bool DwmAcrylic { get; set; } = false; // TẮT mặc định: bài học xung đột Windhawk 14/11/2026
    public bool AutoHide { get; set; } = false;
    public DockPosition Position { get; set; } = DockPosition.Bottom;
    public bool ShowClock { get; set; } = true;
    public bool ShowWeather { get; set; } = true;
    public bool ShowMusic { get; set; } = true;
    public bool ShowStats { get; set; } = true;
    public bool ShowPomodoro { get; set; } = true;
    public bool ShowSearch { get; set; } = true;
    public bool ShowClipboard { get; set; } = true;
    public bool ShowScreenshot { get; set; } = true;
    public List<string> Groups { get; set; } = new() { "Thu âm", "Ảnh-Video", "3D-In", "Web-AI" };
    public List<AppItem> Apps { get; set; } = new();

    public static DockConfig CreateDefault() => new()
    {
        Apps = new List<AppItem>
        {
            new() { Name = "Nuendo", Path = @"%ProgramFiles%\Steinberg\Nuendo 13\Nuendo13.exe", IconKey = "app", Group = "Thu âm" },
            new() { Name = "M VOCAL Analyzer", Path = @"%ProgramFiles%\MstudioTB\M VOCAL Analyzer\MVocalAnalyzer.exe", IconKey = "music", Group = "Thu âm" },
            new() { Name = "MStudio Live", Path = @"%ProgramFiles%\MstudioTB\MStudio Live\MStudioLive.exe", IconKey = "app", Group = "Thu âm" },
            new() { Name = "RapidOne", Path = @"%ProgramFiles%\RapidOne\RapidOne.exe", IconKey = "app", Group = "Ảnh-Video" },
            new() { Name = "RapidRAW", Path = @"%ProgramFiles%\RapidRAW\RapidRAW.exe", IconKey = "app", Group = "Ảnh-Video" },
            new() { Name = "Blender", Path = @"%ProgramFiles%\Blender Foundation\Blender 4.2\blender.exe", IconKey = "app", Group = "3D-In" },
            new() { Name = "Creality Print", Path = @"%ProgramFiles%\Creality\Creality Print 7.3\CrealityPrint.exe", IconKey = "app", Group = "3D-In" },
            new() { Name = "MStudio Tách Part", Path = @"%ProgramFiles%\MstudioTB\MStudio Tach Part\MStudioTachPart.exe", IconKey = "app", Group = "3D-In" },
            new() { Name = "Chrome", Path = @"%ProgramFiles%\Google\Chrome\Application\chrome.exe", AltPath = @"%LOCALAPPDATA%\Google\Chrome\Application\chrome.exe", IconKey = "chrome", Group = "Web-AI" },
            new() { Name = "Cốc Cốc", Path = @"%LOCALAPPDATA%\CocCoc\Browser\Application\browser.exe", IconKey = "coccoc", Group = "Web-AI" },
            new() { Name = "Firefox", Path = @"%ProgramFiles%\Mozilla Firefox\firefox.exe", AltPath = @"%ProgramFiles(x86)%\Mozilla Firefox\firefox.exe", IconKey = "firefox", Group = "Web-AI" },
            new() { Name = "MStudio Hub", Path = "", IconKey = "hub", Group = "Web-AI" },
            new() { Name = "File Explorer", Path = "explorer", IconKey = "explorer", Group = "" },
            new() { Name = "MstudioTB Music", Path = @"%ProgramFiles%\MstudioTB\MstudioTB Music\MstudioTB Music.exe", IconKey = "music", Group = "" },
            new() { Name = "Notepad", Path = "notepad", IconKey = "notepad", Group = "" },
            new() { Name = "Máy tính", Path = "calc", IconKey = "calculator", Group = "" },
            new() { Name = "Cài đặt", Path = "ms-settings:", IconKey = "settings", Group = "" },
        }
    };
}
