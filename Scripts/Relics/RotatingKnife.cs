using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using MegaCrit.Sts2.Core.ValueProps;

namespace ArknightsMap.Scripts.Relics;

[RegisterRelic(typeof(SharedRelicPool))]
public sealed class RotatingKnife : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [];

    public bool HasTriggered = false;

    public override RelicAssetProfile AssetProfile =>
        new(
            // 小图标（原版85x85）
            IconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 轮廓图标（原版85x85）
            IconOutlinePath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 大图标（原版256x256）
            BigIconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png"
        );

    public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner 
        && cardPlay.Card.Type == CardType.Attack 
        && cardPlay.Card.TargetType == TargetType.AnyEnemy)
        {
            if (!HasTriggered)
            {
                HasTriggered = true;
                CardModel c = cardPlay.Card.CreateClone();
                c.AddKeyword(Utils.HalfKeyword.Keyword);
                foreach (Creature? cr in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature))
                {
                    if (cr is not null)
                    {
                        CardModel crcopy = c.CreateClone();
                        await CardCmd.AutoPlay(choiceContext, crcopy, cr, AutoPlayType.Default);
                        await CardPileCmd.RemoveFromCombat(crcopy);
                    }
                }
            }
        }
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player)
        {
            HasTriggered = false;
        }
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource?.Keywords.Contains(Utils.HalfKeyword.Keyword) == true && cardSource?.Owner == Owner)
        {
            return 0.5m;
        }
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }

    

    
}
