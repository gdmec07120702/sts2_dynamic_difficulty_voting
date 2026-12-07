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
    public override bool IsStackable => false;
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
            2,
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
            2,
            Owner.Creature,
            null);
    }
}

public sealed class SacrificeSlipperyRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "ornamental_fan";
    protected override string BigIconPath => "res://images/relics/ornamental_fan.png";

    public override Task BeforeCombatStart()
    {
        return PowerCmd.Apply<SlipperyPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            2,
            Owner.Creature,
            null);
    }
}

public sealed class SacrificeBufferRelic : SacrificeUpgradeRelic
{
    protected override string IconBaseName => "anchor";
    protected override string BigIconPath => "res://images/relics/anchor.png";

    public override Task BeforeCombatStart()
    {
        return PowerCmd.Apply<BufferPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            1,
            Owner.Creature,
            null);
    }
}
