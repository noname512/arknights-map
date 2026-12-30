using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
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
    public override int MinInitialHp => 99999999;
    public override int MaxInitialHp => MinInitialHp;
    private int Damage1 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 15, 13);
    private int Damage2 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 9);
    private int Damage3 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);
    
    public int Intent = 0;
    // 怪物场景
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");

    public override async Task AfterAddedToRoom()
    {
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
        await CreatureCmd.TriggerAnim(Creature, "Start", 0);
        
    }

    private int heal => (int)(Creature.MaxHp * 0.05m);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack1 = new MoveState(
            "ATTACK1",
            async targets =>
            {
                AttackCommand command = await DamageCmd
                    .Attack(Damage1)
                    .FromMonster(this)
                    .WithAttackerAnim("Skill_1", 0.7f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .WithHitCount(2)
                    .Execute(null);

                if (command.Results.SelectMany((List<DamageResult> r) => r).Sum((DamageResult r) => r.UnblockedDamage) > 0)
                {
                    foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                    {
                        if (target.Monster is not Pool)
                        {
                            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), target, 2m, Creature, null);
                        }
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
                await CreatureCmd.TriggerAnim(Creature, "Skill_3_Begin", 0);
                await DamageCmd
                    .Attack(Damage3)
                    .FromMonster(this)                    
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);
                foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                {
                    if (target.Monster is not Pool)
                    {
                        await CreatureCmd.Heal(target, heal);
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
                    if (target.Monster is Pool pool)
                    {
                        await CreatureCmd.Heal(target, pool.Water);
                        
                    }
                }
            },
        new BuffIntent());

        ConditionalBranchState pallasintent = new ConditionalBranchState("PALLAS_INTENT");
        pallasintent.AddState(attack1, () => Intent == 1 && IsInPlay);
        pallasintent.AddState(attack2, () => Intent == 2 && IsInPlay);
        pallasintent.AddState(attack3, () => Intent == 3 && IsInPlay);
        pallasintent.AddState(water, () => !IsInPlay);

        attack1.FollowUpState = pallasintent;
        attack2.FollowUpState = pallasintent;
        attack3.FollowUpState = pallasintent;
        water.FollowUpState = pallasintent;


        list.Add(attack1);
        list.Add(attack2);
        list.Add(attack3);
        list.Add(water);

        

        return new MonsterMoveStateMachine(list, water);
    }

    

    

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState1 = new AnimState("Attack");
        AnimState attackState2 = new AnimState("Skill_2");
        AnimState attackState3Begin = new AnimState("Skill_3_Begin");
        AnimState attackState3Loop = new AnimState("Skill_3_Loop", isLooping: true);
        AnimState attackState3End = new AnimState("Skill_3_End");

        AnimState dieState = new AnimState("Die");
        AnimState startState = new AnimState("Start");
        attackState1.NextState = idleState;
        attackState2.NextState = idleState;
        attackState3Begin.NextState = attackState3Loop;
        attackState3End.NextState = idleState;
        startState.NextState = idleState;
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState1);
        creatureAnimator.AddAnyState("Skill_2", attackState2);
        creatureAnimator.AddAnyState("Skill_3_Begin", attackState3Begin);
        creatureAnimator.AddAnyState("Skill_3_Loop", attackState3Loop);
        creatureAnimator.AddAnyState("Skill_3_End", attackState3End);
        creatureAnimator.AddAnyState("Dead", dieState);
        creatureAnimator.AddAnyState("Start", startState);
        return creatureAnimator;
    }
}
