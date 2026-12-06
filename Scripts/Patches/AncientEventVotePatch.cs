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

        LocString voteBody = new("ancients", "DYNAMIC_DIFFICULTY_VOTING.pages.VOTE.body");
        voteBody.Add("OriginalDescription", description);
        VotePages.Add(ancient, new VotePageMarker());
        SetEventState.Invoke(ancient, new object[] { voteBody, options });
        return false;
    }

    private static EventOption VoteOption(AncientEventModel ancient, string option)
    {
        string key = $"DYNAMIC_DIFFICULTY_VOTING.pages.VOTE.options.{option}";
        LocString title = new("ancients", $"{key}.title");
        LocString description = new("ancients", $"{key}.description");
        int percent = GetOptionPercent(ancient.Owner.RunState.CurrentActIndex, option);
        title.Add("Percent", (decimal)percent);
        description.Add("Percent", (decimal)percent);
        return new EventOption(
            ancient,
            () => ApplyVoteChoice(ancient, option),
            title,
            description,
            key,
            Array.Empty<IHoverTip>());
    }

    private static int GetOptionPercent(int actIndex, string option) => (actIndex, option) switch
    {
        (1, "NORMAL") => DynamicDifficultySettings.Act2NormalPercent,
        (1, "HIGH") => DynamicDifficultySettings.Act2HighPercent,
        (2, "VERY_HIGH") => DynamicDifficultySettings.Act3VeryHighPercent,
        (2, "EXTREME") => DynamicDifficultySettings.Act3ExtremePercent,
        _ => 100
    };

    private static async Task ApplyVoteChoice(AncientEventModel ancient, string option)
    {
        int actIndex = ancient.Owner.RunState.CurrentActIndex;
        try
        {
            foreach (RelicModel oldRelic in ancient.Owner.Relics
                         .Where(static relic => DifficultyRelic.IsDifficultyRelic(relic))
                         .ToArray())
            {
                await RelicCmd.Remove(oldRelic);
            }

            switch (actIndex, option)
            {
                case (1, "NORMAL"):
                    await RelicCmd.Obtain<Act2NormalRelic>(ancient.Owner);
                    break;
                case (1, "HIGH"):
                    await RelicCmd.Obtain<Act2HighRelic>(ancient.Owner);
                    break;
                case (2, "VERY_HIGH"):
                    await RelicCmd.Obtain<Act3VeryHighRelic>(ancient.Owner);
                    break;
                case (2, "EXTREME"):
                    await RelicCmd.Obtain<Act3ExtremeRelic>(ancient.Owner);
                    break;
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
