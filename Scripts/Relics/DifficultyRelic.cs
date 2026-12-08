using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rewards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Logging;
using DynamicDifficultyVoting.Scripts.Patches;
using DynamicDifficultyVoting.Scripts.Rewards;

namespace DynamicDifficultyVoting.Scripts.Relics;

public abstract class DifficultyRelic : RelicModel
{
    private int _configuredIncreasePercent;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int ConfiguredIncreasePercent
    {
        get => _configuredIncreasePercent;
        set
        {
            AssertMutable();
            _configuredIncreasePercent = Math.Clamp(value, 0, 500);
        }
    }

    public int DifficultyPercent => 100 + ConfiguredIncreasePercent;
    public abstract int ActIndex { get; }
    protected abstract int RewardTier { get; }

    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => "res://DynamicDifficultyVoting/images/relics/difficulty_preview.png";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => "res://DynamicDifficultyVoting/images/relics/difficulty.png";
    public override bool IsAllowedInShops => false;

    public static bool IsDifficultyRelic(RelicModel relic) => relic is DifficultyRelic;

    public override Task BeforeCombatStart()
    {
        bool isPrimaryRelic = IsPrimaryRelic;
        int currentActIndex = Owner.RunState.CurrentActIndex;
        if (!isPrimaryRelic || currentActIndex != ActIndex)
        {
            Log.Info(
                $"[{Entry.ModId}] 难度缩放未启用：relic={GetType().Name}, owner={Owner.Creature.LogName}, " +
                $"primary={isPrimaryRelic}, currentAct={currentActIndex}, relicAct={ActIndex}.");
            return Task.CompletedTask;
        }

        ICombatState? combatState = Owner.Creature.CombatState;
        if (combatState is null)
        {
            Log.Info($"[{Entry.ModId}] 难度缩放未执行：relic={GetType().Name}, combatState=null.");
            return Task.CompletedTask;
        }

        int monsterCount = 0;
        foreach (Creature enemy in combatState.Enemies.Where(static creature => creature.IsMonster))
        {
            monsterCount++;
            ScaleMonsterHealth(enemy);
        }

        Log.Info(
            $"[{Entry.ModId}] 战斗怪物血量缩放完成：relic={GetType().Name}, " +
            $"difficulty={DifficultyPercent}%, monsters={monsterCount}, encounter={combatState.Encounter?.Id}.");
        return Task.CompletedTask;
    }

    public override Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (IsPrimaryRelic && creature.IsEnemy && creature.IsMonster && Owner.RunState.CurrentActIndex == ActIndex)
        {
            ScaleMonsterHealth(creature);
        }

