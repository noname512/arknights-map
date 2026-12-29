using ArknightsMap.Scripts.Powers;
using ArknightsMap.Scripts.Utils;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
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
public class MinosStudent : AbstractMinosMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 90, 90);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 100, 100);

    private int heal => (int)(Creature.MaxHp * 0.1m);
    private int heal_die => (int)(Creature.MaxHp * 0.2m);
    private int Attack_1 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 9, 8);

    private int Attack_2 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 5, 5);

    private int vigor => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 3, 2);

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    
    public int StarterMoveIdx
{
    get => _starterMoveIdx;
    set { AssertMutable(); _starterMoveIdx = value; }
}
    private int _starterMoveIdx;
    public override async Task AfterAddedToRoom()
    {
        
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack_1 = new MoveState(
            "ATTACK_1",
           async targets =>
            {
                await DamageCmd
                    .Attack(Attack_1)
                    .FromMonster(this)
                    .WithAttackerAnim("Attack", 0.5f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);    
            },
            new SingleAttackIntent(Attack_1)
        );

        MoveState attack_2 = new MoveState(
            "ATTACK_2",
           async targets =>
            {
                await DamageCmd
                    .Attack(Attack_2)
                    .FromMonster(this)
                    .WithAttackerAnim("Attack", 0.5f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);

                foreach (Creature c in targets)
                {
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), c, 1, c, null);
                }        
            },
            [new SingleAttackIntent(Attack_2), new DebuffIntent()]
        );

        MoveState heal_pool = new MoveState(
            "HEAL_POOL",
           async targets =>
            {
                if (Creature?.CombatState is not { } combatState)
                {
                    return;
                }

                foreach (Creature c in combatState.GetTeammatesOf(Creature))
                {
                    
                    if (c.Monster is not Pool pool)
                    {
                        await CreatureCmd.Heal(c, heal, false);
                        await PowerCmd.Apply<VigorPower>(new ThrowingPlayerChoiceContext(), c, vigor, c, null);
                    }
                    else
                    {
                        await CreatureCmd.Heal(c, pool.Water, false);
                    }
                }
            },
            [new HealIntent(), new BuffIntent()]
        );

        

        attack_1.FollowUpState = attack_2;
        attack_2.FollowUpState = heal_pool;
        heal_pool.FollowUpState = attack_1;

        list.Add(attack_1);
        list.Add(attack_2);
        list.Add(heal_pool);

        return new MonsterMoveStateMachine(list, (StarterMoveIdx % 3) switch { 0 => attack_1, 1 => attack_2, _ => heal_pool });
    }

    public override async Task BeforeDeath(Creature creature)
    {
        foreach (Creature c in Creature.CombatState.GetTeammatesOf(Creature))
                {
                    
                    if (c.Monster is not Pool pool)
                    {
                        await CreatureCmd.Heal(c, heal_die, false);
                    }
                    else
                    {
                        await CreatureCmd.Heal(c, 2 * pool.Water, false);
                    }
                }
    }
    

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState dieState = new AnimState("Die");
        AnimState changeState = new AnimState("Change");

        AnimState idle2State = new AnimState("Idle_2", isLooping: true);
        AnimState attack2State = new AnimState("Attack_2");
        AnimState die2State = new AnimState("Die_2");
        
        attackState.AddNextState(idleState);
        attack2State.AddNextState(idle2State);
        changeState.AddNextState(idle2State);
    
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Idle", idleState);
        creatureAnimator.AddAnyState("Die", dieState);
        creatureAnimator.AddAnyState("Attack_2", attack2State);
        creatureAnimator.AddAnyState("Idle_2", idle2State);
        creatureAnimator.AddAnyState("Die_2", die2State);

        creatureAnimator.AddAnyState("Change", changeState);

        return creatureAnimator;
    }

    
}