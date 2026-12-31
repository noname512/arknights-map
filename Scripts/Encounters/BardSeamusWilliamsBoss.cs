using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Dominions;
using ArknightsMap.Scripts.Monsters;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Encounters;

[RegisterActEncounter(typeof(SnowyMountain))]
public class BardSeamusWilliamsBoss : AbstractSnowyMountainEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<SaintessStatue>(), ModelDb.Monster<BardSeamusWilliams>()];

    public override EncounterAssetProfile AssetProfile =>
        new(
            RunHistoryIconPath: $"res://ArknightsMap/images/map/{GetType().Name}History.png",
            RunHistoryIconOutlinePath: $"res://ArknightsMap/images/map/{GetType().Name}History_outline.png",
            EncounterScenePath: $"res://ArknightsMap/scenes/encounters/BardSeamusWilliamsBoss.tscn"
        );

    // public override string BossNodePath => $"res://ArknightsMap/images/map/{GetType().Name}Icon";
    public override string BossNodePath => $"res://ArknightsMap/images/map/AFRBossIcon";

    public override string CustomBgm => "event:/ArknightsMap/music/harold_craigavon_bat";

    public override int playerStartPosition => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 4, 3);

    public override IReadOnlyList<string> Slots => ["6", "7", "L", "R"];

    public override RoomType RoomType => RoomType.Boss;

    // 如果你的场景太大，可以调整缩放。此外还可以使用 GetCameraOffset 来调整摄像机位置
    // public override float GetCameraScaling() => 0.8f;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [
            (ModelDb.Monster<SaintessStatue>().ToMutable(), "L"),
            (ModelDb.Monster<SaintessStatue>().ToMutable(), "R"),
            (ModelDb.Monster<BardSeamusWilliams>().ToMutable(), AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies) ? "6" : "7"),
        ];

    public override DominionModel GetDominion()
    {
        return ModelDb.Dominion<TrilbyAsherDominion>();
    }
}
