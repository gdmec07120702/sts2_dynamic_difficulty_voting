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
}
