using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Runs;

namespace ArknightsMap.Scripts.Dominions;

public class TrilbyAsherDominion : DominionModel
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => [];

    public override CardCreationOptions ModifyCardRewardCreationOptions(Player player, CardCreationOptions options)
    {
        if (options.Flags.HasFlag(CardCreationFlags.NoCardPoolModifications))
        {
            return options;
        }
        if (options.Flags.HasFlag(CardCreationFlags.NoRarityModification))
        {
            return options;
        }
        if (!options.Flags.HasFlag(CardCreationFlags.IsCardReward))
        {
            return options;
        }
        if (!options.Flags.HasFlag(CardCreationFlags.IsFromCombat))
        {
            return options;
        }
        if (options.Source != CardCreationSource.Encounter)
        {
            return options;
        }
        return options.WithFilter(c => c.Rarity is CardRarity.Common).WithRarityOdds(CardRarityOddsType.Uniform);
    }
}
