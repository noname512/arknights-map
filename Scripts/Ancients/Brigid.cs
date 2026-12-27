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
public class Brigid : ModAncientEventTemplate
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

    // 所有可能的选项
    public override IEnumerable<EventOption> AllPossibleOptions =>
        [
            .. SinglePlayerChoice,
            CreateModRelicOption<RotateAndRotate>(), //“转呀转”
        ];

    public IEnumerable<EventOption> SinglePlayerChoice =>
        [
            CreateModRelicOption<AbandonedKing>(), //“放逐王遗恨”
            CreateModRelicOption<RotatingKnife>(), //回旋猎刃
            CreateModRelicOption<NeverStop>(), //永不停歇
            CreateModRelicOption<Roper>(), //结绳老手
            CreateModRelicOption<Tamed>(), //“所驯服的”
            CreateModRelicOption<NomadicLife>(), //游牧习性
            CreateModRelicOption<Announcement>(), //紧急撤离公告
            CreateModRelicOption<Wakemen>() //守灵人
        ];

    // 生成选项
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        List<EventOption> list = SinglePlayerChoice.ToList();
        list.UnstableShuffle(Rng);
        list = list.Take(3).ToList();
        if (Owner!.RunState.Players.Count > 1)
        {
            list = list.Take(2).ToList();
            list.Add(CreateModRelicOption<RotateAndRotate>());
        }
        return list;
    }

    public override bool IsValidForAct(ActModel act)
    {
        return act is Wilds;
    }
}
