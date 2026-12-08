using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Unlocks;

namespace DynamicDifficultyVoting.Scripts.Rewards;

public abstract class DifficultyRewardCardPool : CardPoolModel
{
    protected abstract CardPoolModel SourcePool { get; }
    protected abstract CardRarity RewardRarity { get; }

    protected static CardPoolModel GetSourcePool(string poolTypeName) =>
        ModelDb.AllCardPools.First(pool => pool.GetType().Name == poolTypeName);

    public override string Title => SourcePool.Title;
    public override string EnergyColorName => SourcePool.EnergyColorName;
    public override string CardFrameMaterialPath => SourcePool.CardFrameMaterialPath;
    public override Color DeckEntryCardColor => SourcePool.DeckEntryCardColor;
    public override Color EnergyOutlineColor => SourcePool.EnergyOutlineColor;
    public override bool IsColorless => SourcePool.IsColorless;

    protected override CardModel[] GenerateAllCards() =>
        SourcePool.AllCards.Where(card => card.Rarity == RewardRarity).ToArray();

    protected override IEnumerable<CardModel> FilterThroughEpochs(
        UnlockState unlockState,
        IEnumerable<CardModel> cards)
    {
        HashSet<ModelId> unlockedCardIds = SourcePool
            .GetUnlockedCards(unlockState, CardMultiplayerConstraint.None)
            .Where(card => card.Rarity == RewardRarity)
            .Select(card => card.Id)
            .ToHashSet();
        return cards.Where(card => unlockedCardIds.Contains(card.Id));
    }
}

public sealed class IroncladCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<IroncladCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class IroncladUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<IroncladCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class IroncladRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<IroncladCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class SilentCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<SilentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class SilentUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<SilentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class SilentRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<SilentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class DefectCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<DefectCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class DefectUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<DefectCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class DefectRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<DefectCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class RegentCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<RegentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class RegentUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<RegentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class RegentRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<RegentCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class NecrobinderCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<NecrobinderCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class NecrobinderUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<NecrobinderCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class NecrobinderRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => ModelDb.CardPool<NecrobinderCardPool>();
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class WatcherCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("WatcherCardPool");
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class WatcherUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("WatcherCardPool");
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class WatcherRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("WatcherCardPool");
    protected override CardRarity RewardRarity => CardRarity.Rare;
}

public sealed class FoolCommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("FoolCardPool");
    protected override CardRarity RewardRarity => CardRarity.Common;
}

public sealed class FoolUncommonRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("FoolCardPool");
    protected override CardRarity RewardRarity => CardRarity.Uncommon;
}

public sealed class FoolRareRewardCardPool : DifficultyRewardCardPool
{
    protected override CardPoolModel SourcePool => GetSourcePool("FoolCardPool");
    protected override CardRarity RewardRarity => CardRarity.Rare;
}
