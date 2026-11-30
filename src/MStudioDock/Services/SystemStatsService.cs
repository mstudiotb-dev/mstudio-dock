using System.Diagnostics;
using System.Windows.Threading;

namespace MStudioDock.Services;

/// <summary>CPU/RAM/GPU mỗi 1 giây; chỉ phát sự kiện khi số tròn thật sự đổi (chống vẽ lại vô cớ).</summary>
public sealed class SystemStatsService : IDisposable
{
    public event Action<int, int, int?>? Updated; // cpu%, ram%, gpu% (null = không đọc được)

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private PerformanceCounter? _cpu;
    private PerformanceCounter? _ram;
    private List<PerformanceCounter> _gpuCounters = new();
    private DateTime _gpuRefresh = DateTime.MinValue;
    private (int, int, int?) _last = (-1, -1, null);

    public void Start()
    {
        try
        {
            _cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _ram = new PerformanceCounter("Memory", "% Committed Bytes In Use");
            _cpu.NextValue(); _ram.NextValue();
        }
        catch (Exception ex) { Logger.Log("PerformanceCounter lỗi: " + ex.Message); }
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    private void Tick()
    {
        try
        {
            int cpu = _cpu != null ? (int)Math.Round(_cpu.NextValue()) : 0;
            int ram = _ram != null ? (int)Math.Round(_ram.NextValue()) : 0;
            int? gpu = ReadGpu();
            var now = (cpu, ram, gpu);
            if (now != _last) { _last = now; Updated?.Invoke(cpu, ram, gpu); }
        }
        catch (Exception ex) { Logger.Log("Stats Tick lỗi: " + ex.Message); }
    }

    private int? ReadGpu()
    {
        try
        {
            if (DateTime.Now - _gpuRefresh > TimeSpan.FromSeconds(30))
            {
                _gpuRefresh = DateTime.Now;
                foreach (var c in _gpuCounters) c.Dispose();
                _gpuCounters.Clear();
                var cat = new PerformanceCounterCategory("GPU Engine");
                foreach (string inst in cat.GetInstanceNames())
                    if (inst.Contains("engtype_3D"))
                    {
                        var pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", inst);
                        pc.NextValue();
                        _gpuCounters.Add(pc);
                    }
            }
            if (_gpuCounters.Count == 0) return null;
            double sum = _gpuCounters.Sum(c => { try { return c.NextValue(); } catch { return 0; } });
            return (int)Math.Round(Math.Min(100, sum));
        }
        catch { return null; }
    }

    public void Dispose()
    {
        _timer.Stop();
        _cpu?.Dispose(); _ram?.Dispose();
        foreach (var c in _gpuCounters) c.Dispose();
    }
}
