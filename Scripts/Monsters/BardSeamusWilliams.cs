using ArknightsMap.Scripts.Powers;
using ArknightsMap.Scripts.Utils;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class BardSeamusWilliams : AbstractSnowyMountainMonster
{
    public override int MinInitialHp => AscensionHelper.IsDread() ? 675 : AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 555, 540);
    public override int MaxInitialHp => MinInitialHp;

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    private int[] AtkDmg => AscensionHelper.IsDread() ? [2, 6, 16, 48] : [48, 48, 12, 4];
    private int[] HitCnt => AscensionHelper.IsDread() ? [6, 4, 3, 2] : [2, 1, 2, 3];
    private int BlinkDmg => AscensionHelper.IsDread() ? 192 : 35;
    private int facing = 0;

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<AdvantageousTerrainPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        foreach (Player p in CombatState.Players)
        {
            PowerModel po = ModelDb.Power<SkilledPower>().ToMutable();
            po.Target = p.Creature;
            await PowerCmd.Apply(
                new ThrowingPlayerChoiceContext(),
                po,
                Creature,
                AscensionHelper.IsDread() ? p.Deck.Cards.Count(c => c.Rarity == CardRarity.Common) : 8,
                Creature,
                null
            );
        }
        facing = -1;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState[] attacks = new MoveState[4];
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            attacks[i] = new MoveState(
                "ATTACK" + i,
                async targets =>
                {
                    await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                    await Cmd.Wait(0.87f);
                    await ActualDamage(index);
                },
                HitCnt[index] == 1 ? new SingleAttackIntent(AtkDmg[i]) : new MultiAttackIntent(AtkDmg[i], HitCnt[i])
            );
            list.Add(attacks[i]);
        }
        MoveState blink = new MoveState(
            "BLINK",
            Blink,
            AscensionHelper.IsDread()
                ? [new SingleAttackIntent(BlinkDmg), new MoveIntent()]
                : [new SingleAttackIntent(BlinkDmg), new DebuffIntent(), new MoveIntent()]
        );
        MoveState[] attackBlinks = new MoveState[4];
        for (int i = 0; i < 4; i++)
        {
            attackBlinks[i] = new MoveState(
                "ATTACK" + i + "BLINK",
                Blink,
                HitCnt[i] == 1 ? new SingleAttackIntent(AtkDmg[i]) : new MultiAttackIntent(AtkDmg[i], HitCnt[i]),
                new MoveIntent()
            );
            list.Add(attackBlinks[i]);
        }

        MoveState walk = new MoveState(
            "WALK",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Move", 0);
                await CreaturePositions.Walk(Creature, -1);
            },
            new MoveIntent()
        );

        ConditionalBranchState forceCond = new ConditionalBranchState("COND1");
        list.Add(forceCond);
        forceCond.AddState(
            walk,
            () => Math.Abs(CreaturePositions.PositionOfCreature(Creature) - CreaturePositions.PositionOfCreature(CombatState.PlayerCreatures.First())) is not 1
        );
        forceCond.AddState(blink, () => CreaturePositions.PositionOfCreature(Creature) is 1 or 9);
        list.Add(blink);

        ConditionalBranchState noBlinkBranch = new ConditionalBranchState("COND2");
        noBlinkBranch.AddState(attacks[0], () => CreaturePositions.PositionOfCreature(Creature) == 5);
        noBlinkBranch.AddState(attacks[1], () => CreaturePositions.PositionOfCreature(Creature) is 4 or 6);
        noBlinkBranch.AddState(attacks[2], () => CreaturePositions.PositionOfCreature(Creature) is 3 or 7);
        noBlinkBranch.AddState(attacks[3], () => CreaturePositions.PositionOfCreature(Creature) is 2 or 8);
        forceCond.AddState(noBlinkBranch, () => CreaturePositions.PositionOfCreature(Creature) + facing * 2 is 0 or 1 or 9 or 10);
        RandomBranchState randomBranchState = new RandomBranchState("RAND");
        list.Add(randomBranchState);
        randomBranchState.AddBranch(noBlinkBranch, MoveRepeatType.CanRepeatForever);
        list.Add(noBlinkBranch);
        if (AscensionHelper.IsDread())
        {
            ConditionalBranchState blinkBranch = new ConditionalBranchState("COND3");
            blinkBranch.AddState(attackBlinks[0], () => CreaturePositions.PositionOfCreature(Creature) == 5);
            blinkBranch.AddState(attackBlinks[1], () => CreaturePositions.PositionOfCreature(Creature) is 4 or 6);
            blinkBranch.AddState(attackBlinks[2], () => CreaturePositions.PositionOfCreature(Creature) is 3 or 7);
            blinkBranch.AddState(attackBlinks[3], () => CreaturePositions.PositionOfCreature(Creature) is 2 or 8);
            randomBranchState.AddBranch(blinkBranch, MoveRepeatType.CanRepeatForever);
            list.Add(blinkBranch);
        }
        forceCond.AddState(randomBranchState, () => true);

        list.Add(walk);

        walk.FollowUpState = forceCond;
        for (int i = 0; i < 4; i++)
        {
            attacks[i].FollowUpState = forceCond;
            attackBlinks[i].FollowUpState = forceCond;
        }
        blink.FollowUpState = forceCond;

        return new MonsterMoveStateMachine(list, walk);
    }

    private async Task ActualDamage(int i)
    {
        if (HitCnt[i] == 1)
        {
            await DamageCmd.Attack(AtkDmg[i]).FromMonster(this).WithNoAttackerAnim().Execute(null);
        }
        else
        {
            await DamageCmd.Attack(AtkDmg[i]).WithHitCount(HitCnt[i]).FromMonster(this).WithNoAttackerAnim().Execute(null);
        }
    }

    private async Task Blink(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Skill_Begin", 0.4f);
        int CurPos = CreaturePositions.PositionOfCreature(Creature);
        if (CurPos is 1 or 9)
        {
            await DamageCmd.Attack(BlinkDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
        }
        else
        {
            await ActualDamage(Math.Abs(CurPos - 5));
        }
        if (!AscensionHelper.IsDread())
        {
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 2, Creature, null);
        }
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
    }

    public override Task OnWindBlow()
    {
        if (NextMove.Id == "WALK")
        {
            return Task.CompletedTask;
        }
        string suffix = (NextMove.Id.EndsWith("BLINK") && AscensionHelper.IsDread()) ? "BLINK" : "";
        int pos = CreaturePositions.PositionOfCreature(Creature);
        if (pos == 5)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK0" + suffix]);
        else if (pos == 4 || pos == 6)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK1" + suffix]);
        else if (pos == 3 || pos == 7)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK2" + suffix]);
        else if (pos == 2 || pos == 8)
            SetMoveImmediate((MoveState)MoveStateMachine!.States["ATTACK3" + suffix]);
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
