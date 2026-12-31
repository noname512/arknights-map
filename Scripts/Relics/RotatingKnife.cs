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
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace ArknightsMap.Scripts.Relics;

[RegisterRelic(typeof(SharedRelicPool))]
public sealed class RotatingKnife : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turn", 2)];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [];

    public bool HasTriggered = false;

    public override bool ShowCounter => true;

    [SavedProperty] public int Turn { get; set; } 

    public override int DisplayAmount => Turn;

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
        && cardPlay.Card.TargetType == TargetType.AnyEnemy
        && Turn >= DynamicVars["Turn"].BaseValue)
        {
            if (!HasTriggered)
            {
                HasTriggered = true;
                CardModel c = cardPlay.Card.CreateClone();
                c.AddKeyword(Utils.HalfKeyword.Keyword);
                var enemies = Owner.Creature.CombatState!
                .GetOpponentsOf(Owner.Creature).ToList();
                foreach (Creature? cr in enemies)
                {
                    if (cr is null || !cr.IsAlive) continue;
                    CardModel crcopy = c.CreateClone();
                    await CardCmd.AutoPlay(choiceContext, crcopy, cr, AutoPlayType.None);
                    await CardPileCmd.RemoveFromCombat(crcopy);
                }
            }
            Turn = 0;
            Status = RelicStatus.Disabled;
            InvokeDisplayAmountChanged();
        }
    }

    

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player)
        {
            if (Turn < DynamicVars["Turn"].BaseValue)
            {
                Turn++;
                if (Turn >= DynamicVars["Turn"].BaseValue)
                {
                    Status = RelicStatus.Active;
                }
            }
            InvokeDisplayAmountChanged();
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
