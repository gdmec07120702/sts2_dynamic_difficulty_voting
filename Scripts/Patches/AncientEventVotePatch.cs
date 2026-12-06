using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using DynamicDifficultyVoting.Scripts.Relics;

namespace DynamicDifficultyVoting.Scripts.Patches;

[HarmonyPatch(typeof(EventModel), "SetEventFinished")]
internal static class AncientEventVotePatch
{
    private sealed class VotePageMarker;
    private static readonly ConditionalWeakTable<AncientEventModel, VotePageMarker> VotePages = new();

    private static readonly MethodInfo SetEventState = AccessTools.Method(
        typeof(EventModel),
        "SetEventState",
        new[] { typeof(LocString), typeof(IEnumerable<EventOption>) });

    private static bool Prefix(EventModel __instance, LocString description)
    {
        if (__instance is not AncientEventModel ancient)
        {
            return true;
        }

        if (VotePages.TryGetValue(ancient, out _))
        {
            return true;
        }

        if (ancient.Owner.RunState.CurrentActIndex is not (1 or 2))
        {
            return true;
        }

        int actIndex = ancient.Owner.RunState.CurrentActIndex;
        var options = actIndex == 1
            ? new[]
            {
                VoteOption(ancient, "UNCHANGED"),
                VoteOption(ancient, "NORMAL"),
                VoteOption(ancient, "HIGH")
            }
            : new[]
            {
                VoteOption(ancient, "UNCHANGED"),
                VoteOption(ancient, "VERY_HIGH"),
                VoteOption(ancient, "EXTREME")
            };

        VotePages.Add(ancient, new VotePageMarker());
        SetEventState.Invoke(ancient, new object[] { description, options });
        return false;
    }

    private static EventOption VoteOption(AncientEventModel ancient, string option)
    {
        return new EventOption(
            ancient,
            () => ApplyVoteChoice(ancient, option),
            $"DYNAMIC_DIFFICULTY_VOTING.pages.VOTE.options.{option}");
    }

    private static async Task ApplyVoteChoice(AncientEventModel ancient, string option)
    {
        int actIndex = ancient.Owner.RunState.CurrentActIndex;
        Type? relicType = (actIndex, option) switch
        {
            (1, "NORMAL") => typeof(Act2NormalRelic),
            (1, "HIGH") => typeof(Act2HighRelic),
            (2, "VERY_HIGH") => typeof(Act3VeryHighRelic),
            (2, "EXTREME") => typeof(Act3ExtremeRelic),
            _ => null
        };

        foreach (RelicModel oldRelic in ancient.Owner.Relics
                     .Where(static relic => DifficultyRelic.IsDifficultyRelic(relic))
                     .ToArray())
        {
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Remove(oldRelic);
        }

        if (relicType is not null)
        {
            RelicModel relic = (RelicModel)Activator.CreateInstance(relicType)!;
            await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(relic, ancient.Owner, ancient.Owner.Relics.Count);
        }

        ancient.StartPreFinished();
    }
}
