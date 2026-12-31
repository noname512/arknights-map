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
public class SarkazSwordman : AbstractMinosMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 220, 220);
    public override int MaxInitialHp => MinInitialHp;

    private int heal_num => (int)((Creature.MaxHp - Creature.CurrentHp) * 0.2m);
    private int Attack_1 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 10, 10);

    private int Attack_2 => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 15, 15);

    private int weak => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 3, 2);

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    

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

                await CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null);       
            },
            [new SingleAttackIntent(Attack_1), new DefendIntent()]
        );

        MoveState weak = new MoveState(
            "WEAK",
           async targets =>
            {

                foreach (Creature c in targets)
                {
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), c, 2, c, null);
                }        
            },
            [new DebuffIntent()]
        );

        MoveState buff = new MoveState(
            "BUFF",
           async targets =>
            {

                foreach (Creature c in Creature.CombatState.GetTeammatesOf(Creature))
                {
                    if (c.Monster is not Pool pool)
                    {
                        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), c, 2, c, null);
                    }
                }        
            },
            [new BuffIntent()]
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
            },
            [new SingleAttackIntent(Attack_2)]
        );



        MoveState heal = new MoveState(
            "HEAL",
           async targets =>
            {
                await CreatureCmd.Heal(Creature, heal_num, false);
            },
            [new HealIntent(), new BuffIntent()]
        );

        

        attack_1.FollowUpState = weak;
        weak.FollowUpState = buff;
        buff.FollowUpState = attack_2;
        attack_2.FollowUpState = heal;
        heal.FollowUpState = attack_1;

        list.Add(attack_1);
        list.Add(buff);
        list.Add(weak);
        list.Add(attack_2);
        list.Add(heal);

        return new MonsterMoveStateMachine(list, attack_1);
    }

    

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState dieState = new AnimState("Die");
        
        
        attackState.AddNextState(idleState);
    
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Idle", idleState);
        creatureAnimator.AddAnyState("Die", dieState);

        return creatureAnimator;
    }

    
}