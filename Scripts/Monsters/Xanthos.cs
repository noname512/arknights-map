using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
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
public class Xanthos : AbstractMinosMonster
{
    public override int MinInitialHp => 300;
    public override int MaxInitialHp => MinInitialHp;
    private int Damage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);

    public int Phase = 1;

    // 怪物场景
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");

    public override async Task AfterAddedToRoom()
    {
        await CreatureCmd.TriggerAnim(Creature, "Start", 0);
        await PowerCmd.Apply<SurroundedPower>(new ThrowingPlayerChoiceContext(), CombatState.GetOpponentsOf(Creature), 1m, Creature, null);
        await PowerCmd.Apply<BackAttackRightPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private int Summon => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 200, 150);

    private bool ShouldSummon => (IsInPlay || Creature.CurrentHp <= Summon) && Phase == 1;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack = new MoveState(
            "ATTACK",
            async targets =>
            {
                AttackCommand command = await DamageCmd
                    .Attack(Damage)
                    .FromMonster(this)
                    .WithAttackerAnim("Attack", 0.7f)
                    .OnlyPlayAnimOnce()
                    .WithWaitBeforeHit(0.5f, 0.5f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .WithHitCount(3)
                    .Execute(null);

                if (Creature.HasPower<ContemptPower>())
                {
                    await PowerCmd.Remove(Creature.GetPower<ContemptPower>());
                }
            },
            new MultiAttackIntent(Damage, 3)
        );
        MoveState block = new MoveState(
            "BLOCK",
            async targets =>
            {
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2m, Creature, null);
                await CreatureCmd.GainBlock(Creature, 20, ValueProp.Unpowered, null);
                foreach (Creature target in CombatState.GetTeammatesOf(Creature))
                {
                    if (target.Monster is Ithakos)
                    {
                        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), target, 2m, Creature, null);
                        await CreatureCmd.GainBlock(target, 20, ValueProp.Unpowered, null);
                    }
                }
            },
            new DefendIntent(),
            new BuffIntent()
        );

        MoveState debuff = new MoveState(
            "DEBUFF",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Skill_3_Begin", 0);

                foreach (Creature target in targets)
                {
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 1m, Creature, null);
                    await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, 1m, Creature, null);
                    await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), target, 1m, Creature, null);
                }
            },
            new DebuffIntent()
        );

        MoveState summon = new MoveState(
            "SUMMON",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Revive_End", 0);
                await CreatureCmd.Add<Ithakos>(CombatState, "second_left");
                Phase = 2;
            },
            new BuffIntent()
        );

        attack.FollowUpState = block;
        block.FollowUpState = debuff;
        debuff.FollowUpState = attack;

        summon.FollowUpState = attack;

        list.Add(attack);
        list.Add(block);
        list.Add(debuff);
        list.Add(summon);

        return new MonsterMoveStateMachine(list, attack);
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (
            side == CombatSide.Player
            && Creature
                .CombatState!.GetOpponentsOf(Creature)
                .Any(c => c.Player != null && c.GetPower<SurroundedPower>()!.Facing == SurroundedPower.Direction.Left)
        )
        {
            await PowerCmd.Apply<ContemptPower>(new ThrowingPlayerChoiceContext(), CombatState.GetOpponentsOf(Creature), 3m, Creature, null);
        }

        if (side == CombatSide.Enemy && IsInPlay && Phase == 1)
        {
            await CreatureCmd.TriggerAnim(Creature, "Revive_Begin", 0);
            await CreatureCmd.Stun(Creature, "summon");
            Phase = 2;
        }
    }

    public override async Task AfterDamageReceivedLate(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource
    )
    {
        if (target == Creature && Creature.CurrentHp <= Summon && Phase == 1)
        {
            await CreatureCmd.TriggerAnim(Creature, "Revive_Begin", 0);
            await CreatureCmd.Stun(Creature, "SUMMON");
            Phase = 2;
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState1 = new AnimState("Attack");
        AnimState movebeginState = new AnimState("Move_2_Begin");
        AnimState moveloopState = new AnimState("Move_2_Loop", isLooping: true);

        AnimState revivebeginState = new AnimState("Revive_Begin");
        AnimState reviveloopState = new AnimState("Revive_Loop", isLooping: true);
        AnimState reviveendState = new AnimState("Revive_End");

        AnimState dieState = new AnimState("Die");
        AnimState startState = new AnimState("Start");
        attackState1.NextState = idleState;
        movebeginState.NextState = moveloopState;
        startState.NextState = idleState;
        revivebeginState.NextState = reviveloopState;
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState1);
        creatureAnimator.AddAnyState("Move_2_Begin", movebeginState);
        creatureAnimator.AddAnyState("Move_2_Loop", moveloopState);
        creatureAnimator.AddAnyState("Revive_Begin", revivebeginState);
        creatureAnimator.AddAnyState("Revive_Loop", reviveloopState);
        creatureAnimator.AddAnyState("Revive_End", reviveendState);
        creatureAnimator.AddAnyState("Dead", dieState);
        creatureAnimator.AddAnyState("Start", startState);
        return creatureAnimator;
    }
}
