using System.Globalization;
using System.IO;
using System.Text;

namespace MStudioDock.Services;

/// <summary>Tìm app/file: Start Menu (.lnk) + Desktop/Documents/Downloads/Pictures (nông).</summary>
public sealed class SearchService
{
    public sealed record Entry(string Name, string Path);

    private List<Entry> _index = new();
    private bool _built;

    public async Task BuildIndexAsync()
    {
        if (_built) return;
        _built = true;
        _index = await Task.Run(() =>
        {
            var list = new List<Entry>();
            void Scan(string dir, string pattern, bool recursive)
            {
                try
                {
                    if (!Directory.Exists(dir)) return;
                    var opt = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    foreach (string f in Directory.EnumerateFiles(dir, pattern, opt))
                        list.Add(new Entry(Path.GetFileNameWithoutExtension(f), f));
                }
                catch { /* thư mục không đọc được thì bỏ qua */ }
            }

            Scan(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"), "*.lnk", true);
            Scan(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"), "*.lnk", true);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "*", false);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "*", false);
            Scan(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), "*", false);
            Scan(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "*", false);
            return list.DistinctBy(e => e.Path.ToLowerInvariant()).ToList();
        });
        Logger.Log($"Search index: {_index.Count} mục.");
    }

    public List<Entry> Search(string query, int max = 12)
    {
        if (string.IsNullOrWhiteSpace(query)) return new();
        string q = Normalize(query);
        return _index.Where(e => Normalize(e.Name).Contains(q))
            .OrderBy(e => Normalize(e.Name).StartsWith(q) ? 0 : 1)
            .ThenBy(e => e.Name.Length)
            .Take(max).ToList();
    }

    private static string Normalize(string s)
    {
        string formD = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char ch in formD)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString().Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }
}
