using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace MStudioDock.Services;

public static class ScreenshotService
{
    /// <summary>Chụp toàn màn hình chính, lưu PNG vào Pictures\MStudio Dock. Trả về đường dẫn file.</summary>
    public static string CapturePrimaryScreen()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "MStudio Dock");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");

        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        using var bmp = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(bmp))
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        bmp.Save(file, ImageFormat.Png);
        Logger.Log("Đã chụp màn hình: " + file);
        return file;
    }
}
