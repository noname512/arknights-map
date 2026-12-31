using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Encounters;
using ArknightsMap.Scripts.Monsters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Test.Scripts;

[RegisterActEncounter(typeof(Athenaius))]
public class MinosTwoStudents : AbstractMinosEncounter
{
    // 所有可能出现的怪物
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<MinosStudent>(), ModelDb.Monster<Pool>()];

    public override EncounterAssetProfile AssetProfile =>
        new(
            RunHistoryIconPath: $"res://ArknightsMap/images/map/{GetType().Name}History.png",
            RunHistoryIconOutlinePath: $"res://ArknightsMap/images/map/{GetType().Name}History_outline.png",
            EncounterScenePath: $"res://ArknightsMap/scenes/encounters/{GetType().Name}.tscn"
        );
    public override RoomType RoomType => RoomType.Monster; 
    public override string CustomBgm => "event:/ArknightsMap/music/wdxl_bat";

    public override IReadOnlyList<string> Slots => ["first", "second", "pool"];
    // 不要忘了这里的model需要调用ToMutable()，表示不是标准值而是战斗中的可变数据
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
{
    var a = (MinosStudent)ModelDb.Monster<MinosStudent>().ToMutable();
    var b = (MinosStudent)ModelDb.Monster<MinosStudent>().ToMutable();
    int n = 0;
    a.StarterMoveIdx = n % 3;
    b.StarterMoveIdx = (n + 1) % 3;
    return [(a, "first"), (b, "second"), (ModelDb.Monster<Pool>().ToMutable(), "pool")];
}
    // 可选的生成条件，例如只能在密林生成
    // public override bool IsValidForAct(ActModel act)
    // {
    //     return act is Overgrowth;
    // }
}
