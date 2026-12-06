using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using DynamicDifficultyVoting.Scripts.Patches;

namespace DynamicDifficultyVoting.Scripts;

internal static class DynamicDifficultySettings
{
    private const int MinPercent = 1;
    private const int MaxPercent = 500;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static Dictionary<string, int> _percentages = new(StringComparer.OrdinalIgnoreCase);
    private static bool _debugFreeTravel;

    public static int Act2NormalPercent => GetPercent("act2_normal", 100);
    public static int Act2HighPercent => GetPercent("act2_high", 150);
    public static int Act3VeryHighPercent => GetPercent("act3_very_high", 200);
    public static int Act3ExtremePercent => GetPercent("act3_extreme", 300);
    public static bool DebugFreeTravel => _debugFreeTravel;

    public static void Load()
    {
        try
        {
            string directory = Path.Combine(OS.GetUserDataDir(), "mods", Entry.ModId);
            string path = Path.Combine(directory, "settings.json");
            Directory.CreateDirectory(directory);
            if (!File.Exists(path))
            {
                Save();
                return;
            }

            SettingsFile? settings = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(path), JsonOptions);
            _percentages = settings?.Percentages is { } values
                ? new Dictionary<string, int>(values, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            _debugFreeTravel = settings?.DebugFreeTravel ?? false;
        }
        catch (Exception ex)
        {
            _percentages = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            _debugFreeTravel = false;
            Log.Error($"[{Entry.ModId}] 设置文件读取失败，将使用默认值：{ex}");
        }
    }

    public static int GetPercent(string key, int defaultValue)
    {
        int configured = _percentages.TryGetValue(key, out int value) ? value : defaultValue;
        return Math.Clamp(configured, MinPercent, MaxPercent);
    }

    public static void SetPercent(string key, int value)
    {
        _percentages[key] = Math.Clamp(value, MinPercent, MaxPercent);
        Save();
    }

    public static void SetDebugFreeTravel(bool enabled)
    {
        _debugFreeTravel = enabled;
        NMapScreen.Instance?.SetDebugTravelEnabled(enabled);
        if (!enabled)
        {
            StartingTestRelicPatch.RemoveFromCurrentRun();
        }

        Save();
    }

    private static void Save()
    {
        try
        {
            string directory = Path.Combine(OS.GetUserDataDir(), "mods", Entry.ModId);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "settings.json");
            File.WriteAllText(path, JsonSerializer.Serialize(new SettingsFile
            {
                Percentages = _percentages,
                DebugFreeTravel = _debugFreeTravel
            }, JsonOptions));
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] 设置文件保存失败：{ex}");
        }
    }

    private sealed class SettingsFile
    {
        public Dictionary<string, int> Percentages { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public bool DebugFreeTravel { get; set; }
    }
}
