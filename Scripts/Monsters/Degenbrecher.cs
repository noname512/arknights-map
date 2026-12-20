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
public class Degenbrecher : AbstractSnowyMountainMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 900, 799);
    public override int MaxInitialHp => MinInitialHp;

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    private int BlockedVulNum => 4;
    private int UnblockedVulNum => 2;
    private int lowStrengthPower => AscensionHelper.IsDread() ? 30 : AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 15, 12);
    private int BasicDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 9, 8);
    private int AdmitRequest => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 24, 20);
    private int StrengthGain => AscensionHelper.IsDread() ? 3 : 1;

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<WatchingPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay
    )
    {
        if (target != null && dealer == Creature && target.IsPlayer && CreaturePositions.IsBlock(dealer, target))
        {
            return 1.5M;
        }

        return 1M;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack = new MoveState(
            "DOUBLE_HIT",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0.5f);
                await DamageCmd.Attack(BasicDamage).WithHitCount(2).WithNoAttackerAnim().FromMonster(this).Execute(null);
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, StrengthGain, Creature, null);
            },
            new MultiAttackIntent(BasicDamage, 2),
            new BuffIntent()
        );

        MoveState skill = new MoveState(
            "EXPOSE",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Skill", 0);
                List<Creature> blockedCreatures = targets.Where(c => CreaturePositions.IsBlock(Creature, c)).ToList();
                List<Creature> unblockedCreatures = targets.Where(c => !CreaturePositions.IsBlock(Creature, c)).ToList();
                await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), unblockedCreatures, UnblockedVulNum, Creature, null);
                await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), blockedCreatures, BlockedVulNum, Creature, null);
                // 阻挡的人额外2层易伤
            },
            new DebuffIntent()
        );

        MoveState watch = new MoveState(
            "WATCH",
            targets =>
            {
                return Task.CompletedTask;
            },
            new HiddenIntent()
        );

        MoveState join = new MoveState(
            "JOIN",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Revive", 0);
                await PowerCmd.Remove<WatchingPower>(Creature);

                PositionPower power = (PositionPower)ModelDb.Power<PositionPower>().ToMutable();
                power.ChangePos((Creature.SlotName?[0] ?? '5') - '0');
                await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), power, Creature, 1, null, null);

                foreach (Creature item in targets)
                {
                    HiddenPower hiddenPower = (HiddenPower)ModelDb.Power<HiddenPower>().ToMutable();
                    hiddenPower.Target = item;
                    await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), hiddenPower, Creature, 1, Creature, null);
                }
                await PowerCmd.Apply<AdmitPower>(new ThrowingPlayerChoiceContext(), Creature, AdmitRequest, Creature, null);
                await PowerCmd.Apply<MomentumMurder>(new ThrowingPlayerChoiceContext(), Creature, (int)(Creature.MaxHp * 0.75), Creature, null);
                Creature.GetPower<MomentumMurder>()!.Admit *= CombatState.Players.Count;
                await PowerCmd.Apply<LowStrengthPower>(new ThrowingPlayerChoiceContext(), Creature, lowStrengthPower, Creature, null);
            },
            new BuffIntent()
        );

        ConditionalBranchState condition = new ConditionalBranchState("CONDITION");
        condition.AddState(skill, () => Creature.GetPower<MomentumMurder>()?.TurnLeft >= 1);
        condition.AddState(attack, () => true);

        attack.FollowUpState = condition;
        watch.FollowUpState = join;
        join.FollowUpState = attack;
        skill.FollowUpState = condition;

        list.Add(condition);
        list.Add(attack);
        list.Add(skill);
        list.Add(watch);
        list.Add(join);

        return new MonsterMoveStateMachine(list, watch);
    }

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength
    )
    {
        if ((creature.Monster is Tschaggatta) && (!Creature.HasPower<HiddenPower>()))
        {
            SetMoveImmediate((MoveState)MoveStateMachine!.States["JOIN"], true);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState IdleA = new AnimState("A_Idle", isLooping: true);
        AnimState IdleB = new AnimState("B_Idle", isLooping: true);
        AnimState AttackB = new AnimState("B_Attack");
        AnimState Skill2B = new AnimState("B_Skill2");

        AnimState Revive1 = new AnimState("Revive1");
        AnimState Revive2 = new AnimState("Revive2");
        AnimState Revive3 = new AnimState("Revive3");
        AnimState Die = new AnimState("B_Die");

        AttackB.NextState = IdleB;
        Skill2B.NextState = IdleB;
        Revive1.NextState = Revive2;
        Revive2.NextState = Revive3;
        Revive3.NextState = IdleB;

        CreatureAnimator creatureAnimator = new CreatureAnimator(IdleA, controller);

        creatureAnimator.AddAnyState("Attack", AttackB);
        creatureAnimator.AddAnyState("Skill", Skill2B);
        creatureAnimator.AddAnyState("Revive", Revive1);

        return creatureAnimator;
    }
}
