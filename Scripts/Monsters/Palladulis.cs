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
public class Palladulis : AbstractMinosMonster
{
    public override int MinInitialHp => 120;
    public override int MaxInitialHp => MinInitialHp;
    private int Damage1 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 20, 20);

    private int Ritual => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 3, 2);

    public int Intent = 0;

    // 怪物场景
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<RitualPower>(new ThrowingPlayerChoiceContext(), Creature, Ritual, Creature, null);
    }

    private int heal => (int)(Creature.MaxHp * 0.05m);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState run = new MoveState(
            "RUN",
            async targets =>
            {
                await DamageCmd
                    .Attack(Damage1)
                    .FromMonster(this)
                    .WithAttackerAnim("Skill_2", 0.7f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);

                if (Creature.GetPowerAmount<FallPower>() >= 3)
                {
                    await CreatureCmd.Kill(Creature);
                }
            },
            new SingleAttackIntent(Damage1)
        );
        run.FollowUpState = run;
        list.Add(run);
        return new MonsterMoveStateMachine(list, run);
    }

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource
    )
    {
        if ((dealer == Creature && result.UnblockedDamage > 0) || IsInPlay)
        {
            await PowerCmd.Apply<FallPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        }
    }

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength
    )
    {
        Creature soilder1 = Creature.CombatState!.CreateCreature(
            ModelDb.Monster<MinosSpearSoilder>().ToMutable(),
            MegaCrit.Sts2.Core.Combat.CombatSide.Enemy,
            "first"
        );
        Creature soilder2 = Creature.CombatState.CreateCreature(
            ModelDb.Monster<MinosSpearSoilder>().ToMutable(),
            MegaCrit.Sts2.Core.Combat.CombatSide.Enemy,
            "second"
        );

        await CreatureCmd.Add(soilder1);
        await CreatureCmd.Add(soilder2);

        await CreatureCmd.Stun(soilder1);
        await CreatureCmd.Stun(soilder2);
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