        return Task.CompletedTask;
    }

    private void ScaleMonsterHealth(Creature creature)
    {
        int originalHp = creature.MaxHp;
        int scaledHp = (int)Math.Ceiling(creature.MaxHp * DifficultyPercent / 100d);
        creature.SetMaxHpInternal(scaledHp);
        creature.SetCurrentHpInternal(scaledHp);
        MonsterRevivalHealthPatch.Track(creature, DifficultyPercent);
        Log.Info(
            $"[{Entry.ModId}] 怪物血量缩放：monster={creature.ModelId}, name={creature.LogName}, " +
            $"hp={originalHp}->{scaledHp}, currentHp={creature.CurrentHp}, " +
            $"monsterHpBeforeModification={creature.MonsterMaxHpBeforeModification?.ToString() ?? "unknown"}, " +
            $"difficulty={DifficultyPercent}%.");
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        MegaCrit.Sts2.Core.ValueProps.ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        MegaCrit.Sts2.Core.Entities.Cards.CardPlay? cardPlay)
    {
        if (IsPrimaryRelic && dealer is { IsEnemy: true, IsMonster: true } &&
            Owner.RunState.CurrentActIndex == ActIndex)
        {
            decimal multiplier = DifficultyPercent / 100m;
            Log.Info(
                $"[{Entry.ModId}] 怪物攻击倍率钩子：monster={dealer.ModelId}, name={dealer.LogName}, " +
                $"target={target?.ModelId.ToString() ?? "null"}, inputAmount={amount}, " +
                $"relicMultiplier={multiplier}, amountAfterThisMultiplier={amount * multiplier}, " +
                $"difficulty={DifficultyPercent}%, props={props}.");
            return multiplier;
        }

        return 1m;
    }

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (player != Owner || Owner.RunState.CurrentActIndex != ActIndex ||
            room is not CombatRoom)
        {
            return false;
        }

        bool modified = false;
        foreach ((CardRarity rarity, Type poolType) in GetBonusCardPools())
        {
            CardPoolModel pool = ModelDb.GetById<CardPoolModel>(ModelDb.GetId(poolType));
            CardCreationOptions options = new(
                [pool],
                CardCreationSource.Encounter,
                CardRarityOddsType.Uniform);
            rewards.Add(new DifficultyCardReward(options, rarity, player));
            modified = true;
        }

        if (ShouldAddRelicReward())
        {
            rewards.Add(new RelicReward(RelicRarity.None, player, player.RunState.Rng.UpFront));
            modified = true;
        }

        return modified;
    }

    public override bool TryModifyCardRewardAlternatives(
        Player player,
        CardReward cardReward,
        List<CardRewardAlternative> alternatives)
    {
        if (player != Owner || cardReward is not DifficultyCardReward)
        {
            return false;
        }

        if (GetAvailableSacrificeRelics(player).Length == 0)
        {
            return false;
        }

        alternatives.Add(new CardRewardAlternative(
            "DYNAMIC_DIFFICULTY_SACRIFICE",
            () => ChooseSacrificeUpgrade(player),
            PostAlternateCardRewardAction.EndSelectionAndCompleteReward));
        return true;
    }

    private static async Task ChooseSacrificeUpgrade(Player player)
    {
        RelicModel[] options = GetAvailableSacrificeRelics(player);
        if (options.Length == 0)
        {
            return;
        }

        RelicModel? selected = await RelicSelectCmd.FromChooseARelicScreen(player, options);
        if (selected is null)
        {
            return;
        }

        await RelicCmd.Obtain(selected, player);
    }

    private static RelicModel[] GetAvailableSacrificeRelics(Player player)
    {
        List<RelicModel> options = [];
        options.Add(ModelDb.Relic<SacrificeStrengthRelic>().ToMutable());
        options.Add(ModelDb.Relic<SacrificeDexterityRelic>().ToMutable());

        if (!player.Relics.OfType<SacrificeSlipperyRelic>().Any())
        {
            options.Add(ModelDb.Relic<SacrificeSlipperyRelic>().ToMutable());
        }

        if (!player.Relics.OfType<SacrificeBufferRelic>().Any())
        {
            options.Add(ModelDb.Relic<SacrificeBufferRelic>().ToMutable());
        }

        return options.ToArray();
    }

    private IEnumerable<(CardRarity Rarity, Type PoolType)> GetBonusCardPools()
    {
        CardRarity[] rarities = RewardTier switch
        {
            1 => [CardRarity.Common, CardRarity.Uncommon],
            2 => [CardRarity.Common, CardRarity.Uncommon],
            3 => [CardRarity.Common, CardRarity.Uncommon],
            4 => [CardRarity.Uncommon, CardRarity.Rare],
            _ => []
        };

        foreach (CardRarity rarity in rarities)
        {
            Type? poolType = GetPoolType(Owner.Character.CardPool.GetType(), rarity);
            if (poolType is null)
            {
                Log.Warn(
                    $"[{Entry.ModId}] 跳过额外卡牌奖励：未支持卡池 " +
                    $"{Owner.Character.CardPool.GetType().Name}/{rarity}。");
                continue;
            }

            yield return (rarity, poolType);
        }
    }

    private bool ShouldAddRelicReward() => RewardTier is 2 or 3 or 4;

    private static Type? GetPoolType(Type characterPoolType, CardRarity rarity)
    {
        string characterPool = characterPoolType.Name;
        return (characterPool, rarity) switch
        {
            ("IroncladCardPool", CardRarity.Common) => typeof(IroncladCommonRewardCardPool),
            ("IroncladCardPool", CardRarity.Uncommon) => typeof(IroncladUncommonRewardCardPool),
            ("IroncladCardPool", CardRarity.Rare) => typeof(IroncladRareRewardCardPool),
            ("SilentCardPool", CardRarity.Common) => typeof(SilentCommonRewardCardPool),
            ("SilentCardPool", CardRarity.Uncommon) => typeof(SilentUncommonRewardCardPool),
            ("SilentCardPool", CardRarity.Rare) => typeof(SilentRareRewardCardPool),
            ("DefectCardPool", CardRarity.Common) => typeof(DefectCommonRewardCardPool),
            ("DefectCardPool", CardRarity.Uncommon) => typeof(DefectUncommonRewardCardPool),
            ("DefectCardPool", CardRarity.Rare) => typeof(DefectRareRewardCardPool),
            ("RegentCardPool", CardRarity.Common) => typeof(RegentCommonRewardCardPool),
            ("RegentCardPool", CardRarity.Uncommon) => typeof(RegentUncommonRewardCardPool),
            ("RegentCardPool", CardRarity.Rare) => typeof(RegentRareRewardCardPool),
            ("NecrobinderCardPool", CardRarity.Common) => typeof(NecrobinderCommonRewardCardPool),
            ("NecrobinderCardPool", CardRarity.Uncommon) => typeof(NecrobinderUncommonRewardCardPool),
            ("NecrobinderCardPool", CardRarity.Rare) => typeof(NecrobinderRareRewardCardPool),
            ("WatcherCardPool", CardRarity.Common) => typeof(WatcherCommonRewardCardPool),
            ("WatcherCardPool", CardRarity.Uncommon) => typeof(WatcherUncommonRewardCardPool),
            ("WatcherCardPool", CardRarity.Rare) => typeof(WatcherRareRewardCardPool),
            ("FoolCardPool", CardRarity.Common) => typeof(FoolCommonRewardCardPool),
            ("FoolCardPool", CardRarity.Uncommon) => typeof(FoolUncommonRewardCardPool),
            ("FoolCardPool", CardRarity.Rare) => typeof(FoolRareRewardCardPool),
            _ => null
        };
    }

    private bool IsPrimaryRelic =>
        Owner.RunState.Players.Count > 0 &&
        Owner.NetId == Owner.RunState.Players[0].NetId;
}

