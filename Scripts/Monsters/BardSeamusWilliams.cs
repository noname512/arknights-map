using ArknightsMap.Scripts.Powers;
using ArknightsMap.Scripts.Utils;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class BardSeamusWilliams : AbstractSnowyMountainMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 555, 540);
    public override int MaxInitialHp => MinInitialHp;

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    private int AtkDmg1 => 48;
    private int AtkDmg2 => 12;
    private int AtkDmg3 => 4;
    private int BlinkDmg => 35;
    private int facing = 0;
    private ConditionalBranchState conditionalBranchState = new ConditionalBranchState("COND");

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<AdvantageousTerrainPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        await PowerCmd.Apply<SkilledPower>(new ThrowingPlayerChoiceContext(), Creature, 8, Creature, null);
        facing = -1;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack1 = new MoveState(
            "ATTACK1",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.87f);
                await DamageCmd.Attack(AtkDmg1).WithHitCount(2).FromMonster(this).WithNoAttackerAnim().Execute(null);
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null);
            },
            new MultiAttackIntent(AtkDmg1, 2)
        );
        MoveState attack2 = new MoveState(
            "ATTACK2",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.87f);
                await DamageCmd.Attack(AtkDmg1).FromMonster(this).WithNoAttackerAnim().Execute(null);
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null);
            },
            new SingleAttackIntent(AtkDmg1)
        );
        MoveState attack3 = new MoveState(
            "ATTACK3",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.87f);
                await DamageCmd.Attack(AtkDmg2).WithHitCount(2).FromMonster(this).WithNoAttackerAnim().Execute(null);
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null);
            },
            new MultiAttackIntent(AtkDmg2, 2)
        );
        MoveState attack4 = new MoveState(
            "ATTACK4",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.87f);
                await DamageCmd.Attack(AtkDmg3).WithHitCount(3).FromMonster(this).WithNoAttackerAnim().Execute(null);
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null);
            },
            new MultiAttackIntent(AtkDmg3, 3)
        );
        MoveState blink = new MoveState(
            "BLINK",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Skill_Begin", 0.5f);
                await DamageCmd.Attack(BlinkDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
                int CurPos = CreaturePositions.PositionOfCreature(Creature);
                CreaturePositions.MoveTo(Creature, CurPos + facing * 2);
                await CreatureCmd.TriggerAnim(Creature, "Skill_End", 0f);
                await Cmd.Wait(1.5f);
                facing = -facing;
                Creature.GetCreatureNode()!.Body.Scale *= new Vector2(-1f, 1f);
                List<Creature> list = new List<Creature>();
                foreach (Creature c in CombatState.PlayerCreatures)
                {
                    list.Add(c);
                    foreach (Creature p in c.Pets)
                    {
                        list.Add(p);
                    }
                }
                IEnumerable<Node2D> enumerable = list.Select((Creature c) => NCombatRoom.Instance?.GetCreatureNode(c)?.Body)!;
                foreach (Node2D node in enumerable)
                    if (node != null && node.Scale.X * facing > 0)
                    {
                        node.Scale *= new Vector2(-1f, 1f);
                    }
            },
            new SingleAttackIntent(BlinkDmg)
        );
        MoveState walk = new MoveState(
            "WALK",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Move", 0);
                await CreaturePositions.Walk(Creature, -1);
            },
            new MoveIntent()
        );

        conditionalBranchState.AddState(attack1, () => CreaturePositions.PositionOfCreature(Creature) == 5);
        conditionalBranchState.AddState(attack2, () => CreaturePositions.PositionOfCreature(Creature) is 4 or 6);
        conditionalBranchState.AddState(attack3, () => CreaturePositions.PositionOfCreature(Creature) is 3 or 7);
        conditionalBranchState.AddState(attack4, () => CreaturePositions.PositionOfCreature(Creature) is 2 or 8);
        conditionalBranchState.AddState(blink, () => CreaturePositions.PositionOfCreature(Creature) is 1 or 9);

        list.Add(attack1);
        list.Add(attack2);
        list.Add(attack3);
        list.Add(attack4);
        list.Add(blink);
        list.Add(conditionalBranchState);
        list.Add(walk);

        walk.FollowUpState = conditionalBranchState;
        attack1.FollowUpState = conditionalBranchState;
        attack2.FollowUpState = conditionalBranchState;
        attack3.FollowUpState = conditionalBranchState;
        attack4.FollowUpState = conditionalBranchState;
        blink.FollowUpState = conditionalBranchState;

        return new MonsterMoveStateMachine(list, walk);
    }

    public override Task OnWindBlow()
    {
        int pos = CreaturePositions.PositionOfCreature(Creature);
        if (pos == 5)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK1"]);
        else if (pos == 4 || pos == 6)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK2"]);
        else if (pos == 3 || pos == 7)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK3"]);
        else if (pos == 2 || pos == 8)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK4"]);
        else if (pos == 1 || pos == 9)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["BLINK"]);
        return Task.CompletedTask;
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState skillBeginState = new AnimState("Skill_Begin");
        AnimState skillLoopState = new AnimState("Skill_Loop", isLooping: true);
        AnimState skillEndState = new AnimState("Skill_End");
        AnimState walkState = new AnimState("Move");
        AnimState dieState = new AnimState("Die");

        attackState.NextState = idleState;
        skillBeginState.NextState = skillLoopState;
        skillEndState.NextState = idleState;
        walkState.NextState = idleState;

        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Skill_Begin", skillBeginState);
        creatureAnimator.AddAnyState("Skill_End", skillEndState);
        creatureAnimator.AddAnyState("Move", walkState);
        creatureAnimator.AddAnyState("Dead", dieState);

        return creatureAnimator;
    }
}
