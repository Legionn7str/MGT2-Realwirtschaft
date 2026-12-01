using System;
using System.Linq;
using HarmonyLib;
using Realwirtschaft.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    // ======================================================================= Plattformen flexibel (seit 1.7.3)

    /// <summary>Plätze 5–16 erhöhen den Entwicklungsaufwand wie die Plätze 1–4.</summary>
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

    /// <summary>Knopf „Plattformen 5–16“ im Menü „Plattform ändern“.</summary>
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

    /// <summary>Knopf „Plattformen 5–16“ im Entwicklungsmenü; Auswahl eines vorherigen Spiels verwerfen.</summary>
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

    /// <summary>Beim Entwicklungsstart die vorgemerkten Plätze 5–16 an das neue Spiel hängen und das Devkit-Entgelt buchen.</summary>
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

    // ======================================================================= Spiel-Details (seit 1.8)

    /// <summary>Umsatzfenster eines Spiels: Knopf „Details“ und die Plattformen 5–16 unter Entwickler/Publisher.</summary>
    [HarmonyPatch(typeof(Menu_Game_Umsatz), "Init", new[] { typeof(gameScript) })]
    static class P_GameUmsatzInit
    {
        const string Name = "RW_GameDetails";

        static void Postfix(Menu_Game_Umsatz __instance, gameScript game_)
        {
            try
            {
                var g = game_; if (!g || !__instance) return;
                var m = __instance;
                // Plattformen 5–16
                string extra = ExtraPlatforms.Names(g);
                if (extra.Length > 0 && m.uiObjects != null && m.uiObjects.Length > 1 && m.uiObjects[1])
                {
                    var t = m.uiObjects[1].GetComponent<Text>();
                    if (t) { t.supportRichText = true; t.text += "\n<color=grey>" + Loc.T("+ Plattformen 5–16: ", "+ Platforms 5–16: ") + extra + "</color>"; }
                }
                Inject(m, g);
            }
            catch (Exception e) { Plugin.Err("GameDetails.Inject", e); }
        }

        /// <summary>
        /// Das Umsatzfenster hat nur Symbol-Knöpfe (Haken unten, „X“ oben). Dann den Haken-Knopf klonen,
        /// links daneben setzen und das Symbol durch „Info“ ersetzen (seit 1.10).
        /// </summary>
        static GameObject IconButton(Menu_Game_Umsatz m)
        {
            var yes = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Button_Yes" && x.GetComponent<Button>());
            if (!yes) { Plugin.Log.LogWarning("Spiel-Details: kein Knopf im Umsatzfenster gefunden – Details über Übersicht → Spiel-Details."); return null; }
            var o = (RectTransform)yes;
            var go = UnityEngine.Object.Instantiate(yes.gameObject, o.parent, false);
            go.name = Name;
            UiKit.Strip(go);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = o.anchoredPosition - new Vector2(o.rect.width + 10f, 0f);
            var info = UiKit.Sprite("iconInfo");
            foreach (var img in go.GetComponentsInChildren<Image>(true))
                if (img.gameObject != go && info) { img.sprite = info; img.preserveAspect = true; }
            UiKit.Tooltip(go, Loc.T("Spiel-Details: alle Zahlen und Systeme dieses Spiels (Realwirtschaft) – Stores, Sales, Mods, Katalog, Awards, Reviews …", "Game details: all figures and systems of this game (Realwirtschaft) – stores, sales, mods, catalog, awards, reviews …"));
            return go;
        }

        static void Inject(Menu_Game_Umsatz m, gameScript g)
        {
            var ex = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == Name);
            GameObject go = ex ? ex.gameObject : null;
            if (!go)
            {
                // Vorlage: der Schließen-Knopf mit Beschriftung (nicht das „X“)
                Button orig = null; float best = 0;
                foreach (var b in m.GetComponentsInChildren<Button>(true))
                {
                    if (!b.gameObject.activeInHierarchy) continue;
                    bool close = false;
                    for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) if (b.onClick.GetPersistentMethodName(i) == "BUTTON_Close") close = true;
                    if (!close) continue;
                    var tx = b.GetComponentInChildren<Text>(true);
                    if (!tx || string.IsNullOrEmpty(tx.text)) continue;
                    var r = ((RectTransform)b.transform).rect; float area = r.width * r.height;
                    if (area > best) { best = area; orig = b; }
                }
                if (!orig) { go = IconButton(m); if (!go) return; }
                else
                {
                var o = (RectTransform)orig.transform;
                var parent = (RectTransform)o.parent;
                go = UnityEngine.Object.Instantiate(orig.gameObject, parent, false);
                go.name = Name;
                UiKit.Strip(go);
                var lbl = go.GetComponentInChildren<Text>(true);
                string text = Loc.T("Details", "Details");
                if (lbl) { lbl.supportRichText = true; lbl.text = text; }
                UiKit.Tooltip(go, Loc.T("Alle Zahlen und Systeme dieses Spiels (Realwirtschaft): Stores, Sales, Mods, Katalog, Awards, Reviews …", "All figures and systems of this game (Realwirtschaft): stores, sales, mods, catalog, awards, reviews …"));
                PlatButton.Place(o, (RectTransform)go.transform, parent, lbl, text, "Spiel-Details");
                }
            }
            go.SetActive(true);
            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            int id = g.myID;
            btn.onClick.AddListener(() =>
            {
                G.Sound(3);
                try { m.BUTTON_Close(); Windows.GameInfo.Show(id); } catch (Exception e) { Plugin.Err("Spiel-Details", e); }
            });
            btn.interactable = true;
        }
    }

    /// <summary>Tooltip eines Spiels: Plattformen 5–16 direkt unter den Plätzen 1–4.</summary>
    [HarmonyPatch(typeof(gameScript), "GetTooltip")]
    static class P_GameTooltipPlatforms
    {
        static void Postfix(gameScript __instance, ref string __result)
        {
            try
            {
                if (!ExtraPlatforms.On || __result == null) return;
                var l = ExtraPlatforms.Of(__instance.myID);
                if (l.Count == 0) return;
                int at = -1;
                foreach (var p in __instance.gamePlatformScript)
                {
                    if (!p) continue;
                    string n = p.GetName() + "</color>\n";
                    int i = __result.LastIndexOf(n, StringComparison.Ordinal);
                    if (i >= 0) at = Math.Max(at, i + n.Length);
                }
                if (at < 0) return;
                var sb = new System.Text.StringBuilder();
                foreach (int pid in l)
                {
                    var p = ExtraPlatforms.P(pid); if (!p) continue;
                    sb.Append(p.IsVerfuegbar() ? "<color=grey>" : "<color=red>").Append(p.GetName()).Append("</color>\n");
                }
                __result = __result.Insert(at, sb.ToString());
            }
            catch { }
        }
    }
}
