using ArknightsMap.Scripts.Powers;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

public abstract class AbstractMinosMonster : ModMonsterTemplate
{

    protected bool IsInPlay => Creature.HasPower<InPlayEnemyPower>();  
    

    public override Task BeforeDeath(Creature creature)
    {
        CreatureCmd.TriggerAnim(creature, "Die", 0.5f);
        return Task.CompletedTask;
    }
}
