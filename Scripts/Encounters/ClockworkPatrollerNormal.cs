using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Monsters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Encounters;

[RegisterActEncounter(typeof(SnowyMountain))]
public class ClockworkPatrollerNormal : AbstractSnowyMountainEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ClockworkPatroller>()];

    public override EncounterAssetProfile AssetProfile => new(EncounterScenePath: $"res://ArknightsMap/scenes/encounters/TschaggattasElite.tscn");
    public override string CustomBgm => "event:/ArknightsMap/music/yxhlc_bat";

    public override IReadOnlyList<string> Slots => ["5", "6", "7", "8"];

    public override RoomType RoomType => RoomType.Monster;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [
            (ModelDb.Monster<ClockworkPatroller>().ToMutable(), "5"),
            (ModelDb.Monster<ClockworkPatroller>().ToMutable(), "6"),
            (ModelDb.Monster<ClockworkPatroller>().ToMutable(), "7"),
            (ModelDb.Monster<ClockworkPatroller>().ToMutable(), "8"),
        ];
}
