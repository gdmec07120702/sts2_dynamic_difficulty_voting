using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Logging;

namespace DynamicDifficultyVoting.Scripts.Relics;

public abstract class SacrificeUpgradeRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override bool IsStackable => true;
    public override bool ShowCounter => true;
    public override int DisplayAmount => StackCount;
    public override bool IsAllowedInShops => false;

    internal void IncrementStackCountAndRefresh()
    {
        int previousStackCount = StackCount;
        IncrementStackCount();
        InvokeDisplayAmountChanged();
        Log.Info(
            $"[{Entry.ModId}] 献祭遗物叠层：relic={GetType().Name}, owner={Owner.Creature.LogName}, " +
            $"stack={previousStackCount}->{StackCount}.");
    }
}

public sealed class SacrificeStrengthRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "girya";
    protected override string BigIconPath => "res://images/relics/girya.png";

    public override Task BeforeCombatStart()
    {
        Log.Info(
            $"[{Entry.ModId}] 献祭力量应用：owner={Owner.Creature.LogName}, relicStack={StackCount}, " +
            $"strengthToApply={StackCount}.");
        return PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            StackCount,
            Owner.Creature,
            null);
    }
}

public sealed class SacrificeDexterityRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "kunai";
    protected override string BigIconPath => "res://images/relics/kunai.png";

    public override Task BeforeCombatStart()
    {
        Log.Info(
            $"[{Entry.ModId}] 献祭敏捷应用：owner={Owner.Creature.LogName}, relicStack={StackCount}, " +
            $"dexterityToApply={StackCount * 2}.");
        return PowerCmd.Apply<DexterityPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            StackCount * 2,
            Owner.Creature,
            null);
    }
}
