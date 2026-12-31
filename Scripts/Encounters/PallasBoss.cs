using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Dominions;
using ArknightsMap.Scripts.Monsters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Encounters;

[RegisterActEncounter(typeof(Athenaius))]
public class PallasBoss : AbstractMinosEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Pallas>(), ModelDb.Monster<Pool>(), ModelDb.Monster<SarkazSwordman>()];

    public override EncounterAssetProfile AssetProfile =>
        new(
            RunHistoryIconPath: $"res://ArknightsMap/images/map/{GetType().Name}History.png",
            RunHistoryIconOutlinePath: $"res://ArknightsMap/images/map/{GetType().Name}History_outline.png",
            EncounterScenePath: $"res://ArknightsMap/scenes/encounters/{GetType().Name}.tscn"
        );

    public override string BossNodePath => $"res://ArknightsMap/images/map/{GetType().Name}Icon";

    public override string CustomBgm => "event:/ArknightsMap/music/mandragora_bat";

    public override IReadOnlyList<string> Slots => ["first", "second", "pool"];

    public override RoomType RoomType => RoomType.Boss;

    // 如果你的场景太大，可以调整缩放。此外还可以使用 GetCameraOffset 来调整摄像机位置
    // public override float GetCameraScaling() => 0.8f;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [
        (ModelDb.Monster<Pallas>().ToMutable(), "first"),        
        (ModelDb.Monster<SarkazSwordman>().ToMutable(), "second"),
        (ModelDb.Monster<Pool>().ToMutable(), "pool")];

    
}