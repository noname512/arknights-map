using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Powers;

[RegisterPower]
public class TransportPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override PowerAssetProfile AssetProfile =>
        new(IconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png", BigIconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png");

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            List<CardModel> attackCards = new();
            foreach (CardModel c in Owner.Player.PlayerCombatState!.Hand.Cards)
            {
                if (c.Type == CardType.Attack)
                {
                    attackCards.Add(c);
                }
            }
            if (attackCards.Count > 0)
            {
                CardModel? chosen = attackCards.TakeRandom(1, Owner.Player.RunState.Rng.CombatCardSelection).FirstOrDefault();
                if (chosen != null)
                {
                    chosen.DynamicVars.Damage.UpgradeValueBy(Amount);
                }
            }

            
        }
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            //传过去
            List<Creature> participants = new();
            foreach (Creature c in Owner.CombatState!.GetTeammatesOf(Owner))
            {
                if (c.Player != null)
                {
                    participants.Add(c);
                }
            }

            if (participants.Count == 0)
            {
                await PowerCmd.Apply<TransportPower>(choiceContext, Owner, 3, Owner, null);
            }
            else
            {
                Creature? OtherOne = participants.FirstOrDefault(c => c != Owner && c.Player != null);
                if (OtherOne != null)
                {
                    await PowerCmd.Apply<TransportPower>(choiceContext, OtherOne, Amount + 3, OtherOne, null);
                    await PowerCmd.Remove(this);
                }
            }
        }
    }
}