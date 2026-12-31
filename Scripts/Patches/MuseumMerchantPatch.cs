using System.Reflection;
using System.Runtime.CompilerServices;
using ArknightsMap.Scripts.Relics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace ArknightsMap.Scripts.Patches;

[HarmonyPatch(typeof(MerchantInventory), nameof(MerchantInventory.CreateForNormalMerchant))]
internal static class MuseumMerchantInventoryPatch
{
    private const string RelicSlotScenePath = "res://scenes/merchant/merchant_relic.tscn";

    private static readonly FieldInfo PotionEntriesField = typeof(MerchantInventory).GetField(
        "_potionEntries",
        BindingFlags.Instance | BindingFlags.NonPublic
    )!;

    private static readonly FieldInfo RelicEntriesField = typeof(MerchantInventory).GetField(
        "_relicEntries",
        BindingFlags.Instance | BindingFlags.NonPublic
    )!;

    private static readonly FieldInfo MerchantDialogueField = typeof(NMerchantInventory).GetField(
        "_merchantDialogue",
        BindingFlags.Instance | BindingFlags.NonPublic
    )!;

    private static readonly MethodInfo OnPurchaseCompletedMethod = typeof(NMerchantInventory).GetMethod(
        "OnPurchaseCompleted",
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(PurchaseStatus), typeof(MerchantEntry)],
        null
    )!;

    private static readonly ConditionalWeakTable<MerchantInventory, ReplacementState> Replacements = new();

    internal sealed class ReplacementState
    {
        public required List<MerchantPotionEntry> OriginalPotions { get; init; }
        public required List<MerchantRelicEntry> AddedRelics { get; init; }
        public NMerchantPotion[] OriginalPotionSlots { get; set; } = [];
        public NMerchantRelic[] AddedRelicSlots { get; set; } = [];
        public bool SlotsInitialized { get; set; }
    }

    [HarmonyPostfix]
    private static void Postfix(Player player, MerchantInventory __result)
    {
        if (!HasMuseumRelic(player) || GD.Load<PackedScene>(RelicSlotScenePath) is null)
            return;

        if (PotionEntriesField.GetValue(__result) is not List<MerchantPotionEntry> potionEntries)
            return;
        if (RelicEntriesField.GetValue(__result) is not List<MerchantRelicEntry> relicEntries)
            return;
        if (potionEntries.Count != 3 || relicEntries.Count != 3)
            return;

        List<MerchantRelicEntry> addedRelics = [];
        foreach (MerchantPotionEntry _ in potionEntries)
        {
            MerchantRelicEntry entry = new(RelicFactory.RollRarity(player.PlayerRng.Shops), player);
            addedRelics.Add(entry);
        }

        Replacements.Add(
            __result,
            new ReplacementState
            {
                OriginalPotions = potionEntries.ToList(),
                AddedRelics = addedRelics,
            }
        );
    }

    [HarmonyPatch(typeof(MerchantInventory), "get_AllEntries")]
    internal static class MuseumMerchantEntriesPatch
    {
        [HarmonyPostfix]
        private static void Postfix(MerchantInventory __instance, ref List<MerchantEntry> __result)
        {
            if (!Replacements.TryGetValue(__instance, out ReplacementState? state))
                return;

            HashSet<MerchantEntry> replacedPotions = state.OriginalPotions.Cast<MerchantEntry>().ToHashSet();
            __result.RemoveAll(entry => entry is null || replacedPotions.Contains(entry));
            HashSet<MerchantEntry> includedEntries = __result.ToHashSet();
            __result.AddRange(state.AddedRelics.Where(entry => !includedEntries.Contains(entry)));
        }
    }

    [HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.Initialize))]
    internal static class MuseumMerchantLayoutPatch
    {
        [HarmonyPrefix]
        private static void Prefix(NMerchantInventory __instance, MerchantInventory inventory)
        {
            if (!Replacements.TryGetValue(inventory, out ReplacementState? state))
                return;

            Control? potionContainer = __instance.GetNodeOrNull<Control>("%Potions");
            PackedScene? relicScene = GD.Load<PackedScene>(RelicSlotScenePath);
            NMerchantPotion[] potionSlots = potionContainer?.GetChildren(false).OfType<NMerchantPotion>().ToArray() ?? [];
            if (potionContainer is null || relicScene is null || potionSlots.Length != state.AddedRelics.Count)
            {
                RestoreOriginalInventory(inventory, state);
                return;
            }

            List<NMerchantRelic> addedSlots = [];
            try
            {
                foreach (NMerchantPotion potionSlot in potionSlots)
                {
                    NMerchantRelic relicSlot = relicScene.Instantiate<NMerchantRelic>(PackedScene.GenEditState.Disabled);
                    relicSlot.Name = $"MuseumRelicSlot{addedSlots.Count + 1}";
                    relicSlot.Position = potionSlot.Position;
                    potionContainer.AddChild(relicSlot);
                    addedSlots.Add(relicSlot);
                    potionSlot.Visible = false;
                }

                state.OriginalPotionSlots = potionSlots;
                state.AddedRelicSlots = addedSlots.ToArray();
            }
            catch (Exception exception)
            {
                FreeSlots(addedSlots);
                foreach (NMerchantPotion potionSlot in potionSlots)
                    potionSlot.Visible = true;

                ArknightsMap.Scripts.Entry.Logger.Error(
                    $"Could not create replacement merchant relic slots: {exception}"
                );
                RestoreOriginalInventory(inventory, state);
            }
        }
    }

    [HarmonyPatch(typeof(NMerchantInventory), "UpdateNavigation")]
    internal static class MuseumMerchantNavigationPatch
    {
        [HarmonyPrefix]
        private static void Prefix(NMerchantInventory __instance)
        {
            MerchantInventory? inventory = __instance.Inventory;
            if (inventory is null || !Replacements.TryGetValue(inventory, out ReplacementState? state))
                return;
            if (state.SlotsInitialized || state.AddedRelicSlots.Length != state.AddedRelics.Count)
                return;

            try
            {
                for (int i = 0; i < state.AddedRelicSlots.Length; i++)
                {
                    NMerchantRelic slot = state.AddedRelicSlots[i];
                    slot.Initialize(__instance);
                    slot.FillSlot(state.AddedRelics[i]);
                }

                state.SlotsInitialized = true;
            }
            catch (Exception exception)
            {
                RestoreOriginalPotionSlots(__instance, inventory, state);
                ArknightsMap.Scripts.Entry.Logger.Error(
                    $"Could not initialize replacement merchant relic slots: {exception}"
                );
            }
        }
    }

    [HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.GetAllSlots))]
    internal static class MuseumMerchantSlotsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NMerchantInventory __instance, ref IEnumerable<NMerchantSlot> __result)
        {
            Control? potionContainer = __instance.GetNodeOrNull<Control>("%Potions");
            if (potionContainer is null)
                return;

            HashSet<NMerchantSlot> existingSlots = __result.ToHashSet();
            NMerchantRelic[] replacementSlots = potionContainer
                .GetChildren(false)
                .OfType<NMerchantRelic>()
                .Where(slot => !existingSlots.Contains(slot))
                .ToArray();
            if (replacementSlots.Length > 0)
                __result = __result.Concat(replacementSlots);
        }
    }

    [HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.Initialize))]
    internal static class MuseumMerchantInitializePostfixPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NMerchantInventory __instance, MerchantInventory inventory)
        {
            if (!Replacements.TryGetValue(inventory, out ReplacementState? state))
                return;

            if (!state.SlotsInitialized)
            {
                RestoreOriginalPotionSlots(__instance, inventory, state);
                return;
            }

            foreach (NMerchantPotion potionSlot in state.OriginalPotionSlots)
                potionSlot.QueueFree();

            Replacements.Remove(inventory);
        }
    }

    private static bool HasMuseumRelic(Player player) => player.Relics.Any(relic => relic is MuseumRelic);

    private static void RestoreOriginalInventory(MerchantInventory inventory, ReplacementState state)
    {
        if (PotionEntriesField.GetValue(inventory) is List<MerchantPotionEntry> potionEntries)
        {
            potionEntries.Clear();
            potionEntries.AddRange(state.OriginalPotions);
        }

        Replacements.Remove(inventory);
    }

    private static void RestoreOriginalPotionSlots(
        NMerchantInventory merchantInventory,
        MerchantInventory inventory,
        ReplacementState state
    )
    {
        FreeSlots(state.AddedRelicSlots);
        for (int i = 0; i < state.OriginalPotionSlots.Length; i++)
        {
            NMerchantPotion potionSlot = state.OriginalPotionSlots[i];
            potionSlot.Visible = true;
            potionSlot.Initialize(merchantInventory);
            potionSlot.FillSlot(state.OriginalPotions[i]);
        }

        NMerchantDialogue? dialogue = MerchantDialogueField.GetValue(merchantInventory) as NMerchantDialogue;
        foreach (MerchantPotionEntry potionEntry in state.OriginalPotions)
        {
            potionEntry.PurchaseCompleted += (status, entry) =>
                OnPurchaseCompletedMethod.Invoke(merchantInventory, [status, entry]);
            if (dialogue is not null)
                potionEntry.PurchaseFailed += dialogue.ShowForPurchaseAttempt;
        }

        RestoreOriginalInventory(inventory, state);
    }

    private static void FreeSlots(IEnumerable<NMerchantRelic> slots)
    {
        foreach (NMerchantRelic slot in slots)
        {
            if (!GodotObject.IsInstanceValid(slot))
                continue;

            slot.GetParent()?.RemoveChild(slot);
            slot.Free();
        }
    }
}
