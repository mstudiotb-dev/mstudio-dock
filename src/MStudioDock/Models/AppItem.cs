using System.IO;
namespace MStudioDock.Models;

public sealed class AppItem
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string AltPath { get; set; } = "";
    public string IconKey { get; set; } = "app";
    public string Group { get; set; } = "";
    public string Arguments { get; set; } = "";

    /// <summary>Đường dẫn thật sau khi bung biến môi trường; ưu tiên Path, thiếu thì AltPath.</summary>
    public string ResolvedPath()
    {
        string p = Environment.ExpandEnvironmentVariables(Path ?? "");
        if (!string.IsNullOrWhiteSpace(p) && (File.Exists(p) || IsShellName(p))) return p;
        string alt = Environment.ExpandEnvironmentVariables(AltPath ?? "");
        return string.IsNullOrWhiteSpace(alt) ? p : alt;
    }

    public static bool IsShellName(string p) =>
        p is "explorer" or "notepad" or "calc" || p.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase);

    /// <summary>Tên tiến trình (không đuôi .exe) để đối chiếu chấm đang chạy.</summary>
    public string ProcessName()
    {
        string p = ResolvedPath();
        if (string.IsNullOrWhiteSpace(p) || p.StartsWith("ms-settings:")) return "";
        return System.IO.Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
    }
}
