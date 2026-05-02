using System.Text.Json;
using System.Text.Json.Serialization;

namespace DS5Ambilight.Models;

public class AppConfig
{
    [JsonPropertyName("refresh_interval")]
    public double RefreshInterval { get; set; } = 0.05;

    [JsonPropertyName("smoothing")]
    public double Smoothing { get; set; } = 0.25;

    [JsonPropertyName("scene_change_threshold")]
    public double SceneChangeThreshold { get; set; } = 10.0;

    [JsonPropertyName("black_threshold")]
    public int BlackThreshold { get; set; } = 40;

    [JsonPropertyName("min_saturation")]
    public int MinSaturation { get; set; } = 30;

    [JsonPropertyName("brightness_scale")]
    public double BrightnessScale { get; set; } = 0.85;

    [JsonPropertyName("center_crop")]
    public double CenterCrop { get; set; } = 0.0;

    [JsonPropertyName("channel_gain")]
    public double[] ChannelGain { get; set; } = [1.0, 1.0, 1.0];

    [JsonPropertyName("lightbar_aware_games")]
    public List<string> LightbarAwareGames { get; set; } =
    [
        "RatchetAndClank.exe",
        "Returnal.exe",
        "DeathStranding.exe",
        "DeathStranding2.exe",
        "GodOfWar.exe",
        "AstroPlayRoom.exe",
        "HorizonForbiddenWest.exe",
        "DemonsSouls.exe",
        "Returnal-Win64-Shipping.exe",
    ];

    [JsonPropertyName("scan_interval")]
    public double ScanInterval { get; set; } = 2.0;

    [JsonPropertyName("exit_color")]
    public int[]? ExitColor { get; set; } = null;

    private static readonly string ConfigPath = Path.Combine(
        AppContext.BaseDirectory, "ds5_ambilight_config.json");

    public static AppConfig Load()
    {
        if (File.Exists(ConfigPath))
        {
            try
            {
                var json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
            catch { }
        }
        var cfg = new AppConfig();
        cfg.Save();
        return cfg;
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }
}
