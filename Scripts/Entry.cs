using System.Reflection;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.RelicPools;
using DynamicDifficultyVoting.Scripts.Relics;

namespace DynamicDifficultyVoting.Scripts;

[ModInitializer(nameof(Init))]
public static class Entry
{
    public const string ModId = "DynamicDifficultyVoting";
    public static readonly Harmony Harmony = new($"sts2.mod.{ModId}");

    public static void Init()
    {
        try
        {
            DynamicDifficultySettings.Load();
            Harmony.PatchAll(Assembly.GetExecutingAssembly());
            ScriptManagerBridge.LookupScriptsInAssembly(typeof(Entry).Assembly);
            ModConfigBridge.TryRegister();
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(Act2NormalRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(Act2HighRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(Act3VeryHighRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(Act3ExtremeRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(TestStrengthRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(SacrificeStrengthRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(SacrificeDexterityRelic));
            ModHelper.AddModelToPool(typeof(SharedRelicPool), typeof(SacrificeEnergyRelic));
            Log.Info($"[{ModId}] initialized");
        }
        catch (Exception ex)
        {
            Log.Error($"[{ModId}] initialization failed: {ex}");
        }
    }
}
