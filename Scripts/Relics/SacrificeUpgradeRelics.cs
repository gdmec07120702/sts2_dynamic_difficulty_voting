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
    public override string PackedIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_strength_preview.png";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_strength.png";

    public override Task BeforeCombatStart()
    {
        return PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            1,
            Owner.Creature,
            null);
    }
}

public sealed class SacrificeDexterityRelic : SacrificeUpgradeRelic
{
    public override string PackedIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_dexterity_preview.png";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_dexterity.png";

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
    public override string PackedIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_slippery_preview.png";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_slippery.png";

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
    public override string PackedIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_buffer_preview.png";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => "res://DynamicDifficultyVoting/images/relics/sacrifice_buffer.png";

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
