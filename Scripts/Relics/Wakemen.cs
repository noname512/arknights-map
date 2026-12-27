using ArknightsMap.Scripts.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

[RegisterRelic(typeof(SharedRelicPool))]
public class Wakemen : ModRelicTemplate
{

    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<DynamicVar> CanonicalVars => [];
    
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(WakeKeyword.Keyword), HoverTipFactory.FromPower<PlatingPower>()];

    public override RelicAssetProfile AssetProfile =>
        new(
            // 小图标（原版85x85）
            IconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 轮廓图标（原版85x85）
            IconOutlinePath: $"res://ArknightsMap/images/relics/{GetType().Name}.png",
            // 大图标（原版256x256）
            BigIconPath: $"res://ArknightsMap/images/relics/{GetType().Name}.png"
        );
    
    public void AddPlate(int amount)
    {
        Plate += amount;
        InvokeDisplayAmountChanged();
    }

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (player != Owner)
            return false;

        options.Add(new WakeRestSiteOption(player));
        return true;
    }
    
    public override bool ShowCounter => true;

    [SavedProperty]
    public int Plate { get; set; } 

    public override int DisplayAmount => Plate;

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Plate > 0 && Owner.PlayerCombatState.TurnNumber == 1)
        {
            await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, Plate, Owner.Creature, null);
        }
    }


    // 选完火堆选项后是否禁用剩余选项；返回 false 表示还能继续选别的
    public override bool ShouldDisableRemainingRestSiteOptions(Player player)
    {
        return true;
    }
}