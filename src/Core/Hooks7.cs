using System;
using HarmonyLib;
using Realwirtschaft.UI;

namespace Realwirtschaft
{
    // ======================================================================= Plattformen flexibel (seit 1.7.3)

    /// <summary>Plätze 5–8 erhöhen den Entwicklungsaufwand wie die Plätze 1–4.</summary>
    [HarmonyPatch(typeof(gameScript), "CalcPlatformComplex")]
    static class P_FlexComplex
    {
        static void Postfix(gameScript __instance, float points, ref float __result)
        {
            try { if (ExtraPlatforms.On) __result += points * ExtraPlatforms.ExtraComplex(__instance); } catch { }
        }
    }

    /// <summary>Belegte Plattform-Plätze bleiben während der Entwicklung austauschbar.</summary>
    [HarmonyPatch(typeof(Menu_Dev_ChangePlatform), "Update")]
    static class P_FlexChangeUpdate
    {
        static void Postfix(Menu_Dev_ChangePlatform __instance) { try { ExtraPlatforms.UnlockSlots(__instance); } catch { } }
    }

    [HarmonyPatch(typeof(Menu_Dev_ChangePlatform), "BUTTON_Ok")]
    static class P_FlexChangeOk
    {
        static bool Prefix(Menu_Dev_ChangePlatform __instance) { try { return ExtraPlatforms.OkAllowed(__instance); } catch (Exception e) { Plugin.Err("Flex.Ok", e); return true; } }
        static void Postfix(Menu_Dev_ChangePlatform __instance) { try { ExtraPlatforms.AfterOk(__instance); } catch (Exception e) { Plugin.Err("Flex.AfterOk", e); } }
    }

    /// <summary>Knopf „Plattformen 5–8“ im Menü „Plattform ändern“.</summary>
    [HarmonyPatch(typeof(Menu_Dev_ChangePlatform), "Init", new[] { typeof(gameScript) })]
    static class P_FlexChangeInit
    {
        static void Postfix(Menu_Dev_ChangePlatform __instance)
        {
            try
            {
                var m = __instance;
                PlatButton.Inject(m, () => m.gS_ ? ExtraPlatforms.Of(m.gS_.myID).Count : 0, () => Windows.ExtraPlat.OpenFor(m));
            }
            catch (Exception e) { Plugin.Err("Flex.ChangeInit", e); }
        }
    }

    /// <summary>Knopf „Plattformen 5–8“ im Entwicklungsmenü; Auswahl eines vorherigen Spiels verwerfen.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "Init", new[] { typeof(roomScript) })]
    static class P_FlexDevInit
    {
        static void Postfix(Menu_DevGame __instance)
        {
            try
            {
                ExtraPlatforms.MenuOpened();
                var m = __instance;
                PlatButton.Inject(m, () => ExtraPlatforms.Pending.Count, () => Windows.ExtraPlat.OpenFor(m));
            }
            catch (Exception e) { Plugin.Err("Flex.DevInit", e); }
        }
    }

    /// <summary>Beim Entwicklungsstart die vorgemerkten Plätze 5–8 an das neue Spiel hängen und das Devkit-Entgelt buchen.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "BUTTON_Start")]
    static class P_FlexStart
    {
        static void Prefix(Menu_DevGame __instance) { try { ExtraPlatforms.BeginStart(__instance); } catch (Exception e) { Plugin.Err("Flex.Start", e); } }
        static Exception Finalizer(Exception __exception) { ExtraPlatforms.EndStart(); return __exception; }
    }

    [HarmonyPatch(typeof(games), "CreateNewGame")]
    static class P_FlexCreate
    {
        static void Postfix(gameScript __result) { try { ExtraPlatforms.Created(__result); } catch (Exception e) { Plugin.Err("Flex.Create", e); } }
    }
}
