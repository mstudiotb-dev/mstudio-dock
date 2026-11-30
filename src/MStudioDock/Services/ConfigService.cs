using System.IO;
using System.Text.Json;
using MStudioDock.Models;

namespace MStudioDock.Services;

public sealed class ConfigService
{
    public string ConfigPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MstudioTB", "MStudio Dock", "config.json");

    public DockConfig Config { get; private set; } = DockConfig.CreateDefault();

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public DockConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var cfg = JsonSerializer.Deserialize<DockConfig>(File.ReadAllText(ConfigPath), JsonOpts);
                if (cfg != null && cfg.Apps.Count > 0) { Config = cfg; return Config; }
            }
        }
        catch (Exception ex) { Logger.Log("Đọc config lỗi, dùng mặc định: " + ex.Message); }

        Config = DockConfig.CreateDefault();
        // Chỉ giữ app tìm thấy đường dẫn thật (trừ app hệ thống và chỗ chờ như MStudio Hub)
        Config.Apps = Config.Apps.Where(a =>
        {
            string p = a.ResolvedPath();
            return AppItem.IsShellName(p) || string.IsNullOrWhiteSpace(p) || File.Exists(p);
        }).ToList();
        Save();
        return Config;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(Config, JsonOpts));
        }
        catch (Exception ex) { Logger.Log("Ghi config lỗi: " + ex.Message); }
    }
}
