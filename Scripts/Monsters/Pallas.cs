using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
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
public class Pallas : AbstractMinosMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 180, 168);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 180, 168);
    private int Damage1 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 15, 13);
    private int Damage2 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 9);
    private int Damage3 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 9, 8);
    

    // 怪物场景
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");

    public override async Task AfterAddedToRoom()
    {
        await CreatureCmd.TriggerAnim(Creature, "Start", 0);
        
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack1 = new MoveState(
            "ATTACK1",
            async targets =>
            {
                await DamageCmd
                    .Attack(Damage1)
                    .FromMonster(this)
                    .WithAttackerAnim("Skill_1", 0.7f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .WithHitCount(2)
                    .Execute(null);

                foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                {
                    if (target.Monster is not Pool)
                    {
                        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), target, 2m, Creature, null);
                    }
                }    
            },
            new MultiAttackIntent(Damage1, 2),
            new BuffIntent()
        );
        MoveState attack2 = new MoveState(
            "ATTACK2",
            async targets =>
            {
                await DamageCmd
                    .Attack(Damage2)
                    .FromMonster(this)
                    .WithAttackerAnim("Skill_2", 0.7f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);

                foreach (Creature target in targets)
                {
                    await PowerCmd.Apply<RingingPower>(new ThrowingPlayerChoiceContext(), target, 1m, Creature, null);
                }
            },
            new SingleAttackIntent(Damage2),
            new DebuffIntent()
        );


        MoveState attack3 = new MoveState(
            "ATTACK3",
            async targets =>{
                await DamageCmd
                    .Attack(Damage3)
                    .FromMonster(this)
                    .WithAttackerAnim("Skill_3", 0.7f)
                    
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);
                foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                {
                    if (target.Monster is not Pool)
                    {
                        await CreatureCmd.Heal(target, 10);
                    }
                }   
            },
            new MultiAttackIntent(Damage3, 3),
            new HealIntent()
        );

        MoveState water = new MoveState(
            "WATER", 
            async targets =>
            {
                foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                {
                    if (target.Monster is Pool)
                    {
                        await CreatureCmd.Heal(target, 2);
                    }
                }
            },
        new BuffIntent());

        

        list.Add(attack1);
        list.Add(attack2);
        list.Add(attack3);
        list.Add(water);

        return new MonsterMoveStateMachine(list, attack1);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState1 = new AnimState("Skill_1");
        AnimState attackState2 = new AnimState("Skill_2");
        AnimState attackState3 = new AnimState("Skill_3");
        AnimState dieState = new AnimState("Die");
        AnimState startState = new AnimState("Start");
        attackState1.NextState = idleState;
        attackState2.NextState = idleState;
        attackState3.NextState = idleState;
        startState.NextState = idleState;
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Skill_1", attackState1);
        creatureAnimator.AddAnyState("Skill_2", attackState2);
        creatureAnimator.AddAnyState("Skill_3", attackState3);
        creatureAnimator.AddAnyState("Dead", dieState);
        creatureAnimator.AddAnyState("Start", startState);
        return creatureAnimator;
    }
}
