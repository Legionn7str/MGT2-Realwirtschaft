using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    /// <summary>
    /// Plattformen flexibel (seit 1.7.3):
    /// • Plattformen eines Spiels lassen sich während der Entwicklung jederzeit tauschen oder entfernen
    ///   (das Spiel erlaubt das sonst nur, wenn eine Plattform vom Markt genommen wurde).
    /// • Bis zu 16 Plattformen je Spiel (bis 1.10: acht). Das Spiel kennt fest vier Plätze (Spielstand, Menüs, Verkaufsrechnung);
    ///   die Plätze 5–16 führt deshalb die Mod. Sie kosten das Devkit-Entgelt wie die Plätze 1–4, erhöhen den
    ///   Entwicklungsaufwand nach der Komplexität der Plattform (wie im Spiel: +10 / +30 / +60 %) und bringen
    ///   zusätzliche Verkäufe nach Marktanteil und Genre-Eignung – mit derselben Formel, mit der das Spiel die Plätze 1–4 rechnet.
    /// </summary>
    public static class ExtraPlatforms
    {
        public const int Max = 12;   // Plätze 5–16 (seit 1.11, vorher 5–16)
        public static bool On { get { try { return Cfg.FlexPlatforms.Value && G.M && !G.M.multiplayer; } catch { return false; } } }

        static Dictionary<int, List<int>> D
        {
            get
            {
                var x = State.S?.X; if (x == null) return null;
                if (x.ExtraPlat == null) x.ExtraPlat = new Dictionary<int, List<int>>();
                return x.ExtraPlat;
            }
        }

        /// <summary>Auswahl für das Spiel, das gerade im Entwicklungsmenü eingerichtet wird (noch ohne Spiel-ID).</summary>
        public static readonly List<int> Pending = new List<int>();

        static readonly List<int> Empty = new List<int>();

        public static List<int> Of(int gameId) { var d = D; return d != null && d.TryGetValue(gameId, out var l) && l != null ? l : Empty; }

        static List<int> ListFor(int gameId)
        {
            var d = D; if (d == null) return new List<int>();
            if (!d.TryGetValue(gameId, out var l) || l == null) d[gameId] = l = new List<int>();
            return l;
        }

        public static platformScript P(int id) { if (id < 0) return null; foreach (var p in G.Platforms) if (p.myID == id) return p; return null; }

        /// <summary>Aufschlag auf den Entwicklungsaufwand je Plattform (wie <c>gameScript.CalcPlatformComplex</c>).</summary>
        public static float Complex(platformScript p)
        {
            if (!p) return 0f;
            switch (p.complex) { case 0: return 0.1f; case 1: return 0.3f; case 2: return 0.6f; default: return 0f; }
        }

        /// <summary>Postfix von <c>CalcPlatformComplex</c>: die Plätze 5–16 zählen wie die Plätze 1–4.</summary>
        public static float ExtraComplex(gameScript g)
        {
            var d = State.S?.X?.ExtraPlat;
            if (d == null || !g || !d.TryGetValue(g.myID, out var l) || l == null || l.Count == 0) return 0f;
            float s = 0f; foreach (int id in l) s += Complex(P(id));
            return s;
        }

        // ================================================================== Ziel: neues Spiel oder Spiel in Entwicklung
        public class Target
        {
            public gameScript Game;          // null = neues Spiel im Entwicklungsmenü
            public int[] Main = new int[0];
            public bool Handy, Arcade, Retro, Exklusiv, OwnOnly, Kind = true;
            public int GameTyp, MinTech;
            public bool[] Features;
            public string Name;
            public bool IsNew => Game == null;
            public List<int> Extras => Game != null ? ListFor(Game.myID) : Pending;
        }

        public static Target FromMenu(Menu_DevGame m)
        {
            int v = 0; try { v = m.uiObjects[146].GetComponent<Dropdown>().value; } catch { }
            var t = new Target
            {
                Main = m.g_GamePlatform ?? new int[0], GameTyp = m.g_GameTyp, Features = m.g_GameGameplayFeatures,
                Exklusiv = v == 1, OwnOnly = v == 2, Retro = v == 3, Arcade = v == 4, Handy = v == 5,
                Name = Loc.T("Neues Spiel", "New game"),
            };
            t.Kind = !m.typ_contractGame && !m.typ_addon && !m.typ_addonStandalone && !m.typ_mmoaddon && !m.typ_bundle && !m.typ_budget;
            return t;
        }

        public static Target FromGame(gameScript g)
        {
            var t = new Target
            {
                Game = g, Main = g.gamePlatform ?? new int[0], GameTyp = g.gameTyp, Features = g.gameGameplayFeatures,
                Exklusiv = g.exklusiv, OwnOnly = g.herstellerExklusiv, Retro = g.retro, Arcade = g.arcade, Handy = g.handy,
                MinTech = MinTech(g), Name = g.GetNameWithTag(),
            };
            t.Kind = g.inDevelopment && !g.typ_contractGame && !g.typ_addon && !g.typ_addonStandalone && !g.typ_mmoaddon && !g.typ_bundle && !g.typ_budget && !g.typ_bundleAddon && !g.typ_goty;
            return t;
        }

        static int MinTech(gameScript g)
        {
            int n = 1;
            try
            {
                var ef = G.Main.GetComponent<engineFeatures>();
                foreach (int f in g.gameEngineFeature) if (f >= 0 && f < ef.engineFeatures_TECH.Length && ef.engineFeatures_TECH[f] > n) n = ef.engineFeatures_TECH[f];
            }
            catch { }
            return n;
        }

        /// <summary>Slot 4 muss erforscht sein, bevor es die Plätze 5–16 gibt.</summary>
        public static bool SlotsUnlocked { get { try { return G.Main.GetComponent<unlockScript>().unlock[30]; } catch { return true; } } }

        /// <summary>null = Plätze 5–16 möglich, sonst der Grund.</summary>
        public static string Blocked(Target t)
        {
            if (!On) return Loc.T("Die Option „Plattformen tauschen & bis zu 16 Plattformen“ ist ausgeschaltet.", "The option \"Swap platforms & up to 16 platforms\" is off.");
            if (!t.Kind) return Loc.T("Für Auftragsspiele, Add-ons, Bundles und Budget-Versionen gibt es keine Zusatzplattformen.", "Contract games, add-ons, bundles and budget versions can't have extra platforms.");
            if (t.Retro) return Loc.T("Retro-Spiele erscheinen nur für vom Markt genommene Plattformen – dafür gibt es keine Plätze 5–16.", "Retro games only target discontinued platforms – no slots 5–16 for those.");
            if (t.Exklusiv) return Loc.T("Ein exklusives Spiel erscheint nur für eine Plattform.", "An exclusive game is released on one platform only.");
            if (t.Arcade) return Loc.T("Arcade-Automaten verkaufen sich unabhängig von Plattformen.", "Arcade cabinets sell independently of platforms.");
            if (!SlotsUnlocked) return Loc.T("Erforsche zuerst den vierten Plattform-Platz.", "Research the fourth platform slot first.");
            return null;
        }

        /// <summary>null = Plattform passt, sonst der Grund.</summary>
        public static string Why(Target t, platformScript p)
        {
            if (!p) return "?";
            if (p.IsProConsoleInDev()) return Loc.T("noch in Entwicklung", "still in development");
            if (!p.isUnlocked && p.ownerID != G.PlayerId) return Loc.T("noch nicht erschienen", "not released yet");
            if (p.vomMarktGenommen) return Loc.T("vom Markt genommen", "discontinued");
            if (t.Handy ? p.typ != 3 : (p.typ != 0 && p.typ != 1 && p.typ != 2)) return Loc.T("falscher Plattformtyp", "wrong platform type");
            if (t.OwnOnly && p.ownerID != G.PlayerId) return Loc.T("nur eigene Plattformen (herstellerexklusiv)", "own platforms only (manufacturer-exclusive)");
            if (!p.inBesitz) return Loc.T("Devkit fehlt", "no devkit");
            if ((t.GameTyp == 1 || t.GameTyp == 2) && !p.internet) return Loc.T("kein Internet (MMO/F2P)", "no internet (MMO/F2P)");
            if (!p.internet && NeedsInternet(t)) return Loc.T("kein Internet für die Online-Features", "no internet for the online features");
            if (t.MinTech > 0 && p.tech < t.MinTech - (CrossGen.On ? CrossGen.Gap : 0))
                return CrossGen.On ? Loc.T($"Technik {p.tech} – die Engine-Features brauchen {t.MinTech} (Last-Gen-Fassung ab {t.MinTech - CrossGen.Gap})", $"tech {p.tech} – the engine features need {t.MinTech} (last-gen version from {t.MinTech - CrossGen.Gap})")
                                   : Loc.T($"Technik {p.tech} – die Engine-Features brauchen {t.MinTech}", $"tech {p.tech} – the engine features need {t.MinTech}");
            string f = MissingFeature(t, p);
            if (f != null) return Loc.T("braucht das Feature ", "needs the feature ") + f;
            if (t.Main.Contains(p.myID)) return Loc.T("schon auf Platz 1–4", "already in slot 1–4");
            return null;
        }

        static bool NeedsInternet(Target t)
        {
            try
            {
                var gf = G.Main.GetComponent<gameplayFeatures>();
                if (t.Features == null) return false;
                for (int i = 0; i < t.Features.Length && i < gf.gameplayFeatures_INTERNET.Length; i++) if (t.Features[i] && gf.gameplayFeatures_INTERNET[i]) return true;
            }
            catch { }
            return false;
        }

        static string MissingFeature(Target t, platformScript p)
        {
            try
            {
                if (p.needFeatures == null || t.Features == null) return null;
                var gf = G.Main.GetComponent<gameplayFeatures>();
                foreach (int f in p.needFeatures)
                    if (f >= 0 && f < t.Features.Length && !t.Features[f]) return gf ? gf.GetName(f) : "#" + f;
            }
            catch { }
            return null;
        }

        /// <summary>Alle Plattformen mit Devkit, die für dieses Spiel als Platz 5–16 in Frage kommen (passend oder mit Grund).</summary>
        public static List<platformScript> Candidates(Target t)
        {
            var ex = t.Extras;
            return G.Platforms.Where(p => !ex.Contains(p.myID) && !t.Main.Contains(p.myID) && p.inBesitz && !p.vomMarktGenommen && !p.IsProConsoleInDev()
                                          && (t.Handy ? p.typ == 3 : p.typ <= 2))
                              .OrderBy(p => Why(t, p) != null).ThenByDescending(p => p.GetMarktanteil()).ToList();
        }

        public static int Cost(platformScript p) { try { return p ? p.GetDevCosts() : 0; } catch { return 0; } }

        /// <summary>Kosten der vorgemerkten Plattformen eines neuen Spiels (fällig beim Entwicklungsstart).</summary>
        public static long PendingCost() => Pending.Sum(id => (long)Cost(P(id)));

        // ================================================================== Hinzufügen / Entfernen
        public static string Add(Target t, platformScript p)
        {
            string b = Blocked(t); if (b != null) return b;
            var l = t.Extras;
            if (l.Count >= Max) return Loc.T($"Alle {Max} Zusatzplätze sind belegt.", $"All {Max} extra slots are taken.");
            if (l.Contains(p.myID)) return Loc.T("Die Plattform ist schon dabei.", "The platform is already included.");
            string w = Why(t, p); if (w != null) return p.GetName() + ": " + w;
            if (t.Game == null) { l.Add(p.myID); return null; }

            int cost = Cost(p);
            if (!G.CanSpend(cost)) return Loc.T("Nicht genug Geld für das Devkit-Entgelt (", "Not enough money for the devkit fee (") + G.Money0(cost) + ").";
            float before = Factor(t.Game);
            G.PayGame(cost, 10, "platform.extra");
            t.Game.costs_entwicklung += cost;
            l.Add(p.myID);
            ScaleWork(t.Game, Complex(p) / before);
            return null;
        }

        public static void Remove(Target t, int platformId)
        {
            var l = t.Extras;
            if (!l.Contains(platformId)) return;
            if (t.Game == null) { l.Remove(platformId); return; }
            float before = Factor(t.Game);
            l.Remove(platformId);
            ScaleWork(t.Game, -Complex(P(platformId)) / before);
            if (l.Count == 0) D?.Remove(t.Game.myID);
        }

        static float Factor(gameScript g) { try { float f = g.CalcPlatformComplex(1f); return f > 0.01f ? f : 1f; } catch { return 1f; } }

        /// <summary>Restaufwand anpassen: Kommende Features rechnet das Spiel ohnehin mit dem neuen Faktor, hier werden die Zähler nachgezogen.</summary>
        static void ScaleWork(gameScript g, float rel)
        {
            if (!g || !g.inDevelopment || g.devPoints_Gesamt <= 0f || Math.Abs(rel) < 1e-4f) return;
            float dTot = g.devPoints_Gesamt * rel, dCur = Math.Max(0f, g.devPoints) * rel;
            g.devPoints = Math.Max(1f, g.devPoints + dCur);
            g.devPointsStart = Math.Max(g.devPoints, g.devPointsStart + dCur);
            g.devPoints_Gesamt = Math.Max(g.devPoints, g.devPoints_Gesamt + dTot);
            g.devPointsStart_Gesamt = Math.Max(g.devPoints_Gesamt, g.devPointsStart_Gesamt + dTot);
        }

        // ================================================================== Neues Spiel: Auswahl beim Start übernehmen
        static List<int> _startList; static gameScript _created;

        public static void MenuOpened() { Pending.Clear(); }

        public static void BeginStart(Menu_DevGame m)
        {
            _startList = null; _created = null;
            if (!On || Pending.Count == 0) return;
            var t = FromMenu(m);
            _startList = Blocked(t) != null ? new List<int>() : Pending.Where(id => Why(t, P(id)) == null).Distinct().Take(Max).ToList();
        }

        public static void Created(gameScript g)
        {
            if (_startList == null || !g || _created) return;
            _created = g;
            if (_startList.Count == 0) return;
            var l = ListFor(g.myID); l.Clear(); l.AddRange(_startList);
        }

        public static void EndStart()
        {
            try
            {
                if (_created && _startList != null)
                {
                    long cost = _startList.Sum(id => (long)Cost(P(id)));
                    if (cost > 0) { G.PayGame(cost, 10, "platform.extra"); _created.costs_entwicklung += cost; }
                    int dropped = Pending.Distinct().Count() - _startList.Count;
                    Plugin.Log.LogInfo($"Plattformen 5–16: {_startList.Count} Zusatzplattform(en) für {_created.GetNameWithTag()} ({G.Money0(cost)})" + (dropped > 0 ? $", {dropped} unpassende verworfen" : ""));
                    if (dropped > 0)
                        try { G.Gui.MessageBox(Loc.T($"{dropped} vorgemerkte Zusatzplattform(en) passten nicht mehr zum Spiel (Plattformtyp, Features oder schon auf Platz 1–4) und wurden nicht übernommen.",
                                                     $"{dropped} reserved extra platform(s) no longer fit the game (platform type, features or already in slot 1–4) and were not added."), false); } catch { }
                    Pending.Clear();
                }
            }
            catch (Exception e) { Plugin.Err("ExtraPlatforms.Start", e); }
            finally { _startList = null; _created = null; }
        }

        // ================================================================== Verkäufe
        /// <summary>Obergrenze des Verkaufsfaktors aller Zusatzplätze zusammen (seit 1.11: 3,0 statt 2,0 bei bis zu 16 Plattformen).</summary>
        public const double MaxSalesFactor = 3.0;

        /// <summary>Verhältnis (Plätze 1–16) zu (Plätze 1–4) nach der Verkaufsformel des Spiels.</summary>
        public static double SalesFactor(gameScript g, List<int> extras)
        {
            if (!g || g.arcade || extras == null || extras.Count == 0) return 1.0;
            float b = g.exklusiv ? 25f : 10f, x = 0f;
            foreach (int id in g.gamePlatform)
            {
                var p = id >= 0 ? P(id) : null;
                if (p) b += p.GetMarktanteil() * G.Genres.GetFloatPlatformSells(g.maingenre, p.typ);
            }
            foreach (int id in extras)
            {
                var p = P(id);
                if (p) x += p.GetMarktanteil() * G.Genres.GetFloatPlatformSells(g.maingenre, p.typ);
            }
            if (b <= 0.01f) return 1.0;
            return Math.Min(MaxSalesFactor, (b + x) / b);
        }

        public static void ContributeDemand()
        {
            if (!On) return;
            var d = D; if (d == null || d.Count == 0) return;
            foreach (var kv in d)
            {
                if (kv.Value == null || kv.Value.Count == 0) continue;
                var g = G.Game(kv.Key); if (!g || !g.isOnMarket) continue;
                double f = SalesFactor(g, kv.Value);
                if (f > 1.002) Macro.Mul(g.myID, f, Loc.T("Plattformen 5–16", "Platforms 5–16"));
            }
        }

        public static string Names(gameScript g)
        {
            var l = g ? Of(g.myID) : Empty;
            return string.Join(", ", l.Select(P).Where(p => p).Select(p => p.GetName()));
        }

        // ================================================================== Tausch während der Entwicklung
        /// <summary>Postfix von <c>Menu_Dev_ChangePlatform.Update</c>: belegte Plätze bleiben austauschbar.</summary>
        public static void UnlockSlots(Menu_Dev_ChangePlatform m)
        {
            if (!On || !m || !m.gS_ || m.uiObjects == null) return;
            var g = m.gS_;
            if (g.retro || g.exklusiv || g.arcade || g.gamePlatform == null) return;
            for (int i = 0; i < g.gamePlatform.Length && i < 4; i++)
            {
                if (g.gamePlatform[i] == -1) continue;
                var go = m.uiObjects[21 + i]; if (!go) continue;
                var b = go.GetComponent<Button>(); if (b && !b.interactable) b.interactable = true;
            }
        }

        /// <summary>Prefix von <c>Menu_Dev_ChangePlatform.BUTTON_Ok</c>: Mindestens eine Plattform muss bleiben.</summary>
        public static bool OkAllowed(Menu_Dev_ChangePlatform m)
        {
            if (!On || !m || m.g_GamePlatform == null) return true;
            if (m.g_GamePlatform.Any(id => id != -1)) return true;
            try { G.Gui.MessageBox(Loc.T("Ein Spiel braucht mindestens eine Plattform auf den Plätzen 1–4.", "A game needs at least one platform in slots 1–4."), false); } catch { }
            return false;
        }

        /// <summary>Postfix von <c>BUTTON_Ok</c>: Lücken schließen, damit Platz 1 (Hauptplattform) belegt ist.</summary>
        public static void AfterOk(Menu_Dev_ChangePlatform m)
        {
            if (!On || !m || !m.gS_) return;
            var g = m.gS_; var a = g.gamePlatform;
            if (a == null || a.Length == 0) return;
            if (a[0] == -1)
            {
                var keep = a.Where(id => id != -1).ToList();
                if (keep.Count == 0) return;
                for (int i = 0; i < a.Length; i++) a[i] = i < keep.Count ? keep[i] : -1;
            }
            try
            {
                g.FindMyPlatforms();
                if (g.gamePlatformScript != null) for (int i = 0; i < a.Length && i < g.gamePlatformScript.Length; i++) if (a[i] == -1) g.gamePlatformScript[i] = null;
            }
            catch { }
            // Zusatzplattformen, die jetzt auf Platz 1–4 stehen, nicht doppelt zählen (der Aufwand zählt dort weiter)
            var l = Of(g.myID);
            if (l.Count > 0) l.RemoveAll(id => a.Contains(id));
        }
    }
}
