using ArknightsMap.Scripts.Monsters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Powers;

[RegisterPower]
public class RosPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override PowerAssetProfile AssetProfile =>
        new(IconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png", BigIconPath: $"res://ArknightsMap/images/powers/{GetType().Name}.png");

    private class Data
    {
        public bool isReviving;
    }

    private bool IsReviving => GetInternalData<Data>().isReviving;

    protected override object InitInternalData()
    {
        return new Data();
    }

    public void DoRevive()
    {
        GetInternalData<Data>().isReviving = false;
    }

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength
    )
    {
        if (!wasRemovalPrevented && creature == Owner)
        {
            GetInternalData<Data>().isReviving = true;
            if (creature.Monster is VectorRosmontis vectorRosmontis && vectorRosmontis.Phase == 1)
            {
                var triggerFlyState = typeof(VectorRosmontis).GetMethod(
                    "TriggerFlyState",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                );
                if (triggerFlyState is not null)
                {
                    var result = triggerFlyState.Invoke(vectorRosmontis, null);
                    if (result is Task task)
                    {
                        await task;
                    }
                }
            }
        }
    }

    public override bool ShouldAllowHitting(Creature creature)
    {
        if (creature != Owner)
        {
            return true;
        }
        return !IsReviving;
    }

    public override bool ShouldAllowTargeting(Creature target)
    {
        if (target != Owner)
        {
            return true;
        }
        return !IsReviving;
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming previewTime)
    {
        if (target != Owner)
        {
            return amount;
        }
        if (!IsReviving)
        {
            return amount;
        }

        return 0;
    }

    public override bool ShouldStopCombatFromEnding()
    {
        return true;
    }

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
    {
        if (creature != Owner)
        {
            return true;
        }
        if (creature.Monster is TheSaint theSaint && theSaint.Phase == 2)
        {
            return true;
        }
        return false;
    }

    public override bool ShouldPowerBeRemovedAfterOwnerDeath()
    {
        return false;
    }

    public override bool ShouldPowerBeRemovedOnDeath(PowerModel power)
    {
        if (power.Type == PowerType.Debuff)
        {
            return true;
        }
        return false;
    }
}
