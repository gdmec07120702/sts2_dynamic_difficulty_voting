using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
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

        if (ancient.Owner?.RunState is not { CurrentActIndex: 1 or 2 } runState
            || runState.CurrentRoom is EventRoom { IsPreFinished: true })
        {
            return true;
        }

        DifficultyVotePercentages percentages = AncientDifficultySync.ForVote(runState);
        var options = runState.CurrentActIndex == 1
            ? new[]
            {
                VoteOption(ancient, "UNCHANGED", 0),
                VoteOption(ancient, "NORMAL", percentages.Lower),
                VoteOption(ancient, "HIGH", percentages.Higher)
            }
            : new[]
            {
                VoteOption(ancient, "UNCHANGED", 0),
                VoteOption(ancient, "VERY_HIGH", percentages.Lower),
                VoteOption(ancient, "EXTREME", percentages.Higher)
            };

        LocString voteBody = new("ancients", "DYNAMIC_DIFFICULTY_VOTING.pages.VOTE.body");
        voteBody.Add("OriginalDescription", description);
        VotePages.Add(ancient, new VotePageMarker());
        SetEventState.Invoke(ancient, new object[] { voteBody, options });
        return false;
    }

    private static EventOption VoteOption(AncientEventModel ancient, string option, int increasePercent)
    {
        string key = $"DYNAMIC_DIFFICULTY_VOTING.pages.VOTE.options.{option}";
        LocString title = new("ancients", $"{key}.title");
        LocString description = new("ancients", $"{key}.description");
        title.Add("Percent", (decimal)increasePercent);
        description.Add("Percent", (decimal)increasePercent);
        description.Add("TotalPercent", (decimal)(100 + increasePercent));
        return new EventOption(
            ancient,
            () => ApplyVoteChoice(ancient, option, increasePercent),
            title,
            description,
            key,
            Array.Empty<IHoverTip>());
    }

    private static async Task ApplyVoteChoice(AncientEventModel ancient, string option, int increasePercent)
    {
        if (ancient.Owner is not { RunState: { } runState } owner)
        {
            return;
        }

        int actIndex = runState.CurrentActIndex;
        try
        {
            foreach (RelicModel oldRelic in owner.Relics
                         .Where(static relic => DifficultyRelic.IsDifficultyRelic(relic))
                         .ToArray())
            {
                await RelicCmd.Remove(oldRelic);
            }

            RelicModel? selectedRelicModel = (actIndex, option) switch
            {
                (1, "NORMAL") => ModelDb.Relic<Act2NormalRelic>().ToMutable(),
                (1, "HIGH") => ModelDb.Relic<Act2HighRelic>().ToMutable(),
                (2, "VERY_HIGH") => ModelDb.Relic<Act3VeryHighRelic>().ToMutable(),
                (2, "EXTREME") => ModelDb.Relic<Act3ExtremeRelic>().ToMutable(),
                _ => null
            };

            if (selectedRelicModel is DifficultyRelic selectedRelic)
            {
                selectedRelic.ConfiguredIncreasePercent = increasePercent;
                await RelicCmd.Obtain(selectedRelic, owner);
                Log.Info($"[{Entry.ModId}] Applied {option} difficulty: +{increasePercent}% ({selectedRelic.DifficultyPercent}% total).");
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[{Entry.ModId}] 难度投票结果应用失败（{option}）：{ex}");
        }
        finally
        {
            ancient.StartPreFinished();
        }
    }
}
