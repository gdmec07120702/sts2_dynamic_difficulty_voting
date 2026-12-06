using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace DynamicDifficultyVoting.Scripts.Relics;

public abstract class SacrificeUpgradeRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override bool IsStackable => true;
    public override bool IsAllowedInShops => false;
}

public sealed class SacrificeStrengthRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "girya";
    protected override string BigIconPath => "res://images/relics/girya.png";

    public override Task BeforeCombatStart()
    {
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
        return PowerCmd.Apply<DexterityPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            StackCount * 2,
            Owner.Creature,
            null);
    }
}

public sealed class SacrificeEnergyRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "happyflower";
    protected override string BigIconPath => "res://images/relics/happyflower.png";

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner)
        {
            return amount;
        }

        return amount + StackCount / 3;
    }
}
