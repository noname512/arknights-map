using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace MegaCrit.Sts2.Core.Models.Dread.Dominions;

public class DegenbrecherDominion : DominionModel
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FrailPower>(2), HoverTipFactory.FromPower<DexterityPower>(-2)];

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        if (room is CombatRoom combatRoom)
        {
            await PowerCmd.Apply<FrailPower>(
                new ThrowingPlayerChoiceContext(),
                combatRoom.CombatState.Players.Select((Player p) => p.Creature),
                2m,
                null,
                null
            );
            await PowerCmd.Apply<DexterityPower>(
                new ThrowingPlayerChoiceContext(),
                combatRoom.CombatState.Players.Select((Player p) => p.Creature),
                -2m,
                null,
                null
            );
        }
    }
}
