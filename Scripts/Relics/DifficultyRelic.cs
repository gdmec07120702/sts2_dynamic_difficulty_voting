using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;

namespace DynamicDifficultyVoting.Scripts.Relics;

public abstract class DifficultyRelic : RelicModel
{
    public abstract int DifficultyPercent { get; }
    public abstract int ActIndex { get; }
    protected abstract int RewardTier { get; }

    public override RelicRarity Rarity => RelicRarity.Event;
    protected override string IconBaseName => "girya";
    protected override string BigIconPath => "res://images/relics/girya.png";
    public override bool IsAllowedInShops => false;

    public static bool IsDifficultyRelic(RelicModel relic) => relic is DifficultyRelic;

    public override Task BeforeCombatStart()
    {
        if (!IsPrimaryRelic || Owner.RunState.CurrentActIndex != ActIndex)
        {
            return Task.CompletedTask;
        }

        ICombatState? combatState = Owner.Creature.CombatState;
        if (combatState is null)
        {
            return Task.CompletedTask;
        }

        foreach (Creature enemy in combatState.Enemies.Where(static creature => creature.IsMonster))
        {
            ScaleMonsterHealth(enemy);
        }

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
        int scaledHp = (int)Math.Ceiling(creature.MaxHp * DifficultyPercent / 100d);
        creature.SetMaxHpInternal(scaledHp);
        creature.SetCurrentHpInternal(scaledHp);
    }

    public override decimal ModifyDamageMultiplicative(
        Creature target,
        decimal amount,
        MegaCrit.Sts2.Core.ValueProps.ValueProp props,
        Creature dealer,
        CardModel cardSource,
        MegaCrit.Sts2.Core.Entities.Cards.CardPlay cardPlay)
    {
        if (IsPrimaryRelic && dealer.IsEnemy && dealer.IsMonster && Owner.RunState.CurrentActIndex == ActIndex)
        {
            return DifficultyPercent / 100m;
        }

        return 1m;
    }

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom room)
    {
        if (!IsPrimaryRelic || player != Owner || Owner.RunState.CurrentActIndex != ActIndex ||
            room is not CombatRoom || RewardTier != 4)
        {
            return false;
        }

        if (rewards.Any(static reward => reward is RelicReward))
        {
            return false;
        }

        rewards.Add(new RelicReward(RelicRarity.None, player));
        return true;
    }

    public override bool TryModifyCardRewardOptions(
        Player player,
        List<CardCreationResult> cardRewardOptions,
        CardCreationOptions creationOptions)
    {
        if (!IsPrimaryRelic || player != Owner || Owner.RunState.CurrentActIndex != ActIndex ||
            creationOptions.Source != CardCreationSource.Encounter)
        {
            return false;
        }

        CardRarity[] bonusRarities = RewardTier switch
        {
            1 => [CardRarity.Common],
            2 => [CardRarity.Uncommon, CardRarity.Common],
            3 or 4 => [CardRarity.Uncommon, CardRarity.Rare],
            _ => []
        };

        bool modified = false;
        foreach (CardRarity rarity in bonusRarities)
        {
            Func<CardModel, bool>? originalFilter = creationOptions.CardPoolFilter;
            CardCreationOptions filteredOptions = new(
                creationOptions.CardPools,
                creationOptions.Source,
                creationOptions.RarityOdds,
                card => (originalFilter?.Invoke(card) ?? true) && card.Rarity == rarity);
            filteredOptions.WithFlags(creationOptions.Flags | CardCreationFlags.NoModifyHooks);
            CardCreationResult? bonus = CardFactory.CreateForReward(player, 1, filteredOptions).FirstOrDefault();
            if (bonus is null)
            {
                continue;
            }

            cardRewardOptions.Add(bonus);
            modified = true;
        }

        return modified;
    }

    private bool IsPrimaryRelic =>
        Owner.RunState.Players.Count > 0 &&
        Owner.NetId == Owner.RunState.Players[0].NetId;
}

public sealed class Act2NormalRelic : DifficultyRelic
{
    public override int DifficultyPercent => DynamicDifficultySettings.Act2NormalPercent;
    public override int ActIndex => 1;
    protected override int RewardTier => 1;
}

public sealed class Act2HighRelic : DifficultyRelic
{
    public override int DifficultyPercent => DynamicDifficultySettings.Act2HighPercent;
    public override int ActIndex => 1;
    protected override int RewardTier => 2;
}

public sealed class Act3VeryHighRelic : DifficultyRelic
{
    public override int DifficultyPercent => DynamicDifficultySettings.Act3VeryHighPercent;
    public override int ActIndex => 2;
    protected override int RewardTier => 3;
}

public sealed class Act3ExtremeRelic : DifficultyRelic
{
    public override int DifficultyPercent => DynamicDifficultySettings.Act3ExtremePercent;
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
