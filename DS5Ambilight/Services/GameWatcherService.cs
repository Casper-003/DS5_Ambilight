using System.Diagnostics;
using DS5Ambilight.Models;

namespace DS5Ambilight.Services;

public class GameWatcherService : IDisposable
{
    private readonly AppConfig _config;
    private volatile bool _shouldYield;
    private CancellationTokenSource? _cts;
    private Task? _task;

    public bool ShouldYield => _shouldYield;

    public GameWatcherService(AppConfig config)
    {
        _config = config;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _task = Task.Run(() => Loop(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _task?.Wait(TimeSpan.FromSeconds(3));
    }

    private async Task Loop(CancellationToken ct)
    {
        var awareGames = _config.LightbarAwareGames
            .Select(g => g.ToLowerInvariant())
            .ToHashSet();

        while (!ct.IsCancellationRequested)
        {
            var running = Process.GetProcesses()
                .Select(p => { try { return p.ProcessName.ToLowerInvariant() + ".exe"; } catch { return ""; } })
                .ToHashSet();

            _shouldYield = awareGames.Overlaps(running);

            await Task.Delay(TimeSpan.FromSeconds(_config.ScanInterval), ct).ConfigureAwait(false);
        }
    }

    public void Dispose() => Stop();
}
