using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace DynamicDifficultyVoting.Scripts.Patches;

[HarmonyPatch]
internal static class MonsterRevivalHealthPatch
{
    private static readonly ConditionalWeakTable<Creature, ScaledHealth> ScaledMonsters = new();

    internal static void Track(Creature creature, int difficultyPercent)
    {
        if (difficultyPercent > 100)
        {
            ScaledMonsters.TryAdd(creature, new ScaledHealth(difficultyPercent));
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.SetMaxHp))]
    private static void TrackRevivalMaxHpReset(Creature creature, decimal amount)
    {
        if (creature.IsDead && ScaledMonsters.TryGetValue(creature, out ScaledHealth? health))
        {
            health.HasPendingMaxHpReset = amount >= 1m;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Creature), nameof(Creature.SetCurrentHpInternal))]
    private static void ScaleRevivalHealth(Creature __instance, ref decimal amount)
    {
        if (amount < 1m || !__instance.IsDead || __instance.MaxHp == 0 ||
            !ScaledMonsters.TryGetValue(__instance, out ScaledHealth? health) ||
            !health.HasPendingMaxHpReset)
        {
            return;
        }

        // Wait until recovery so the monster computes its heal using the original phase HP.
        health.HasPendingMaxHpReset = false;
        int baseMaxHp = __instance.MaxHp;
        int baseCurrentHp = (int)Math.Min(amount, baseMaxHp);
        decimal multiplier = health.DifficultyPercent / 100m;
        decimal scaledMaxHp = decimal.Ceiling(baseMaxHp * multiplier);
        __instance.SetMaxHpInternal(Math.Min(scaledMaxHp, int.MaxValue));
        amount = decimal.Ceiling(baseCurrentHp * multiplier);
    }

    private sealed class ScaledHealth(int difficultyPercent)
    {
        public int DifficultyPercent { get; } = difficultyPercent;
        public bool HasPendingMaxHpReset { get; set; }
    }
}
