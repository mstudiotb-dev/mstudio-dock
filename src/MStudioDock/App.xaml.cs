using System.Threading;
using System.Windows;
using System.Windows.Threading;
using MStudioDock.Services;

namespace MStudioDock;

public partial class App : Application
{
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, "MStudioDock_v2_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("MStudio Dock đang chạy rồi. Kiểm tra biểu tượng ở khay hệ thống (góc phải thanh taskbar).",
                "MStudio Dock", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Logger.Log("UnhandledException: " + args.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Logger.Log("UnobservedTaskException: " + args.Exception);
            args.SetObserved();
        };

        Logger.Log("MStudio Dock v2.0.0 khởi động.");
        base.OnStartup(e);
    }

    private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Log("DispatcherUnhandledException: " + e.Exception);
        e.Handled = true; // Dock không được chết vì 1 lỗi UI lẻ
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logger.Log("MStudio Dock thoát.");
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
