using ArknightsMap.Scripts.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;

namespace ArknightsMap.Scripts.Dominions;

public class HaroldCraigavonDominion : DominionModel
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromCardWithCardHoverTips<Cold>();

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player)
        {
            foreach (Creature c in participants)
            {
                if (c.IsPlayer)
                {
                    Player p = c.Player!;
                    var hand = p.PlayerCombatState!.Hand.Cards;
                    if (hand.Count > 0)
                    {
                        CardModel card = hand.TakeRandom(1, p.RunState.Rng.CombatCardSelection).First();
                        CardPileAddResult? result = await CardCmd.TransformTo<Cold>(card);
                        if (result.HasValue)
                        {
                            await CardCmd.AutoPlay(choiceContext, result.Value.cardAdded, null);
                        }
                    }
                }
            }
        }
    }
}
