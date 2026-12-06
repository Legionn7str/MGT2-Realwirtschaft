using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    // ======================================================================= Publishing-Börse, externe Fertigung, freies Remaster (seit 1.13)

    /// <summary>Presswerk: nach dem Wochenverkauf eines Spiels den Box-Bestand auffüllen.</summary>
    [HarmonyPatch(typeof(gameScript), "SellGame")]
    static class P_PressAfterSell
    {
        static void Postfix(gameScript __instance)
        {
            if (!Press.On) return;
            try { Press.AfterSell(__instance); } catch (Exception e) { Plugin.Err("Press", e); }
        }
    }

    /// <summary>
    /// Mehr Publishing-Angebote: Das Spiel erlaubt nur „Studiostufe ÷ 2 + 1“ Angebote im Jahr. Die Mod zählt selbst mit
    /// (einstellbar, mehr mit gutem Ruf und eigenem Label) und gibt dem Spiel für die Prüfung den passenden Zählerstand.
    /// </summary>
    [HarmonyPatch(typeof(publisherScript), "ReleaseTheGame")]
    static class P_PubOfferCap
    {
        // ReleaseTheGame entscheidet über Publishing-Angebote – für neue Spiele (CreateNewGame2) und fertige Spiele aus der Entwicklung.
        static void Prefix(out int __state)
        {
            __state = int.MinValue;
            if (!Publishing.On) return;
            try
            {
                var pp = Publishing.P;
                if (pp.CapYear != G.Year) { pp.CapYear = G.Year; pp.CapCount = 0; }
                __state = G.M.pubOffersAmount;
                G.M.pubOffersAmount = pp.CapCount < Publishing.OffersCapNow() ? 0 : 99999;
            }
            catch (Exception e) { Plugin.Err("PubOfferCap", e); }
        }

        static Exception Finalizer(Exception __exception, gameScript script_, int __state)
        {
            if (__state == int.MinValue) return __exception;
            try
            {
                bool made = G.M.pubOffersAmount > 0 && G.M.pubOffersAmount != 99999 && script_ && script_.pubAngebot;
                G.M.pubOffersAmount = __state;
                if (made) { Publishing.P.CapCount++; G.M.pubOffersAmount++; }
            }
            catch { }
            return __exception;
        }
    }

    /// <summary>Vertrag über das Angebotsmenü des Spiels: für die Bilanz je Deal mitzählen.</summary>
    [HarmonyPatch(typeof(MenuPublishingOfferVerhandlung), "CreateGame")]
    static class P_PubVanillaDeal
    {
        static void Prefix(gameScript ___game_, out gameScript __state) { __state = ___game_; }
        static void Postfix(gameScript __state)
        {
            if (!Publishing.On || !__state) return;
            try { Publishing.OnVanillaDeal(__state); } catch (Exception e) { Plugin.Err("PubVanillaDeal", e); }
        }
    }

    /// <summary>Remaster frei gestalten: Genre, Thema, Zielgruppe, Größe, Spieltyp und alle Design-Regler bleiben änderbar.</summary>
    [HarmonyPatch(typeof(Menu_DevGame), "InitRemaster")]
    static class P_RemasterFree
    {
        static void Postfix(Menu_DevGame __instance)
        {
            try
            {
                if (!State.Active || !Cfg.RemasterFree.Value) return;
                var ui = __instance.uiObjects;
                foreach (int i in new[] { 126, 127, 128, 129 }) { var b = ui[i] ? ui[i].GetComponent<Button>() : null; if (b) b.interactable = true; }
                // Genre/Thema-Knöpfe wie bei einem neuen Spiel – mit den Freischaltungen des Spiels
                var fs = Traverse.Create(__instance).Field("forschungSonstiges_").GetValue<forschungSonstiges>();
                if (fs) { fs.Unlock(35, ui[18], ui[15]); fs.Unlock(36, ui[19], ui[16]); }
                else { SetOn(ui[15]); SetOn(ui[16]); }
                try { AccessTools.Method(typeof(Menu_DevGame), "Unlock").Invoke(__instance, new object[] { 25, ui[20], ui[17] }); } catch { SetOn(ui[17]); }
                AccessTools.Method(typeof(Menu_DevGame), "LockDesign").Invoke(__instance, new object[] { true });
                // Handy/Arcade: Spieltyp bleibt wie beim Spiel gesperrt
                var dd = ui[146] ? ui[146].GetComponent<Dropdown>() : null;
                if (dd && dd.value == 4) { var b = ui[126].GetComponent<Button>(); if (b) b.interactable = false; }
            }
            catch (Exception e) { Plugin.Err("RemasterFree", e); }
        }

        static void SetOn(GameObject go) { var b = go ? go.GetComponent<Button>() : null; if (b) b.interactable = true; }
    }
}
