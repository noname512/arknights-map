using ArknightsMap.Scripts.Cards;
using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class IcefieldCaster : AbstractSnowyMountainMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 210, 200);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 232, 224);

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    private int Dmg1 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);
    private int Dmg2 => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 19, 18);
    private int ColdAmt => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 2, 1);

    public override async Task AfterAddedToRoom()
    {
        foreach (var player in CombatState.PlayerCreatures)
        {
            FrostStrikePower po = (FrostStrikePower)ModelDb.Power<FrostStrikePower>().ToMutable();
            po.Target = player;
            await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), po, Creature, 1, Creature, null);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack = new MoveState(
            "ATTACK",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.5f);
                await DamageCmd.Attack(Dmg1).WithHitCount(2).FromMonster(this).WithNoAttackerAnim().Execute(null);
            },
            new MultiAttackIntent(Dmg1, 2)
        );
        MoveState attackCard = new MoveState(
            "ATTACK_CARD",
            async targets =>
            {
                await CreatureCmd.TriggerAnim(Creature, "Attack", 0f);
                await Cmd.Wait(0.5f);
                await DamageCmd.Attack(Dmg2).FromMonster(this).WithNoAttackerAnim().Execute(null);
                foreach (var target in targets)
                {
                    await CardPileCmd.AddToCombatAndPreview<Cold>(target, PileType.Draw, ColdAmt, null);
                    await CardPileCmd.AddToCombatAndPreview<Cold>(target, PileType.Discard, ColdAmt, null);
                }
            },
            new SingleAttackIntent(Dmg2),
            new StatusIntent(ColdAmt * 2)
        );

        attack.FollowUpState = attackCard;
        attackCard.FollowUpState = attack;

        list.Add(attack);
        list.Add(attackCard);

        return new MonsterMoveStateMachine(list, attack);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState dieState = new AnimState("Die");

        attackState.NextState = idleState;

        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Dead", dieState);

        return creatureAnimator;
    }
}
