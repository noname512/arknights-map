using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class ClockworkPatroller : AbstractSnowyMountainMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 45, 40);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 50, 45);

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    private int Dmg1 => 5;
    private int Dmg2 => 3;
    private int HitCount => 2;
    private int Dmg3 => 7;
    private int ArtifactAmt => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 2, 1);
    private int StrengthGain => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 1, 1);

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<ArtifactPower>(new ThrowingPlayerChoiceContext(), Creature, ArtifactAmt, Creature, null);
        await PowerCmd.Apply<PatrolPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    }

    private int MoveCount => Creature.Powers.Any(p => p is ArtifactPower) ? 2 : 1;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack1 = new MoveState(
            "ATTACK1",
            async targets =>
            {
                for (int i = 0; i < MoveCount; i++)
                {
                    await DamageCmd.Attack(Dmg1).FromMonster(this).Execute(null);
                }
            },
            new SingleAttackIntent(Dmg1)
        );
        MoveState attack2 = new MoveState(
            "ATTACK2",
            async targets =>
            {
                for (int i = 0; i < MoveCount; i++)
                {
                    await DamageCmd.Attack(Dmg2).WithHitCount(HitCount).FromMonster(this).Execute(null);
                }
            },
            new MultiAttackIntent(Dmg2, HitCount)
        );
        MoveState attack3 = new MoveState(
            "ATTACK3",
            async targets =>
            {
                for (int i = 0; i < MoveCount; i++)
                {
                    await DamageCmd.Attack(Dmg3).FromMonster(this).Execute(null);
                }
            },
            new SingleAttackIntent(Dmg3)
        );
        MoveState buff = new MoveState(
            "BUFF",
            async targets =>
            {
                for (int i = 0; i < MoveCount; i++)
                {
                    await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, StrengthGain, Creature, null);
                }
            },
            new BuffIntent()
        );

        RandomBranchState randomBranchState = new RandomBranchState("RANDOM");
        randomBranchState.AddBranch(attack1, 1);
        randomBranchState.AddBranch(attack2, 1);
        randomBranchState.AddBranch(attack3, 1);
        randomBranchState.AddBranch(buff, 1);

        attack1.FollowUpState = randomBranchState;
        attack2.FollowUpState = randomBranchState;
        attack3.FollowUpState = randomBranchState;
        buff.FollowUpState = randomBranchState;
        list.Add(attack1);
        list.Add(attack2);
        list.Add(attack3);
        list.Add(buff);
        list.Add(randomBranchState);

        return new MonsterMoveStateMachine(list, randomBranchState);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState dieState = new AnimState("Die");

        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Dead", dieState);

        return creatureAnimator;
    }
}