internal sealed class DifficultyCardReward(CardCreationOptions options, CardRarity rarity, Player player)
    : CardReward(options, 3, player)
{
    public override LocString Description => new(
        "gameplay_ui",
        rarity switch
        {
            CardRarity.Common => "DYNAMIC_DIFFICULTY_VOTING_EXTRA_COMMON_CARD",
            CardRarity.Uncommon => "DYNAMIC_DIFFICULTY_VOTING_EXTRA_UNCOMMON_CARD",
            _ => "DYNAMIC_DIFFICULTY_VOTING_EXTRA_RARE_CARD"
        });
}

public sealed class Act2NormalRelic : DifficultyRelic
{
    public override int ActIndex => 1;
    protected override int RewardTier => 1;
}

public sealed class Act2HighRelic : DifficultyRelic
{
    public override int ActIndex => 1;
    protected override int RewardTier => 2;
}

public sealed class Act3VeryHighRelic : DifficultyRelic
{
    public override int ActIndex => 2;
    protected override int RewardTier => 3;
}

public sealed class Act3ExtremeRelic : DifficultyRelic
{
    public override int ActIndex => 2;
    protected override int RewardTier => 4;
}

public sealed class TestStrengthRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    protected override string IconBaseName => "girya";
    protected override string BigIconPath => "res://images/relics/girya.png";
    public override bool IsAllowedInShops => false;

    public override Task BeforeCombatStart()
    {
        return PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            999m,
            Owner.Creature,
            null);
    }
}
