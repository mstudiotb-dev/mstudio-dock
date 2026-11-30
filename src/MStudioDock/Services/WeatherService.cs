using System.Net.Http;
using System.Text.Json;

namespace MStudioDock.Services;

/// <summary>Thời tiết Thái Bình qua Open-Meteo (không cần key), cache 30 phút.</summary>
public sealed class WeatherService
{
    public sealed record WeatherInfo(double TempC, int Humidity, double WindKmh, string Text);

    public event Action<WeatherInfo?>? Updated;
    public WeatherInfo? Current { get; private set; }

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private DateTime _lastFetch = DateTime.MinValue;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task RefreshAsync(bool force = false)
    {
        if (!force && DateTime.Now - _lastFetch < TimeSpan.FromMinutes(30) && Current != null) return;
        if (!await _gate.WaitAsync(0)) return;
        try
        {
            const string url = "https://api.open-meteo.com/v1/forecast?latitude=20.4545184&longitude=106.3443242"
                + "&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&timezone=Asia%2FHo_Chi_Minh";
            string json = await Http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            var cur = doc.RootElement.GetProperty("current");
            double temp = cur.GetProperty("temperature_2m").GetDouble();
            int hum = cur.GetProperty("relative_humidity_2m").GetInt32();
            int code = cur.GetProperty("weather_code").GetInt32();
            double wind = cur.GetProperty("wind_speed_10m").GetDouble();
            Current = new WeatherInfo(temp, hum, wind, WmoText(code));
            _lastFetch = DateTime.Now;
            Updated?.Invoke(Current);
        }
        catch (Exception ex)
        {
            Logger.Log("Thời tiết lỗi (giữ số cũ): " + ex.Message);
            Updated?.Invoke(Current);
        }
        finally { _gate.Release(); }
    }

    private static string WmoText(int code) => code switch
    {
        0 => "Trời quang", 1 => "Ít mây", 2 => "Nhiều mây", 3 => "Âm u",
        45 or 48 => "Sương mù", 51 or 53 or 55 => "Mưa phùn",
        61 or 63 or 65 => "Mưa", 66 or 67 => "Mưa lạnh",
        71 or 73 or 75 => "Tuyết", 80 or 81 or 82 => "Mưa rào",
        95 => "Dông", 96 or 99 => "Dông mưa đá", _ => "—"
    };
}
