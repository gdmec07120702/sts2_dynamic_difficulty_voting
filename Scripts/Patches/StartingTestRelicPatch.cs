using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using DynamicDifficultyVoting.Scripts.Relics;

namespace DynamicDifficultyVoting.Scripts.Patches;

[HarmonyPatch(typeof(RunManager), nameof(RunManager.FinalizeStartingRelics))]
internal static class StartingTestRelicPatch
{
    [HarmonyPostfix]
    private static async Task AddTestRelic(RunManager __instance, Task __result)
    {
        await __result;
        IRunState? runState = AccessTools.Property(typeof(RunManager), "State")
            ?.GetValue(__instance) as IRunState;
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
}
