using ArknightsMap.Scripts.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using STS2RitsuLib.Combat.CardTargeting;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace ArknightsMap.Scripts.Cards;

[RegisterCard(typeof(EventCardPool))]
public class Sleep : ModCardTemplate
{
    private const int energyCost = 0;

    private const CardType type = CardType.Skill;

    private const CardRarity rarity = CardRarity.Ancient;

    private static readonly TargetType targetType = Entry.SelfOrEnemy;
    protected override HashSet<CardTag> CanonicalTags => [];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal, CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<TitiSleepPower>()];
    public override CardAssetProfile AssetProfile =>
        new(
            PortraitPath: $"res://ArknightsMap/images/cards/{GetType().Name}.png"
        // 卡框等，有需求自己添加。需要自行判断卡牌类型（攻击、技能、能力等）设置，建议写在基类里。
        // 如果使用自定义卡池，需要改下material（TODO）
        // FramePath: "", // 卡牌背景
        // PortraitBorderPath: "", // 边框（状态牌感染使用的）
        // BannerTexturePath: "" // 横幅（不同类型）
        );

    protected override IEnumerable<DynamicVar> CanonicalVars => [];

    public Sleep()
        : base(energyCost, type, rarity, targetType) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null){
            return;
        }

        await PowerCmd.Apply<TitiSleepPower>(choiceContext, cardPlay.Target, 1, Owner.Creature, cardPlay.Card);
        if (cardPlay.Target.IsMonster){
            await CreatureCmd.Stun(cardPlay.Target);
        }
        else if (cardPlay.Target.IsPlayer){
            PlayerCmd.EndTurn(cardPlay.Target.Player!, false);
        }
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
{
    if (card != this || autoPlayType != AutoPlayType.None)
        return true;
    return !CombatManager.Instance.History.CardPlaysStarted
        .Any(e => e.HappenedThisTurn(CombatState) && e.CardPlay.Player == Owner);
}
protected override bool ShouldGlowRedInternal => true;
}
