using ArknightsMap.Scripts.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Powers;

[RegisterPower]
public class WelcomePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<Milk>()];

    public override PowerAssetProfile AssetProfile =>
        new(IconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png", BigIconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png");

    private int _milkCounter;

private int MilkRequired => 4 * (Owner?.CombatState?.Players.Count ?? 1);

public override int DisplayAmount => MilkRequired - _milkCounter;

public override async Task AfterCardPlayedLate(
    PlayerChoiceContext choiceContext, CardPlay cardPlay)
{
    if (cardPlay.Card is not Milk)
    {
        return;
    }

    _milkCounter++;
    bool shouldGainStrength = _milkCounter >= MilkRequired;
    if (shouldGainStrength)
    {
        _milkCounter = 0;
    }

    InvokeDisplayAmountChanged();

    if (shouldGainStrength)
    {
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1m, null, null);
    }
}
}
