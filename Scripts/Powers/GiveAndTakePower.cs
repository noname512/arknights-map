using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Powers;

[RegisterPower]
public class GiveAndTakePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Exceed", 0), new IntVar("Dread", AscensionHelper.IsDread() ? 1 : 0)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => HoverTipFactory.FromPowerWithPowerHoverTips<FlamingDamagePower>();
    public override int DisplayAmount => DynamicVars["Exceed"].IntValue;

    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override PowerAssetProfile AssetProfile =>
        new(IconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png", BigIconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png");

    public void Exceed(decimal amount)
    {
        DynamicVars["Exceed"].BaseValue += amount;
        InvokeDisplayAmountChanged();
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Owner != dealer || Target != target || !Owner.IsMonster)
        {
            return 0;
        }
        if (!props.IsPoweredAttack())
        {
            return 0;
        }

        int extraDmg = 0;
        if (AscensionHelper.IsDread())
        {
            extraDmg = (int)(DynamicVars["Exceed"].BaseValue / 10);
        }
        if (Owner.Monster!.NextMove.StateId == "RETURN_FIRE1")
        {
            return extraDmg + DynamicVars["Exceed"].BaseValue / (AscensionHelper.IsDread() ? 4 : 2);
        }
        if (Owner.Monster.NextMove.StateId == "RETURN_FIRE2")
        {
            return extraDmg + DynamicVars["Exceed"].BaseValue;
        }
        return extraDmg;
    }

    public void Return(decimal amount)
    {
        DynamicVars["Exceed"].BaseValue -= amount;
        InvokeDisplayAmountChanged();
    }
}
