using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace DynamicDifficultyVoting.Scripts.Patches;

[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class DebugFreeTravelPatch
{
    [HarmonyPostfix]
    private static void ApplyDebugTravelSetting(NMapScreen __instance)
    {
        __instance.SetDebugTravelEnabled(DynamicDifficultySettings.DebugFreeTravel);
    }
}
