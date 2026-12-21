using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Relics;

[RegisterRelic(typeof(SharedRelicPool))]
public class IceBlock : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [];

    public override RelicAssetProfile AssetProfile =>
        new(
            // 小图标（原版85x85）
            IconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 轮廓图标（原版85x85）
            IconOutlinePath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 大图标（原版256x256）
            BigIconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png"
        );

    private int _accumulatedDamage = 0;

    [SavedProperty]
    public int AccumulatedDamage
    {
        get { return _accumulatedDamage; }
        set
        {
            AssertMutable();
            _accumulatedDamage = value;
        }
    }

    private Creature? Dealer;

    public override decimal ModifyHpLostAfterOstyLate(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        DamagePreviewTiming timing
    )
    {
        if (target != Owner.Creature)
        {
            return amount;
        }
        if (amount < target.CurrentHp)
        {
            AccumulatedDamage += (int)amount;
            return amount;
        }
        else
        {
            if (AccumulatedDamage > 0 && props.HasFlag(ValueProp.Move))
            {
                Dealer = dealer;
                return 0;
            }
            return amount;
        }
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        Flash();
        if (Dealer != null)
        {
            await CreatureCmd.Damage(
                new ThrowingPlayerChoiceContext(),
                Dealer,
                new DamageVar(AccumulatedDamage, ValueProp.Unpowered | ValueProp.SkipHurtAnim),
                Owner.Creature
            );
            AccumulatedDamage = 0;
            Dealer = null;
        }
    }
}
