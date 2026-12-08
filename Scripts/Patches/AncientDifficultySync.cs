using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace DynamicDifficultyVoting.Scripts.Patches;

internal readonly record struct DifficultyVotePercentages(int Lower, int Higher)
{
    public static DifficultyVotePercentages FromLocalSettings(int actIndex) => actIndex == 1
        ? new(DynamicDifficultySettings.Act2NormalPercent, DynamicDifficultySettings.Act2HighPercent)
        : new(DynamicDifficultySettings.Act3VeryHighPercent, DynamicDifficultySettings.Act3ExtremePercent);

    public bool IsValid => Lower is >= 1 and <= 500 && Higher is >= 1 and <= 500;
}

internal struct DynamicDifficultyAncientPercentagesMessage : INetMessage
{
    public MapLocation Location;
    public bool IsRequest;
    public DifficultyVotePercentages Percentages;

    public readonly bool ShouldBroadcast => false;
    public readonly NetTransferMode Mode => NetTransferMode.Reliable;
    public readonly LogLevel LogLevel => LogLevel.VeryDebug;
    public readonly bool ShouldBuffer => true;

    public readonly void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteBool(IsRequest);
        if (!IsRequest)
        {
            writer.WriteInt(Percentages.Lower);
            writer.WriteInt(Percentages.Higher);
        }
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<MapLocation>();
        IsRequest = reader.ReadBool();
        if (!IsRequest)
        {
            Percentages = new DifficultyVotePercentages(reader.ReadInt(), reader.ReadInt());
        }
    }
}

[HarmonyPatch]
internal sealed class AncientDifficultySync
{
    private static readonly ConditionalWeakTable<EventSynchronizer, AncientDifficultySync> Sessions = new();

    private readonly INetGameService _netService;
    private readonly Dictionary<MapLocation, TaskCompletionSource<DifficultyVotePercentages>> _percentages = new();

    private AncientDifficultySync(INetGameService netService)
    {
        _netService = netService;
        // The run-location buffer opens only after room entry, which itself waits for this message.
        _netService.RegisterMessageHandler<DynamicDifficultyAncientPercentagesMessage>(Receive);
        _netService.Disconnected += OnDisconnected;
    }

    [HarmonyPatch(typeof(EventSynchronizer), MethodType.Constructor,
        typeof(RunLocationTargetedMessageBuffer), typeof(INetGameService), typeof(IPlayerCollection),
        typeof(IRunState), typeof(ulong), typeof(ulong))]
    [HarmonyPostfix]
    private static void Register(EventSynchronizer __instance, INetGameService netService)
    {
        if (netService.Type is NetGameType.Host or NetGameType.Client)
        {
            Sessions.Add(__instance, new AncientDifficultySync(netService));
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.CleanUp))]
    [HarmonyPrefix]
    private static void Unregister(RunManager __instance)
    {
        if (__instance.EventSynchronizer is { } events && Sessions.TryGetValue(events, out var session))
        {
            Sessions.Remove(events);
            session.OnDisconnected(default);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeRoomEntered))]
    [HarmonyPostfix]
    private static void BeforeAncientRoom(IRunState runState, AbstractRoom room, ref Task __result)
    {
        if (runState.CurrentActIndex is 1 or 2
            && room is EventRoom { CanonicalEvent: AncientEventModel, IsPreFinished: false }
            && Sessions.TryGetValue(RunManager.Instance.EventSynchronizer, out var session))
        {
            __result = session.SyncBeforeEntering(__result, runState.MapLocation);
        }
    }

    public static DifficultyVotePercentages ForVote(IRunState runState)
    {
        RunManager runManager = RunManager.Instance;
        if (runManager.NetService?.Type is not (NetGameType.Host or NetGameType.Client))
        {
            return DifficultyVotePercentages.FromLocalSettings(runState.CurrentActIndex);
        }

        if (Sessions.TryGetValue(runManager.EventSynchronizer, out var session)
            && session._percentages.TryGetValue(runState.MapLocation, out var snapshot)
            && snapshot.Task.IsCompletedSuccessfully)
        {
            return snapshot.Task.Result;
        }

        throw new InvalidOperationException($"[{Entry.ModId}] Missing host difficulty settings at {runState.MapLocation}.");
    }

    private async Task SyncBeforeEntering(Task beforeRoomEntered, MapLocation location)
    {
        await beforeRoomEntered;
        var snapshot = GetSnapshot(location);
        if (snapshot.Task.IsCompletedSuccessfully)
        {
            return;
        }

        if (_netService.Type == NetGameType.Host)
        {
            var percentages = DifficultyVotePercentages.FromLocalSettings(location.actIndex);
            snapshot.TrySetResult(percentages);
            _netService.SendMessage(new DynamicDifficultyAncientPercentagesMessage
            {
                Location = location,
                Percentages = percentages
            });
            Log.Info($"[{Entry.ModId}] Sent host difficulty settings at {location}: +{percentages.Lower}% / +{percentages.Higher}%.");
            return;
        }

        // A reconnecting client may have missed the original broadcast.
        _netService.SendMessage(new DynamicDifficultyAncientPercentagesMessage { Location = location, IsRequest = true });
        try
        {
            await snapshot.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
        catch (TimeoutException)
        {
            Log.Error($"[{Entry.ModId}] Timed out waiting for host difficulty settings at {location}.");
            _netService.Disconnect(NetError.Timeout);
            throw;
        }
    }

    private void Receive(DynamicDifficultyAncientPercentagesMessage message, ulong senderId)
    {
        if (message.IsRequest)
        {
            if (_netService.Type == NetGameType.Host
                && _percentages.TryGetValue(message.Location, out var snapshot)
                && snapshot.Task.IsCompletedSuccessfully)
            {
                _netService.SendMessage(new DynamicDifficultyAncientPercentagesMessage
                {
                    Location = message.Location,
                    Percentages = snapshot.Task.Result
                }, senderId);
            }
            return;
        }

        if (_netService is INetClientGameService { NetClient: { } client }
            && senderId == client.HostNetId
            && message.Location.actIndex is 1 or 2
            && message.Percentages.IsValid
            && GetSnapshot(message.Location).TrySetResult(message.Percentages))
        {
            Log.Info($"[{Entry.ModId}] Received host difficulty settings at {message.Location}: +{message.Percentages.Lower}% / +{message.Percentages.Higher}%.");
        }
    }

    private TaskCompletionSource<DifficultyVotePercentages> GetSnapshot(MapLocation location)
    {
        if (!_percentages.TryGetValue(location, out var snapshot))
        {
            snapshot = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _percentages.Add(location, snapshot);
        }
        return snapshot;
    }

    private void OnDisconnected(NetErrorInfo _)
    {
        _netService.Disconnected -= OnDisconnected;
        _netService.UnregisterMessageHandler<DynamicDifficultyAncientPercentagesMessage>(Receive);
        foreach (var snapshot in _percentages.Values)
        {
            snapshot.TrySetCanceled();
        }
        _percentages.Clear();
    }
}
