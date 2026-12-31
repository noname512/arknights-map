using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Relics;
using Godot;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Ancients;

[RegisterSharedAncient]
public class Titi : ModAncientEventTemplate
{
    // 选项按钮颜色
    public override Color ButtonColor => new(0.65f, 0.29f, 0.22f, 0.5f);

    // 对话框颜色
    public override Color DialogueColor => new(0.81f, 0.36f, 0.27f);

    // 自定义场景的路径
    public override EventAssetProfile AssetProfile => new(BackgroundScenePath: $"res://ArknightsMap/scenes/ancients/{GetType().Name}.tscn");

    // 自定义地图图标和轮廓的路径
    public override AncientEventPresentationAssetProfile AncientPresentationAssetProfile =>
        new(
            MapIconPath: $"res://ArknightsMap/images/ancients/{GetType().Name}/icon.png",
            MapIconOutlinePath: $"res://ArknightsMap/images/ancients/{GetType().Name}/icon_outline.png",
            RunHistoryIconPath: $"res://ArknightsMap/images/ancients/{GetType().Name}/avatar.png",
            RunHistoryIconOutlinePath: $"res://ArknightsMap/images/ancients/{GetType().Name}/avatar.png"
        );
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Beer", 0)];
    public override void CalculateVars()
    {
        var store = RitsuLibFramework.GetDataStore(Entry.ModId);
        DynamicVars["Beer"].BaseValue = store.Get<WheatBeerCounter>("wheatbeercounter").Value;
    }


    public IEnumerable<EventOption> Pool1 =>
        [
            CreateModRelicOption<FrozenTime>(),
            
        ];

    public IEnumerable<EventOption> Pool2 =>
        [
            CreateModRelicOption<MuseumRelic>(),
        ];

    public IEnumerable<EventOption> Pool3 =>
        [
            CreateModRelicOption<Polish>(),
        ];
    // 所有可能的选项
    public override IEnumerable<EventOption> AllPossibleOptions => [.. Pool1, .. Pool2.Where(option => option is not null).Cast<EventOption>(), .. Pool3];

    
    // 生成选项
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var availablePool2 = Pool2.Where(option => option is not null).Cast<EventOption>().ToArray();
        return [Rng.NextItem(Pool1)!, Rng.NextItem(availablePool2)!, Rng.NextItem(Pool3)!];
    }

    private EventOption? CreateExtraForceOption()
{
    var relic = ModelDb.Relic<Polish>().ToMutable();
    if (Owner != null && relic is Polish polish && !polish.SetupForPlayer(Owner))
        return null;
    return CreateModRelicOption(relic);
}

    public override bool IsValidForAct(ActModel act)
    {
        return act is Athenaius;
    }
}
