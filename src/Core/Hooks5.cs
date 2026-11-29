using System;
using HarmonyLib;
using UnityEngine;

namespace Realwirtschaft
{
    // ======================================================================= Features je Spielstand (seit 1.6)

    /// <summary>Menü „Neues Spiel“: Knopf für die Feature-Auswahl einfügen und die Auswahl beginnen.</summary>
    [HarmonyPatch(typeof(Menu_NewGameSettings), "OnEnable")]
    static class P_NewGameSettingsOpen
    {
        static void Postfix(Menu_NewGameSettings __instance)
        {
            try
            {
                Feat.BeginPending();
                G.TryFind();
                UI.UiKit.EnsureInit();
                if (!UI.UiKit.Ready) return;
                var bar = __instance.transform.Find("WindowMain/Titelleiste") ?? __instance.transform.Find("WindowMain");
                if (!bar || bar.Find("RW_Features")) return;
                var b = UI.UiKit.Button(bar, Loc.T("Realwirtschaft-Features", "Realwirtschaft features"), () => UI.Windows.Features.Open(), 260, 30,
                    Loc.T("Alle Systeme des Mods für dieses neue Spiel an- und ausschalten. Im Spielstand sind sie danach fest.", "Switch all mod systems on or off for this new game. They are locked in the save afterwards."));
                b.name = "RW_Features";
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f); rt.pivot = new Vector2(1, 0.5f);
                rt.anchoredPosition = new Vector2(-60, 0); rt.sizeDelta = new Vector2(260, 30);
            }
            catch (Exception e) { Plugin.Err("NewGameSettings", e); }
        }
    }

    // ======================================================================= Markenreservierung (seit 1.7)
    [HarmonyPatch(typeof(textScript), "GetRandomNpcIP")]
    static class P_ReserveNpcIp
    {
        static void Prefix(textScript __instance) { try { Brands.BlockIps(__instance); } catch (Exception e) { Plugin.Err("Brands.BlockIps", e); } }
    }

    [HarmonyPatch(typeof(textScript), "GetRandomNpcGame")]
    static class P_ReserveNpcGameName
    {
        static void Prefix(textScript __instance) { try { Brands.BlockGameNames(__instance); } catch (Exception e) { Plugin.Err("Brands.BlockGameNames", e); } }
    }

    [HarmonyPatch(typeof(Menu_NewGameSettings), "BUTTON_Abbrechen")]
    static class P_NewGameSettingsCancel
    {
        static void Prefix()
        {
            Feat.CancelPending();
            try { UI.Windows.Features.Close(); } catch { }
        }
    }

    [HarmonyPatch(typeof(Menu_NewGameSettings), "BUTTON_OK")]
    static class P_NewGameSettingsOk
    {
        static void Prefix() { try { UI.Windows.Features.Close(); } catch { } }
    }
}
