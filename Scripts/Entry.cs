using System.Reflection;
using ArknightsMap.Scripts.Acts;
using ArknightsMap.Scripts.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Audio;
using STS2RitsuLib.Combat.CardTargeting;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Telemetry;
using STS2RitsuLib.Utils.Persistence;

namespace ArknightsMap.Scripts;

public sealed class WheatBeerCounter
{
    public int Value { get; set; }
}

[ModInitializer(nameof(Init))]
public class Entry
{
    public const string ModId = "ArknightsMap";
    public static readonly Logger Logger = RitsuLibFramework.CreateLogger(ModId);
    public static bool isDemo = true;

    public static void Init()
    {
        var harmony = new Harmony(ModId);
        harmony.PatchAll();
        var assembly = Assembly.GetExecutingAssembly();
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);
        SettingsPage.Register();
        // 自动注册内容
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

        InitActs();

        using (RitsuLibFramework.BeginModDataRegistration(ModId))
        {
            var store = RitsuLibFramework.GetDataStore(ModId);

            store.Register<WheatBeerCounter>(
                key: "wheatbeercounter",
                fileName: "wheatbeercounter.json",
                scope: SaveScope.Profile,
                defaultFactory: () => new WheatBeerCounter(),
                autoCreateIfMissing: true
            );
        }

        FmodStudioDeferredBankRegistration.RegisterBank("res://ArknightsMap/audio/ArknightsMap.bank");
        FmodStudioDeferredBankRegistration.RegisterStudioGuidMappings("res://ArknightsMap/audio/GUIDs.txt");
    
    }

    private static void InitActs()
    {
        ModContentPackBuilder packBuilder = RitsuLibFramework.CreateContentPack(ModId);
        // act 2
        {
            // 有原版地图
            if (SettingsPage.Act2Binding.Read())
            {
                if (SettingsPage.WildsBinding.Read())
                {
                    packBuilder.ActEnterUniformPool(1);
                    packBuilder.ActEnterUniformPoolCandidate<Wilds>(1, ctx => true);
                }
                if (isDemo)
                {
                    if (SettingsPage.AthenaiusBinding.Read())
                    {
                        packBuilder.ActEnterUniformPoolCandidate<Athenaius>(1, ctx => true);
                    }
                }
            }
            
            else
            {
                List<Action<int>> validActs = [];
                if (SettingsPage.WildsBinding.Read())
                {
                    validActs.Add(res => packBuilder.ActEnterForce<Wilds>(1, 100, ctx => ctx.Rng.NextInt(res) == 0));
                }
                if (isDemo)
                {
                    if (SettingsPage.AthenaiusBinding.Read())
                    {
                        validActs.Add(res => packBuilder.ActEnterForce<Athenaius>(1, 100, ctx => ctx.Rng.NextInt(res) == 0));
                    }
                }
                for (int i = 0; i < validActs.Count; i++)
                {
                    validActs[i](validActs.Count - i);
                }

            }
        }
        // act 3
        {
            // 有原版地图
            if (SettingsPage.Act3Binding.Read())
            {
                packBuilder.ActEnterUniformPool(2);
                if (isDemo)
                {
                    if (SettingsPage.SnowyMountainBinding.Read())
                    {
                        packBuilder.ActEnterUniformPoolCandidate<SnowyMountain>(2, ctx => true);
                    }
                }

                if (SettingsPage.LateranoBinding.Read())
                {
                    packBuilder.ActEnterUniformPoolCandidate<Laterano>(2, ctx => true);
                }
                
            }
            else
            {
                List<Action<int>> validActs = [];
                if (isDemo)
                {
                    if (SettingsPage.SnowyMountainBinding.Read())
                    {
                        validActs.Add(res =>
                            packBuilder.ActEnterForce<SnowyMountain>(2, 100, ctx => ctx.Rng.NextInt(res) == 0));
                    }
                }

                if (SettingsPage.LateranoBinding.Read())
                {
                    validActs.Add(res => packBuilder.ActEnterForce<Laterano>(2, 100, ctx => ctx.Rng.NextInt(res) == 0));
                }
                for (int i = 0; i < validActs.Count; i++)
                {
                    validActs[i](validActs.Count - i);
                }
            }
        }
        packBuilder.Apply();
    }

    public static readonly TargetType SelfOrEnemy = CustomTargetType.RegisterSingleTargetType(
    Entry.ModId, "self_or_enemy",
    (creature, player) => creature.IsAlive && (creature.IsEnemy || creature == player.Creature));
}
