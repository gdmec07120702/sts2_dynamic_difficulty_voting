using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using DynamicDifficultyVoting.Scripts;
using DynamicDifficultyVoting.Scripts.Relics;

namespace DynamicDifficultyVoting.Scripts.Patches;

[HarmonyPatch(typeof(RunManager), nameof(RunManager.FinalizeStartingRelics))]
internal static class StartingTestRelicPatch
{
    [HarmonyPostfix]
    private static void AddTestRelic(RunManager __instance, Task __result)
    {
        _ = AddTestRelicAsync(__instance, __result);
    }

    private static async Task AddTestRelicAsync(RunManager runManager, Task startingRelicsTask)
    {
        try
        {
            await startingRelicsTask;
            if (!DynamicDifficultySettings.DebugFreeTravel)
            {
                return;
            }

            IRunState? runState = AccessTools.Property(typeof(RunManager), "State")
                ?.GetValue(runManager) as IRunState;
            if (runState is null)
            {
                return;
            }

            foreach (Player player in runState.Players)
            {
                if (player.Relics.Any(static relic => relic is TestStrengthRelic))
                {
                    continue;
                }

                await RelicCmd.Obtain(
                    ModelDb.Relic<TestStrengthRelic>().ToMutable(),
                    player,
                    player.Relics.Count);
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] 开局测试遗物发放失败：{ex}");
        }
    }

    internal static void RemoveFromCurrentRun()
    {
        try
        {
            RunManager runManager = RunManager.Instance;
            if (!runManager.IsInProgress)
            {
                return;
            }

            IRunState? runState = AccessTools.Property(typeof(RunManager), "State")
                ?.GetValue(runManager) as IRunState;
            if (runState is not null)
            {
                _ = RemoveTestRelicsAsync(runState);
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] 移除测试遗物失败：{ex}");
        }
    }

    private static async Task RemoveTestRelicsAsync(IRunState runState)
    {
        try
        {
            foreach (Player player in runState.Players)
            {
                foreach (TestStrengthRelic relic in player.Relics.OfType<TestStrengthRelic>().ToArray())
                {
                    await RelicCmd.Remove(relic);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] 移除测试遗物失败：{ex}");
        }
    }
}
