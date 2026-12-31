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
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Monsters;

[RegisterMonster]
public class MinosSpearSoilder : AbstractMinosMonster
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 68, 68);
    public override int MaxInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 72, 72);

    private int SpearDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 16, 15);

    private int KnifeDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 5, 5);

    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath: $"res://ArknightsMap/scenes/monsters/{GetType().Name}.tscn");
    
    public bool HasSpear => Creature.HasPower<NeverMissPower>();

    public override async Task AfterAddedToRoom()
    {
        await PowerCmd.Apply<NeverMissPower>(new ThrowingPlayerChoiceContext(), Creature, 1 , Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> list = new List<MonsterState>();
        MoveState attack_spear = new MoveState(
            "ATTACK_SPEAR",
           async targets =>
            {
                await DamageCmd
                    .Attack(SpearDmg)
                    .FromMonster(this)
                    .WithAttackerAnim("Attack", 0.5f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);

                if (IsInPlay)
                {
                    await PowerCmd.Remove<NeverMissPower>(Creature);
                    await CreatureCmd.TriggerAnim(Creature, "Change", 0.5f);
                }    
            },
            new SingleAttackIntent(SpearDmg)
        );

        MoveState attack_knife = new MoveState(
            "ATTACK_KNIFE",
           async targets =>
            {
                await DamageCmd
                    .Attack(KnifeDmg)
                    .FromMonster(this)
                    .WithAttackerAnim("Attack_2", 0.5f)
                    .WithHitFx(sfx: $"event:/ArknightsMap/sfx/{GetType().Name}")
                    .Execute(null);
            },
            new SingleAttackIntent(KnifeDmg)
        );

        ConditionalBranchState attackBranch1 = new ConditionalBranchState("ATTACK_BRANCH1");
        attackBranch1.AddState(attack_spear, () => HasSpear);
        attackBranch1.AddState(attack_knife, () => !HasSpear);

        attack_spear.FollowUpState = attackBranch1;
        attack_knife.FollowUpState = attackBranch1;

        list.Add(attack_spear);
        list.Add(attack_knife);
        list.Add(attackBranch1);

        return new MonsterMoveStateMachine(list, attack_spear);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (IsInPlay && dealer == Creature)
        {
            return 0m;
        }
        return base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idleState = new AnimState("Idle", isLooping: true);
        AnimState attackState = new AnimState("Attack");
        AnimState dieState = new AnimState("Die");
        AnimState changeState = new AnimState("Change");

        AnimState idle2State = new AnimState("Idle_2", isLooping: true);
        AnimState attack2State = new AnimState("Attack_2");
        AnimState die2State = new AnimState("Die_2");
        
        attackState.AddNextState(idleState);
        attack2State.AddNextState(idle2State);
        changeState.AddNextState(idle2State);
    
        CreatureAnimator creatureAnimator = new CreatureAnimator(idleState, controller);
        creatureAnimator.AddAnyState("Attack", attackState);
        creatureAnimator.AddAnyState("Idle", idleState);
        creatureAnimator.AddAnyState("Die", dieState);
        creatureAnimator.AddAnyState("Attack_2", attack2State);
        creatureAnimator.AddAnyState("Idle_2", idle2State);
        creatureAnimator.AddAnyState("Die_2", die2State);

        creatureAnimator.AddAnyState("Change", changeState);

        return creatureAnimator;
    }

    public override Task BeforeDeath(Creature creature)
    {
        if (HasSpear)
        {
            CreatureCmd.TriggerAnim(creature, "Die", 0.5f);
        }
        else
        {
            CreatureCmd.TriggerAnim(creature, "Die_2", 0.5f);
        }
        
        return Task.CompletedTask;
    }
}