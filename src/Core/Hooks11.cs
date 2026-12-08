using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Realwirtschaft.UI;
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

    // ======================================================================= Echte Spielemagazine (seit 1.14)

    /// <summary>Nach der Wertung zum Release: Die Magazine testen, ihr Durchschnitt wird die Wertung des Spiels.</summary>
    [HarmonyPatch(typeof(gameScript), "CalcReview")]
    static class P_MagReview
    {
        static void Prefix(gameScript __instance, bool entwicklungsbericht, out bool __state)
        {
            __state = !entwicklungsbericht && __instance && __instance.reviewTotal <= 0;
        }

        static void Postfix(gameScript __instance, bool __state)
        {
            if (!__state || !__instance || __instance.reviewTotal <= 0) return;
            try { MmoCare.OnAddonReview(__instance); } catch (Exception e) { Plugin.Err("MmoCare.Addon", e); }
            if (!Magazines.On)
            {
                try
                {
                    double d = SportLicenses.ReviewDelta(__instance, null) + F2p.ReviewDelta(__instance, null);
                    if (d != 0) __instance.reviewTotal = G.Clamp((int)Math.Round(__instance.reviewTotal + d), 1, 100);
                }
                catch (Exception e) { Plugin.Err("Sport.Review", e); }
                return;
            }
            try { Magazines.OnReview(__instance); } catch (Exception e) { Plugin.Err("Magazines.Review", e); }
        }
    }

    /// <summary>Review-Fenster des Spiels: „Ø aus n Tests“ und ein Knopf zum Pressespiegel.</summary>
    [HarmonyPatch(typeof(Menu_Review), "Init", new[] { typeof(gameScript) })]
    static class P_MagReviewMenu
    {
        const string Name = "RW_PressReview";

        static void Postfix(Menu_Review __instance, gameScript s_)
        {
            try
            {
                var m = __instance; if (!m) return;
                var ex = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == Name);
                Magazines.Result r = null;
                if (Magazines.On && s_ && !s_.typ_bundle && !s_.typ_bundleAddon) r = Magazines.Of(s_);
                if (r == null || r.Scores.Count == 0) { if (ex) ex.gameObject.SetActive(false); return; }

                if (!s_.retro && m.uiObjects != null && m.uiObjects.Length > 13 && m.uiObjects[13])
                {
                    var t = m.uiObjects[13].GetComponent<Text>();
                    if (t) t.text = Loc.T($"Ø aus {r.Scores.Count} Tests", $"avg. of {r.Scores.Count} reviews");
                }
                // Folgefenster (Auftragsabrechnung, Gamepass-Frage) nicht überspringen
                bool follow = false;
                try { var tr = Traverse.Create(m); follow = tr.Field("showContractAbrechnung").GetValue<bool>() || tr.Field("showGamePassFrage").GetValue<bool>(); } catch { }
                if (follow) { if (ex) ex.gameObject.SetActive(false); return; }

                GameObject go = ex ? ex.gameObject : null;
                if (!go)
                {
                    Button orig = null; float best = 0;
                    foreach (var b in m.GetComponentsInChildren<Button>(true))
                    {
                        if (!b.gameObject.activeInHierarchy) continue;
                        bool close = false;
                        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) if (b.onClick.GetPersistentMethodName(i) == "BUTTON_Close") close = true;
                        if (!close) continue;
                        var tx = b.GetComponentInChildren<Text>(true);
                        if (!tx || string.IsNullOrEmpty(tx.text)) continue;
                        var rc = ((RectTransform)b.transform).rect; float area = rc.width * rc.height;
                        if (area > best) { best = area; orig = b; }
                    }
                    if (!orig) { Plugin.Log.LogWarning("Pressespiegel: kein beschrifteter Schließen-Knopf im Review-Fenster – Pressespiegel über Fans & Medien."); return; }
                    var o = (RectTransform)orig.transform;
                    var parent = (RectTransform)o.parent;
                    go = UnityEngine.Object.Instantiate(orig.gameObject, parent, false);
                    go.name = Name;
                    UiKit.Strip(go);
                    var lbl = go.GetComponentInChildren<Text>(true);
                    string text = Loc.T("Pressespiegel", "Press reviews");
                    if (lbl) { lbl.supportRichText = true; lbl.text = text; }
                    UiKit.Tooltip(go, Loc.T("Alle Einzelwertungen der Magazine und Testseiten (Realwirtschaft)", "All individual scores from magazines and review sites (Realwirtschaft)"));
                    PlatButton.Place(o, (RectTransform)go.transform, parent, lbl, text, "Pressespiegel");
                }
                go.SetActive(true);
                var btn = go.GetComponent<Button>();
                btn.onClick = new Button.ButtonClickedEvent();
                var g = s_; int id = g.myID;
                btn.onClick.AddListener(() =>
                {
                    G.Sound(3);
                    try { m.reviewTotalLerp = g.reviewTotal; m.BUTTON_Close(); Windows.Mags.ShowGame(id); } catch (Exception e) { Plugin.Err("Pressespiegel", e); }
                });
                btn.interactable = true;
            }
            catch (Exception e) { Plugin.Err("Magazines.Menu", e); }
        }
    }

    // ======================================================================= Lokalisierung, MMO-Pflege (seit 1.15)

    /// <summary>
    /// Wochenverkauf eigener Spiele: Die festen Sprach-Abzüge des Spiels entfallen (die Lokalisierung der Mod rechnet mit echten
    /// Marktanteilen); bei eigenen MMOs ersetzt die Mod die Abwanderung durch ihr Modell aus Inhalt und Zustand.
    /// </summary>
    [HarmonyPatch(typeof(gameScript), "SellGame")]
    static class P_SellGameLocMmo
    {
        static void Prefix(gameScript __instance, out object[] __state)
        {
            __state = null;
            bool[] saved = null; MmoCare.Pre pre = null;
            try
            {
                if (__instance && __instance.isOnMarket && Localization.Applies(__instance))
                {
                    saved = (bool[])__instance.gameLanguage.Clone();
                    for (int i = 0; i < __instance.gameLanguage.Length; i++) __instance.gameLanguage[i] = true;
                }
            }
            catch (Exception e) { Plugin.Err("Localization.Pre", e); }
            try { pre = MmoCare.Before(__instance); } catch (Exception e) { Plugin.Err("MmoCare.Pre", e); }
            bool[] iap = null; F2p.Pre fpre = null;
            try
            {
                fpre = F2p.Before(__instance);
                if (fpre != null && __instance.inAppPurchase != null)
                {
                    // Die festen In-App-Häkchen ersetzt das Modell der Mod (Umsatz im Postfix)
                    iap = (bool[])__instance.inAppPurchase.Clone();
                    for (int i = 0; i < __instance.inAppPurchase.Length; i++) __instance.inAppPurchase[i] = false;
                }
            }
            catch (Exception e) { Plugin.Err("F2p.Pre", e); }
            if (saved != null || pre != null || fpre != null) __state = new object[] { saved, pre, iap, fpre };
        }

        static void Postfix(gameScript __instance, object[] __state)
        {
            if (__state == null) return;
            if (__state[1] is MmoCare.Pre pre) { try { MmoCare.After(__instance, pre); } catch (Exception e) { Plugin.Err("MmoCare.Week", e); } }
            if (__state.Length > 3 && __state[3] is F2p.Pre fp) { try { F2p.After(__instance, fp); } catch (Exception e) { Plugin.Err("F2p.Week", e); } }
        }

        static Exception Finalizer(Exception __exception, gameScript __instance, object[] __state)
        {
            try
            {
                if (__state != null && __state[0] is bool[] saved && __instance && __instance.gameLanguage != null)
                    for (int i = 0; i < saved.Length && i < __instance.gameLanguage.Length; i++) __instance.gameLanguage[i] = saved[i];
            }
            catch { }
            try
            {
                if (__exception != null && __state != null && __state.Length > 3 && __state[3] is F2p.Pre fp && __instance) __instance.abonnements = fp.A;
            }
            catch { }
            try
            {
                if (__state != null && __state.Length > 2 && __state[2] is bool[] iap && __instance && __instance.inAppPurchase != null)
                    for (int i = 0; i < iap.Length && i < __instance.inAppPurchase.Length; i++) __instance.inAppPurchase[i] = iap[i];
            }
            catch { }
            return __exception;
        }
    }

    /// <summary>Fertiges Update eines eigenen MMOs zählt als Patch.</summary>
    [HarmonyPatch(typeof(taskUpdate), "Complete")]
    static class P_MmoUpdateDone
    {
        static void Prefix(taskUpdate __instance, out int[] __state)
        {
            __state = null;
            try { __state = new[] { __instance.targetID, __instance.devCosts, __instance.pointsGameplay, __instance.pointsGrafik + __instance.pointsSound + __instance.pointsTechnik, __instance.pointsBugs }; } catch { }
        }

        static void Postfix(int[] __state)
        {
            if (__state == null || !MmoCare.On) return;
            try { var g = G.Game(__state[0]); if (g) MmoCare.OnUpdate(g, __state[1], __state[2], __state[3], __state[4]); }
            catch (Exception e) { Plugin.Err("MmoCare.Update", e); }
            try { var g = G.Game(__state[0]); if (g && F2p.On) F2p.OnUpdate(g, __state[1], __state[2], __state[3], __state[4]); }
            catch (Exception e) { Plugin.Err("F2p.Update", e); }
        }
    }

    // ======================================================================= Free-to-Play (seit 1.16)

    /// <summary>Fertiges F2P-Update (Entwicklungsraum): neuer Inhalt für das Modell der Mod.</summary>
    [HarmonyPatch(typeof(taskF2PUpdate), "Complete")]
    static class P_F2pUpdateDone
    {
        static void Prefix(taskF2PUpdate __instance, out object[] __state)
        {
            __state = null;
            try { __state = new object[] { __instance.targetID, __instance.devCosts, __instance.quality }; } catch { }
        }

        static void Postfix(object[] __state)
        {
            if (__state == null || !F2p.On) return;
            try { var g = G.Game((int)__state[0]); if (g) F2p.OnF2pUpdate(g, (int)__state[1], (float)__state[2]); }
            catch (Exception e) { Plugin.Err("F2p.F2pUpdate", e); }
        }
    }

    /// <summary>MMO auf Free-to-Play umstellen (Spielmenü): Zeitpunkt bewerten, frühere Spieler, VIP-Status, Inhalt und Zustand übernehmen.</summary>
    [HarmonyPatch(typeof(Menu_W_MMOtoF2P), "BUTTON_Yes")]
    static class P_MmoToF2p
    {
        static readonly System.Reflection.FieldInfo GameField = AccessTools.Field(typeof(Menu_W_MMOtoF2P), "game_");

        static void Prefix(Menu_W_MMOtoF2P __instance, out object[] __state)
        {
            __state = null;
            try
            {
                var g = GameField?.GetValue(__instance) as gameScript;
                if (g) __state = new object[] { g, g.abonnements, g.bestAbonnements, g.sellsTotal, G.AllGames.Select(x => x.myID).ToList() };
            }
            catch { }
        }

        static void Postfix(object[] __state)
        {
            if (__state == null || !F2p.On) return;
            try
            {
                var old = (gameScript)__state[0];
                var known = new HashSet<int>((List<int>)__state[4]);
                var neu = G.AllGames.LastOrDefault(x => !known.Contains(x.myID) && x.gameTyp == 2 && x.f2pConverted)
                       ?? G.AllGames.LastOrDefault(x => x.gameTyp == 2 && x.f2pConverted && x.weeksOnMarket == 0 && x.GetNameSimple() == old.GetNameSimple());
                if (neu) F2p.OnConverted(old, (long)__state[1], (long)__state[2], (long)__state[3], neu);
            }
            catch (Exception e) { Plugin.Err("F2p.Convert", e); }
        }
    }
}
