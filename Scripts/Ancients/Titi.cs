using System;
using System.Collections.Generic;
using System.Linq;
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
    public override Color ButtonColor => new(0.624f, 0.58f, 0.5f, 0.5f);

    // 对话框颜色
    public override Color DialogueColor => new(0.78f, 0.72f, 0.62f);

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

    public IEnumerable<EventOption> Pool1 => [
        CreateModRelicOption<FrozenTime>()
    ];

    public IEnumerable<EventOption> Pool2 => [
        CreateModRelicOption<MuseumRelic>()
    ];

    // Pool3：用构建器代替固定选项。
    // 普通遗物一行搞定；需要 SetupForPlayer 的传方法组。
    private IReadOnlyList<Func<EventOption?>> Pool3Builders =>
    [
        //() => CreateModRelicOption<RelicA>(),   // TODO: 换成你的遗物
        //() => CreateModRelicOption<RelicB>(),   // TODO: 换成你的遗物
        CreatePolishOption,                     // 已有构建逻辑的直接引用方法
    ];

    public override IEnumerable<EventOption> AllPossibleOptions =>
    [
        .. Pool1,
        .. Pool2,
        .. Pool3Builders.Select(b => b()).OfType<EventOption>(),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        // 执行所有构建器，OfType 顺便过滤掉 SetupForPlayer 失败的 null
        var pool3Valid = Pool3Builders
            .Select(b => b())
            .OfType<EventOption>()
            .ToArray();

        // 洗牌后随机取 2 个（想全展示就直接展开 pool3Valid）
        for (int i = pool3Valid.Length - 1; i > 0; i--)
        {
            int j = Rng.NextInt(i + 1);
            (pool3Valid[i], pool3Valid[j]) = (pool3Valid[j], pool3Valid[i]);
        }

        return
        [
            Rng.NextItem(Pool1)!,
            Rng.NextItem(Pool2)!,
            .. pool3Valid.Take(2),
        ];
    }

    private EventOption? CreatePolishOption()
    {
        var relic = ModelDb.Relic<Polish>().ToMutable();
        if (Owner != null && relic is Polish polish && !polish.SetupForPlayer(Owner))
            return null;

        return CreateModRelicOption(relic);
    }

    public override bool IsValidForAct(ActModel act) => act is Athenaius;
}