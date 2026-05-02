using System.Drawing;
using DS5Ambilight.Models;

namespace DS5Ambilight.Services;

public class AmbilightService : IDisposable
{
    private readonly AppConfig _config;
    private readonly DS5Device _device;
    private readonly GameWatcherService _gameWatcher;
    private CancellationTokenSource? _cts;
    private Task? _task;

    public AppConfig Config => _config;

    public event Action<byte, byte, byte>? ColorChanged;

    private float _currentR, _currentG, _currentB;
    private float _targetR, _targetG, _targetB;
    private float[]? _prevThumb;
    private DateTime _reconnectAfter = DateTime.MinValue;
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    public AmbilightService()
    {
        _config = AppConfig.Load();
        _device = new DS5Device();
        _gameWatcher = new GameWatcherService(_config);
    }

    public void Start()
    {
        _gameWatcher.Start();
        _cts = new CancellationTokenSource();
        _task = Task.Run(() => Loop(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _task?.Wait(TimeSpan.FromSeconds(3));
        _gameWatcher.Stop();

        if (_device.Connected)
        {
            var ec = _config.ExitColor;
            if (ec != null && ec.Length == 3)
                _device.SetLightbar(ec[0], ec[1], ec[2]);
            else
                _device.SetLightbar(0, 0, 0);
        }
        _device.Dispose();
    }

    private async Task Loop(CancellationToken ct)
    {
        var (screenW, screenH) = ScreenCaptureService.GetPrimaryScreenSize();

        while (!ct.IsCancellationRequested)
        {
            var loopStart = DateTime.UtcNow;

            if (_gameWatcher.ShouldYield)
            {
                await Task.Delay(TimeSpan.FromSeconds(_config.ScanInterval), ct).ConfigureAwait(false);
                continue;
            }

            if (!_device.Connected)
            {
                if (DateTime.UtcNow < _reconnectAfter)
                {
                    await Task.Delay(500, ct).ConfigureAwait(false);
                    continue;
                }
                if (!_device.Connect())
                {
                    _reconnectAfter = DateTime.UtcNow + ReconnectDelay;
                    await Task.Delay(500, ct).ConfigureAwait(false);
                    continue;
                }
            }

            // 截图
            int captureX = 0, captureY = 0, captureW = screenW, captureH = screenH;
            if (_config.CenterCrop > 0)
            {
                captureW = (int)(screenW * (1 - _config.CenterCrop));
                captureH = (int)(screenH * (1 - _config.CenterCrop));
                captureX = (screenW - captureW) / 2;
                captureY = (screenH - captureH) / 2;
            }

            using var bmp = ScreenCaptureService.CaptureScreen(captureX, captureY, captureW, captureH);

            // 场景变化检测
            var thumb = ColorAlgorithm.FrameThumbnail(bmp);
            if (_prevThumb == null || ColorAlgorithm.SceneDelta(_prevThumb, thumb) > (float)_config.SceneChangeThreshold)
            {
                var (tr, tg, tb) = ColorAlgorithm.DominantColor(bmp);
                _targetR = tr; _targetG = tg; _targetB = tb;
                _prevThumb = thumb;
            }

            // 平滑过渡
            float alpha = (float)_config.Smoothing;
            _currentR += (_targetR - _currentR) * alpha;
            _currentG += (_targetG - _currentG) * alpha;
            _currentB += (_targetB - _currentB) * alpha;

            // 亮度 & 增益
            float scale = (float)_config.BrightnessScale;
            var gain = _config.ChannelGain;
            int r = (int)Math.Clamp(_currentR * scale * gain[0], 0, 255);
            int g = (int)Math.Clamp(_currentG * scale * gain[1], 0, 255);
            int b = (int)Math.Clamp(_currentB * scale * gain[2], 0, 255);

            if (!_device.SetLightbar(r, g, b))
                _reconnectAfter = DateTime.UtcNow + ReconnectDelay;

            ColorChanged?.Invoke((byte)r, (byte)g, (byte)b);

            var elapsed = DateTime.UtcNow - loopStart;
            var sleep = TimeSpan.FromSeconds(_config.RefreshInterval) - elapsed;
            if (sleep > TimeSpan.Zero)
                await Task.Delay(sleep, ct).ConfigureAwait(false);
        }
    }

    public void Dispose() => Stop();
}
