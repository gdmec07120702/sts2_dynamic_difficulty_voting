using System.Reflection;
using MegaCrit.Sts2.Core.Logging;

namespace DynamicDifficultyVoting.Scripts;

internal static class ModConfigBridge
{
    private static readonly (string Key, string Label, int DefaultValue)[] PercentOptions =
    [
        ("act2_normal", "第二幕：普通难度选项", 100),
        ("act2_high", "第二幕：高难度选项", 150),
        ("act3_very_high", "第三幕：高难度选项", 200),
        ("act3_extreme", "第三幕：极高难度选项", 300)
    ];

    public static void TryRegister()
    {
        Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(candidate => candidate.GetName().Name == "ModConfig");
        if (assembly is null)
        {
            Log.Info($"[{Entry.ModId}] 未检测到 ModConfig；设置保存在用户数据目录的 settings.json。");
            return;
        }

        try
        {
            Type entryType = assembly.GetType("ModConfig.ConfigEntry", throwOnError: true)!;
            Type configType = assembly.GetType("ModConfig.ConfigType", throwOnError: true)!;
            Type apiType = assembly.GetType("ModConfig.ModConfigApi", throwOnError: true)!;
            Array entries = Array.CreateInstance(entryType, PercentOptions.Length + 1);
            int index = 0;

            foreach ((string key, string label, int defaultValue) in PercentOptions)
            {
                entries.SetValue(CreateSlider(
                    entryType,
                    configType,
                    $"difficulty_{key}",
                    label,
                    DynamicDifficultySettings.GetPercent(key, defaultValue),
                    value => DynamicDifficultySettings.SetPercent(key, Convert.ToInt32(value))), index++);
            }

            entries.SetValue(CreateToggle(
                entryType,
                configType,
                "debug_free_travel",
                "调试：所有地图节点可跳转",
                DynamicDifficultySettings.DebugFreeTravel,
                value => DynamicDifficultySettings.SetDebugFreeTravel(Convert.ToBoolean(value))), index);

            MethodInfo register = apiType.GetMethod(
                "Register",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                [typeof(string), typeof(string), entries.GetType()],
                modifiers: null)
                ?? throw new MissingMethodException(apiType.FullName, "Register(string, string, ConfigEntry[])");
            register.Invoke(null, [Entry.ModId, "动态难度投票", entries]);
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] ModConfig 注册失败；settings.json 仍可使用：{ex}");
        }
    }

    private static object CreateSlider(
        Type entryType,
        Type configType,
        string key,
        string label,
        int defaultValue,
        Action<object> onChanged)
    {
        object entry = Activator.CreateInstance(entryType)
            ?? throw new InvalidOperationException($"Cannot create {entryType.FullName}.");
        Set(entryType, entry, "Key", key);
        Set(entryType, entry, "Label", label);
        Set(entryType, entry, "Type", Enum.Parse(configType, "Slider"));
        Set(entryType, entry, "DefaultValue", (double)defaultValue);
        Set(entryType, entry, "Min", 1f);
        Set(entryType, entry, "Max", 500f);
        Set(entryType, entry, "Step", 1f);
        Set(entryType, entry, "OnChanged", onChanged);
        return entry;
    }

    private static object CreateToggle(
        Type entryType,
        Type configType,
        string key,
        string label,
        bool defaultValue,
        Action<object> onChanged)
    {
        object entry = Activator.CreateInstance(entryType)
            ?? throw new InvalidOperationException($"Cannot create {entryType.FullName}.");
        Set(entryType, entry, "Key", key);
        Set(entryType, entry, "Label", label);
        Set(entryType, entry, "Type", Enum.Parse(configType, "Toggle"));
        Set(entryType, entry, "DefaultValue", defaultValue);
        Set(entryType, entry, "OnChanged", onChanged);
        return entry;
    }

    private static void Set(Type type, object target, string propertyName, object value)
    {
        PropertyInfo property = type.GetProperty(propertyName)
            ?? throw new MissingMemberException(type.FullName, propertyName);
        property.SetValue(target, value);
    }
}
