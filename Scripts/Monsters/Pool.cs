using ArknightsMap.Scripts.Cards;
using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class Pool : ModMonsterTemplate
{
    


    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 5, 5);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 5, 5);

    public override async Task AfterAddedToRoom()
    {
        
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Creature, 0.8m*Creature.MaxHp, ValueProp.Unpowered, Creature);
        await PowerCmd.Apply<PoolPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    }

    public override bool ShouldDie(Creature creature)
    {
        if (creature != Creature) return true;
        return false;
    }

    public int Water => (int)(Creature.MaxHp * 0.2f);

    // 怪物场景
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");

    private string GetAttackSfx() => "Attack";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();

        MoveState water = new MoveState(
            "WATER",
            async targets =>
            {
                await CreatureCmd.Heal(Creature, Water, true);
            },
            new HealIntent()
        );

        water.FollowUpState = water;
        list.Add(water);
        return new MonsterMoveStateMachine(list, water);
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && Creature.CurrentHp == Creature.MaxHp)
        {
            await CreatureCmd.Damage(choiceContext, Creature, Creature.MaxHp-1, ValueProp.Unblockable, Creature);
            foreach (Creature c in participants)
            {
                
                if (c.Monster is not Pool)
                {
                    await PowerCmd.Apply<InPlayEnemyPower>(choiceContext, c, 1, Creature, null);
                    if (c.Monster is Pallas pallas)
                    {
                        if (pallas.Intent < 3)
                        {
                            pallas.Intent++;
                        }
                        else
                        {
                            pallas.Intent = 1;
                        }
                    }

                    if (c.Monster is Xanthos xanthos)
                    {
                        await CreatureCmd.TriggerAnim(c, "Revive_Begin", 0);
                    }
                }
            }
            foreach (Creature c in Creature.CombatState.GetOpponentsOf(Creature))
            {
                if (c.Player is not null)
                {
                    await PowerCmd.Apply<InPlayPlayerPower>(choiceContext, c, 1, Creature, null);
                }
            }
        }
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        if (canonicalPower is DoomPower && target == Creature)
        {
            modifiedAmount = 0m;
            return true;
        }
        return base.TryModifyPowerAmountReceived(canonicalPower, target, amount, applier, out modifiedAmount);
    }

    public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        if (power is DoomPower && power.Target == Creature)
        {
            await CreatureCmd.Heal(Creature, Water, true);
        }
    }


    bool _hit;
    public override decimal ModifyHpLostAfterOstyLate(Creature t, decimal a, ValueProp p,
        Creature? d, CardModel? c, DamagePreviewTiming tm)
    {
        if (t != Creature || a <= 0m || tm != DamagePreviewTiming.None || d == Creature) return a;
        _hit = true;
        return 0m;
    }
    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (!_hit) return;
        _hit = false;
        await CreatureCmd.Heal(Creature, Water, true);
    }

    


    
}
