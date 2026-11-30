using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MStudioDock.Models;

namespace MStudioDock.Services;

public static class IconService
{
    private static readonly Dictionary<string, ImageSource?> Cache = new();

    public static ImageSource? GetIcon(AppItem app)
    {
        string key = app.ResolvedPath() + "|" + app.IconKey;
        if (Cache.TryGetValue(key, out var cached)) return cached;
        ImageSource? img = null;
        try
        {
            string p = app.ResolvedPath();
            if (!string.IsNullOrWhiteSpace(p) && File.Exists(p) &&
                (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)))
            {
                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(p);
                if (icon != null)
                    img = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
        }
        catch (Exception ex) { Logger.Log($"Lấy icon '{app.Name}' lỗi: {ex.Message}"); }

        img ??= LoadBundled(app.IconKey) ?? LoadBundled("app");
        Cache[key] = img;
        return img;
    }

    private static ImageSource? LoadBundled(string iconKey)
    {
        try
        {
            string file = Path.Combine(AppContext.BaseDirectory, "Assets", "icons", iconKey + ".png");
            if (!File.Exists(file)) return null;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(file);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }
}
