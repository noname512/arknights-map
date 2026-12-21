using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Relics;
using Godot;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Ancients;

[RegisterSharedAncient]
public class Enciodes : ModAncientEventTemplate
{
    // 选项按钮颜色
    public override Color ButtonColor => new(0.16f, 0.16f, 0.16f, 0.5f);

    // 对话框颜色
    public override Color DialogueColor => new(0.2f, 0.2f, 0.2f);

    // 自定义场景的路径
    public override EventAssetProfile AssetProfile => new(BackgroundScenePath: $"res://ArknightsMap/scenes/ancients/{GetType().Name}.tscn");

    // 自定义地图图标和轮廓的路径
    public override AncientEventPresentationAssetProfile AncientPresentationAssetProfile =>
        new(
            MapIconPath: "res://icon.svg", //$"res://ArknightsMap/images/ancients/{GetType().Name}/icon.png",
            MapIconOutlinePath: "res://icon.svg", //$"res://ArknightsMap/images/ancients/{GetType().Name}/icon_outline.png",
            RunHistoryIconPath: $"res://ArknightsMap/images/ancients/{GetType().Name}/avatar.png",
            RunHistoryIconOutlinePath: $"res://ArknightsMap/images/ancients/{GetType().Name}/avatar.png"
        );

    public IEnumerable<EventOption> SinglePlayerOptions =>
        [
            CreateModRelicOption<EagleEyes>(), // 鹰眼视觉
            CreateModRelicOption<OpenGame>(), // 开放性开局
            CreateModRelicOption<FixedTurret>(), // 定点炮台
            CreateModRelicOption<Kd4>(), // 以身入局
            CreateModRelicOption<Tenzin>(), // 丹增
            CreateModRelicOption<RulesOfSurvival>(), // 雪境生存法则
            CreateModRelicOption<Countergambit>(), // 御敌锋锐
            CreateModRelicOption<IceBlock>(), // 寒冰屏障
            CreateModRelicOption<MaintenranceToolbox>(), // 养护工具箱
        ];

    // 所有可能的选项
    public override IEnumerable<EventOption> AllPossibleOptions =>
        [
            .. SinglePlayerOptions,
            CreateModRelicOption<TriClanCouncil>(), // 三族议会
        ];

    // 生成选项
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        List<EventOption> list = SinglePlayerOptions.ToList();
        if (Owner!.RunState.Players.Count > 1)
        {
            list.Add(CreateModRelicOption<TriClanCouncil>());
        }
        list.UnstableShuffle(Rng);
        list = list.Take(3).ToList();
        return list;
    }

    public override bool IsValidForAct(ActModel act)
    {
        return act is SnowyMountain;
    }
}
