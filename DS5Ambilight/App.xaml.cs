using Microsoft.UI.Xaml;
using DS5Ambilight.Services;
using DS5Ambilight.Views;
using System.Runtime.InteropServices;
using WinRT.Interop;

namespace DS5Ambilight;

public partial class App : Application
{
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
    private const int SW_SHOW = 5;
    private const int SW_RESTORE = 9;

    private static Mutex? _mutex;

    private MainWindow? _mainWindow;
    private TrayMenu? _trayMenu;
    private AmbilightService? _ambilightService;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // 单实例检测
        _mutex = new Mutex(true, "DS5Ambilight_SingleInstance", out bool isNew);
        if (!isNew)
        {
            Exit();
            return;
        }

        _ambilightService = new AmbilightService();
        _mainWindow = new MainWindow(_ambilightService);
        _mainWindow.Activate();

        _trayMenu = new TrayMenu(_ambilightService, ShowMainWindow, ExitApp, _mainWindow);
        _trayMenu.Initialize();

        _ambilightService.Start();
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null) return;
        var hwnd = WindowNative.GetWindowHandle(_mainWindow);
        ShowWindow(hwnd, SW_RESTORE);
        SetForegroundWindow(hwnd);
    }

    private void ExitApp()
    {
        _ambilightService?.Stop();
        _trayMenu?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        Exit();
    }
}
