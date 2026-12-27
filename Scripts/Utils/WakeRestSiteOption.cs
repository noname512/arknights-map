
// 2. 火堆选项：OptionId 决定本地化键和默认图标文件名

using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

public class WakeRestSiteOption(Player owner) : ModRestSiteOptionTemplate(owner)
{
    
    
    public override string OptionId => "ARKNIGHTS_MAP_REST_SITE_UI_WAKE";

    // 3. 选中后执行的效果
    public override async Task<bool> OnSelect()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 3m, null);
        RelicModel r = Owner.GetRelic<Wakemen>();
        if (r != null && r is Wakemen wake)
        {
            wake.Plate += 5;
            wake.InvokeDisplayAmountChanged();

        }

        return true;
    }

    // 可选：自定义图标。不写则默认加载 res://images/ui/rest_site/option_picnic.png
    public override string? CustomIconPath => "";
}

// 4. 本地化（{modId}/localization/zhs/rest_site_ui.json）：
// {
//   "OPTION_PICNIC.name": "野餐",
//   "OPTION_PICNIC.description": "回复[blue]5[/blue]点生命，获得[gold]20[/gold]金币。",
//   "OPTION_PICNIC.descriptionDisabled": "[red]现在不能野餐。[/red]"
// }
//
// 遗物本地化（{modId}/localization/zhs/relics.json）：
// {
//   "TEST_RELIC_PICNIC_BASKET.title": "野餐篮",
//   "TEST_RELIC_PICNIC_BASKET.description": "休息处新增[gold]野餐[/gold]选项。",
//   "TEST_RELIC_PICNIC_BASKET.flavor": "带上三明治。"
// }
//
// 5. 想按条件置灰选项时，覆写 IsEnabled，例如：
// public override bool IsEnabled => Owner.Gold < 0;  // 按自己的条件替换
