using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using DS5Ambilight.Services;
using System.Runtime.InteropServices;
using WinRT.Interop;

namespace DS5Ambilight;

public sealed partial class MainWindow : Window
{
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int w, int h, bool repaint);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private const int SW_HIDE = 0;
    private const int GWLP_WNDPROC = -4;
    private const uint WM_GETMINMAXINFO = 0x0024;

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private WndProcDelegate? _newWndProc;
    private IntPtr _oldWndProc;
    private int _minWidth, _minHeight;

    private void SetMinWindowSize(IntPtr hwnd, int width, int height)
    {
        _minWidth = width;
        _minHeight = height;
        _newWndProc = SubclassWndProc;
        _oldWndProc = GetWindowLongPtr(hwnd, GWLP_WNDPROC);
        SetWindowLongPtr(hwnd, GWLP_WNDPROC, Marshal.GetFunctionPointerForDelegate(_newWndProc));
    }

    private IntPtr SubclassWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_GETMINMAXINFO)
        {
            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            info.ptMinTrackSize.X = _minWidth;
            info.ptMinTrackSize.Y = _minHeight;
            Marshal.StructureToPtr(info, lParam, false);
            return IntPtr.Zero;
        }
        return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved, ptMaxSize, ptMaxPosition, ptMinTrackSize, ptMaxTrackSize;
    }

    private void SetWindowSize(IntPtr hwnd, int width, int height)
    {
        GetWindowRect(hwnd, out var rect);
        MoveWindow(hwnd, rect.Left, rect.Top, width, height, true);
    }

    private readonly AmbilightService _service;
    private bool _loading = true;

    public MainWindow(AmbilightService service)
    {
        _service = service;
        InitializeComponent();

        // 扩展内容到标题栏，云母效果覆盖整个窗口
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);

        // 设置最小窗口尺寸和默认尺寸
        var hwnd = WindowNative.GetWindowHandle(this);
        SetWindowSize(hwnd, 560, 900);
        SetMinWindowSize(hwnd, 560, 900);

        LoadSettings();
        _service.ColorChanged += OnColorChanged;

        // 关闭时隐藏到后台，不退出
        Closed += OnWindowClosed;
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        args.Handled = true;
        var hwnd = WindowNative.GetWindowHandle(this);
        ShowWindow(hwnd, SW_HIDE);
    }

    private void LoadSettings()
    {
        var cfg = _service.Config;
        BrightnessSlider.Value = cfg.BrightnessScale * 100;
        SmoothingSlider.Value = cfg.Smoothing * 100;
        GainRSlider.Value = cfg.ChannelGain[0] * 100;
        GainGSlider.Value = cfg.ChannelGain[1] * 100;
        GainBSlider.Value = cfg.ChannelGain[2] * 100;
        UpdateLabels();
        _loading = false;
    }

    private void UpdateLabels()
    {
        BrightnessLabel.Text = $"亮度: {BrightnessSlider.Value:F0}%";
        SmoothingLabel.Text = $"平滑: {SmoothingSlider.Value:F0}%";
        GainRLabel.Text = $"R 增益: {GainRSlider.Value:F0}%";
        GainGLabel.Text = $"G 增益: {GainGSlider.Value:F0}%";
        GainBLabel.Text = $"B 增益: {GainBSlider.Value:F0}%";
    }

    private void OnColorChanged(byte r, byte g, byte b)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            ColorPreview.Background = new SolidColorBrush(Color.FromArgb(255, r, g, b));
        });
    }

    private void BrightnessSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_loading) return;
        _service.Config.BrightnessScale = e.NewValue / 100.0;
        BrightnessLabel.Text = $"亮度: {e.NewValue:F0}%";
    }

    private void SmoothingSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_loading) return;
        _service.Config.Smoothing = e.NewValue / 100.0;
        SmoothingLabel.Text = $"平滑: {e.NewValue:F0}%";
    }

    private void GainSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_loading) return;
        _service.Config.ChannelGain[0] = GainRSlider.Value / 100.0;
        _service.Config.ChannelGain[1] = GainGSlider.Value / 100.0;
        _service.Config.ChannelGain[2] = GainBSlider.Value / 100.0;
        GainRLabel.Text = $"R 增益: {GainRSlider.Value:F0}%";
        GainGLabel.Text = $"G 增益: {GainGSlider.Value:F0}%";
        GainBLabel.Text = $"B 增益: {GainBSlider.Value:F0}%";
    }

    private void ResetGainButton_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;
        GainRSlider.Value = 100;
        GainGSlider.Value = 100;
        GainBSlider.Value = 100;
        _loading = false;
        _service.Config.ChannelGain[0] = 1.0;
        _service.Config.ChannelGain[1] = 1.0;
        _service.Config.ChannelGain[2] = 1.0;
        GainRLabel.Text = "R 增益: 100%";
        GainGLabel.Text = "G 增益: 100%";
        GainBLabel.Text = "B 增益: 100%";
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _service.Config.Save();
    }
}
