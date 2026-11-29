using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft
{
    /// <summary>
    /// Sandbox-Wissen (seit 1.7.1): Beim Spielstart wählbar. Zeigt alle Kombinationen und Idealwerte, die das Spiel sonst erst
    /// nach Spielberichten verrät – passende Themen, Zielgruppen und Subgenres, ideale Designschwerpunkte und Ausrichtung sowie
    /// die idealen Arbeitsprioritäten (Gameplay/Grafik/Sound/Technik). Anders als der Sandbox-Modus des Spiels ohne Geld- oder
    /// Personalvorteile.
    /// </summary>
    public static class SandboxKnow
    {
        public static bool On { get { try { return Cfg.SandboxKnowledge.Value && G.M && !G.M.multiplayer; } catch { return false; } } }

        static readonly Color Fit = new Color(0.10f, 0.50f, 0.10f), NoFit = new Color(0.70f, 0.05f, 0.05f);

        // ------------------------------------------------------------ Arbeitsprioritäten
        /// <summary>Genre-Anteile von Gameplay, Grafik, Sound, Technik in Prozent (so gewichtet das Spiel die Wertung).</summary>
        public static double[] Shares(int genre)
        {
            var g = G.Genres;
            if (g == null || genre < 0 || g.genres_GAMEPLAY == null || genre >= g.genres_GAMEPLAY.Length) return null;
            return new double[] { g.genres_GAMEPLAY[genre], g.genres_GRAPHIC[genre], g.genres_SOUND[genre], g.genres_CONTROL[genre] };
        }

        /// <summary>Ideale Reglerstellung (Schritte zu 5 %, Summe genau 100 %).</summary>
        public static int[] IdealAp(int genre)
        {
            var p = Shares(genre); if (p == null) return null;
            double sum = p.Sum(); if (sum <= 0) return null;
            var u = new int[4]; var rem = new double[4]; int tot = 0;
            for (int i = 0; i < 4; i++) { double x = p[i] / sum * 20; u[i] = (int)Math.Floor(x); rem[i] = x - u[i]; tot += u[i]; }
            foreach (int i in Enumerable.Range(0, 4).OrderByDescending(i => rem[i])) { if (tot >= 20) break; u[i]++; tot++; }
            return u;
        }

        static string Tag(Text t, string s, bool ok) => t != null && t.supportRichText ? $" <color={(ok ? "#1E7B1E" : "#B05A00")}>[{s}]</color>" : $" [{s}]";

        /// <summary>Hängt an die Prozentanzeigen der vier Regler den Idealwert an.</summary>
        public static void ApLabels(GameObject[] ui, int first, int genre, int[] cur)
        {
            if (!On || ui == null || genre < 0 || ui.Length < first + 4) return;
            var ideal = IdealAp(genre); if (ideal == null) return;
            for (int k = 0; k < 4; k++)
            {
                var go = ui[first + k]; if (!go) continue;
                var t = go.GetComponent<Text>(); if (!t) continue;
                t.text = cur[k] * 5 + "%" + Tag(t, ideal[k] * 5 + "%", cur[k] == ideal[k]);
            }
        }

        public static void DevGame(Menu_DevGame m)
        {
            if (!On || !m) return;
            ApLabels(m.uiObjects, 101, m.g_GameMainGenre, new[] { m.g_GameAP_Gameplay, m.g_GameAP_Grafik, m.g_GameAP_Sound, m.g_GameAP_Technik });
            SubGenreLabel(m);
        }

        static readonly Dictionary<int, Color> _orig = new Dictionary<int, Color>();

        /// <summary>Subgenre im Entwicklungsmenü grün (passt) oder rot (passt nicht).</summary>
        static void SubGenreLabel(Menu_DevGame m)
        {
            if (m.uiObjects == null || m.uiObjects.Length < 7 || !m.uiObjects[6]) return;
            var t = m.uiObjects[6].GetComponent<Text>(); if (!t) return;
            int id = t.GetInstanceID();
            if (!_orig.ContainsKey(id)) _orig[id] = t.color;
            int main = m.g_GameMainGenre, sub = m.g_GameSubGenre;
            if (main < 0 || sub < 0) { t.color = _orig[id]; return; }
            t.color = Combo(main, sub) ? Fit : NoFit;
        }

        /// <summary>Regler auf die idealen Arbeitsprioritäten setzen (Knopf „Automatisch“ im Konzept).</summary>
        public static void AutoAp(Menu_DevGame m)
        {
            if (!On || !m) return;
            var ideal = IdealAp(m.g_GameMainGenre); if (ideal == null) return;
            for (int k = 0; k < 4; k++)
            {
                var go = m.uiObjects[97 + k]; if (!go) continue;
                var s = go.GetComponent<Slider>(); if (!s) continue;
                s.value = Mathf.Clamp(ideal[k], s.minValue, s.maxValue);
            }
            m.SetAP_Gameplay(); m.SetAP_Grafik(); m.SetAP_Sound(); m.SetAP_Technik();
            DevGame(m);
        }

        // ------------------------------------------------------------ Kombinationen
        public static bool Combo(int main, int sub) { try { return G.Genres.IsGenreCombination(main, sub); } catch { return false; } }
        public static bool ThemeFits(int theme, int genre) { try { return G.Themes.IsThemesFitWithGenre(theme, genre); } catch { return false; } }
        public static bool TargetFits(int genre, int group) { try { return G.Genres.IsTargetGroup(genre, group); } catch { return false; } }

        /// <summary>Genre-Liste im Entwicklungsmenü: Einträge grün oder rot einfärben (wie die Themenliste).</summary>
        public static void GenreItem(Item_DevGame_Genre it)
        {
            if (!On || !it || !it.guiMain_) return;
            var menu = it.guiMain_.uiObjects[56] ? it.guiMain_.uiObjects[56].GetComponent<Menu_DevGame>() : null;
            if (!menu) return;
            bool? fit = null;
            if (it.genreArt == 1 && menu.g_GameMainGenre >= 0 && menu.g_GameMainGenre != it.myID) fit = Combo(menu.g_GameMainGenre, it.myID);
            else if (it.genreArt == 0 && menu.g_GameSubGenre >= 0 && menu.g_GameSubGenre != it.myID) fit = Combo(it.myID, menu.g_GameSubGenre);
            if (fit == null) return;
            var img = it.GetComponent<Image>();
            try { if (img && it.guiMain_.colors != null && it.guiMain_.colors.Length > 8) img.color = it.guiMain_.colors[fit.Value ? 7 : 8]; } catch { }
            if (it.tooltip_ != null)
                it.tooltip_.c += "\n\n" + (fit.Value ? "<color=green>" + Loc.T("Passt als Kombination", "Fits as a combination") + "</color>" : "<color=red>" + Loc.T("Passt nicht als Kombination", "Doesn't fit as a combination") + "</color>");
        }

        // Thema und Zielgruppe: Das Spiel kennt dafür Sandbox-Schalter; sie werden nur für die Dauer der Prüfung gesetzt.
        public static bool[] Force()
        {
            if (!On) return null;
            var m = G.M;
            var st = new[] { m.settings_sandbox, m.sandbox_fitTopicToGenre };
            m.settings_sandbox = true; m.sandbox_fitTopicToGenre = true;
            return st;
        }

        public static void Restore(bool[] st)
        {
            if (st == null || !G.M) return;
            G.M.settings_sandbox = st[0]; G.M.sandbox_fitTopicToGenre = st[1];
        }

        // ------------------------------------------------------------ Mitarbeiter mit Skill 100 (seit 1.7.2)
        public static bool Skill100 { get { try { return Cfg.SandboxSkill100.Value && G.M && !G.M.multiplayer; } catch { return false; } } }

        /// <summary>Alle Fähigkeiten eines frisch eingestellten Mitarbeiters auf 100 setzen.</summary>
        public static void MaxSkills(characterScript c)
        {
            if (!Skill100 || !c) return;
            try { if (c.perks != null && c.perks.Length > 0 && c.perks[0]) return; } catch { }
            c.s_gamedesign = 100f; c.s_programmieren = 100f; c.s_grafik = 100f; c.s_sound = 100f;
            c.s_pr = 100f; c.s_gametests = 100f; c.s_technik = 100f; c.s_forschen = 100f;
            c.gehalt = 0;   // Gehalt wird vom Spiel beim nächsten Abruf aus den Fähigkeiten berechnet
        }

        public static bool[] ForceSkill()
        {
            if (!Skill100) return null;
            var m = G.M;
            var st = new[] { m.settings_sandbox, m.sandbox_mitarbeiterSkill100 };
            m.settings_sandbox = true; m.sandbox_mitarbeiterSkill100 = true;
            return st;
        }

        public static void RestoreSkill(bool[] st)
        {
            if (st == null || !G.M) return;
            G.M.settings_sandbox = st[0]; G.M.sandbox_mitarbeiterSkill100 = st[1];
        }

        // ------------------------------------------------------------ Namen
        static readonly string[] FocusDe = { "Spiellänge", "Spieltiefe", "Einsteigerfreundlichkeit", "Innovation", "Story", "Charakterdesign", "Leveldesign", "Missionsdesign" };
        static readonly string[] FocusEn = { "Game length", "Game depth", "Beginner-friendliness", "Innovation", "Story", "Character design", "Level design", "Mission design" };
        static readonly string[] AlignDe = { "Casual / Core-Gamer", "Gewalt", "Schwierigkeit" };
        static readonly string[] AlignEn = { "Casual / core gamer", "Violence", "Difficulty" };

        static string SetTextOf(Transform t)
        {
            try
            {
                if (!t) return null;
                var st = t.GetComponent<setText>();
                if (st != null && st.textID >= 0) { string s = G.Txt.GetText(st.textID); if (!string.IsNullOrEmpty(s)) return s; }
                var tx = t.GetComponent<Text>(); return tx && !string.IsNullOrEmpty(tx.text) ? tx.text : null;
            }
            catch { return null; }
        }

        static Menu_DevGame DevMenu() { try { return G.Gui.uiObjects[56].GetComponent<Menu_DevGame>(); } catch { return null; } }

        public static string FocusName(int i)
        {
            var m = DevMenu();
            if (m && m.uiDesignschwerpunkte != null && i < m.uiDesignschwerpunkte.Length && m.uiDesignschwerpunkte[i])
            {
                string s = SetTextOf(m.uiDesignschwerpunkte[i].transform.GetChild(0));
                if (!string.IsNullOrEmpty(s)) return s;
            }
            return Loc.De ? FocusDe[i] : FocusEn[i];
        }

        public static string AlignName(int i)
        {
            var m = DevMenu();
            if (m && m.uiDesignausrichtung != null && i < m.uiDesignausrichtung.Length && m.uiDesignausrichtung[i])
            {
                var tr = m.uiDesignausrichtung[i].transform;
                string a = SetTextOf(tr.GetChild(0)), b = tr.childCount > 3 ? SetTextOf(tr.GetChild(3)) : null;
                if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b)) return a + " / " + b;
                if (!string.IsNullOrEmpty(a)) return a;
            }
            return Loc.De ? AlignDe[i] : AlignEn[i];
        }

        public static string TargetName(int z) { try { string s = G.Txt.GetText(337 + z); if (!string.IsNullOrEmpty(s)) return s; } catch { } return "#" + z; }
        public static string ThemeName(int t) { try { return G.Txt.GetThemes(t); } catch { return "#" + t; } }
        public static int GenreCount { get { try { return G.Genres.genres_LEVEL.Length; } catch { return 0; } } }
        public static int ThemeCount { get { try { return G.Themes.themes_LEVEL.Length; } catch { return 0; } } }
    }
}
