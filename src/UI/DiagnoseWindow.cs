using System;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Mod-Diagnose (seit 1.10): Version, Patch-Bilanz, Warnungen und Fehler der Mod in dieser Sitzung,
    /// abgeschaltete Systeme dieses Spielstands und Kennzahlen der Mod-Daten. Mit Knopf zum Kopieren
    /// für Fehlerberichte.
    /// </summary>
    public class DiagnoseWindow : ModWindow
    {
        protected override string Title => Loc.T("Mod-Diagnose", "Mod diagnostics");
        protected override string IconName => "iconOptions";
        protected override Vector2 Size => new Vector2(1060, 760);
        public override bool PausesGame => false;

        protected override void Build(RectTransform body)
        {
            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, $"<b>Realwirtschaft {Plugin.VERSION}</b>", 16, -1);
            UiKit.Button(top, Loc.T("Bericht kopieren", "Copy report"), () =>
            {
                try { GUIUtility.systemCopyBuffer = Report(); Notify(Loc.T("Bericht in die Zwischenablage kopiert.", "Report copied to the clipboard."), true); }
                catch (Exception e) { Plugin.Err("Diagnose.Copy", e); }
            }, 200, 32, Loc.T("Kopiert alles auf dieser Seite als Text – zum Einfügen in einen Fehlerbericht.", "Copies everything on this page as text – to paste into a bug report."));
            UiKit.Button(top, Loc.T("Liste leeren", "Clear list"), () => { Plugin.Problems.Clear(); Rebuild(); }, 150, 32);

            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Status", "Status"), "iconInfo");
            foreach (var l in StatusLines()) UiKit.KV(c, l[0], l[1], 330);

            UiKit.Header(c, Loc.T("Abgeschaltete Systeme in diesem Spielstand", "Systems switched off in this save"), "iconOptions");
            var off = OffSystems();
            UiKit.Label(c, off.Length == 0 ? Tbl.Gray(Loc.T("keine – alle Systeme an", "none – all systems on")) : string.Join(", ", off), 13);
            UiKit.Button(c, Loc.T("Features dieses Spielstands", "Features of this save"), () => Nav.Open("w:Features"), 280, 28);

            UiKit.Header(c, Loc.T($"Warnungen und Fehler dieser Sitzung ({Plugin.ProblemCount})", $"Warnings and errors this session ({Plugin.ProblemCount})"), "iconAchtung");
            if (Plugin.Problems.Count == 0) UiKit.NoEntry(c, Loc.T("Keine – alles in Ordnung.", "None – all good."));
            foreach (var p in Enumerable.Reverse(Plugin.Problems)) UiKit.Para(c, p.Contains("Fehler:") ? Tbl.Red(p) : "<color=#A46000>" + p + "</color>", 12);
            UiKit.Para(c, Tbl.Gray(Loc.T("Das vollständige Protokoll steht in BepInEx/LogOutput.log im Spielordner.", "The full log is in BepInEx/LogOutput.log in the game folder.")), 12);
        }

        static string[][] StatusLines()
        {
            var l = new System.Collections.Generic.List<string[]>();
            l.Add(new[] { Loc.T("Patches", "Patches"), Plugin.PatchesFailed == 0 ? $"{Plugin.PatchesOk} " + Loc.T("aktiv", "active") : Tbl.Red($"{Plugin.PatchesOk} " + Loc.T("aktiv", "active") + $", {Plugin.PatchesFailed} " + Loc.T("fehlgeschlagen", "failed")) });
            var S = State.S;
            l.Add(new[] { Loc.T("Mod-Daten", "Mod data"), S == null ? Tbl.Red(Loc.T("nicht geladen", "not loaded")) : Loc.T($"Slot {State.Slot}, angelegt {G.DateOf(S.CreatedWeek)}", $"slot {State.Slot}, created {G.DateOf(S.CreatedWeek)}") });
            try { l.Add(new[] { Loc.T("Spieldatum", "Game date"), $"{Reports.MonthName(G.Month)} {G.Year}, " + Loc.T($"Woche {G.Week}", $"week {G.Week}") }); } catch { }
            if (S != null)
            {
                l.Add(new[] { Loc.T("Firmen / CEOs", "Companies / CEOs"), $"{S.Companies.Count} / {S.Ceos.Count}" });
                l.Add(new[] { Loc.T("Katalogspiele", "Catalogue games"), S.Catalog.Count.ToString("N0") });
                try { l.Add(new[] { Loc.T("Entwicklerteams", "Development teams"), $"{S.X.Teams.Teams.Count} ({S.X.Teams.RoomTeam.Count} " + Loc.T("Räume", "rooms") + ")" }); } catch { }
                try { l.Add(new[] { Loc.T("Offene Entscheidungen", "Open decisions"), S.Decisions.Count.ToString() }); } catch { }
                try { l.Add(new[] { Loc.T("Firmenwert / Umsatz (12 M.)", "Company value / revenue (12 m)"), $"{G.MoneyShort(Market.PlayerValuation())} / {G.MoneyShort(Market.PlayerRevenueTTM())}" }); } catch { }
                try { int b = G.MonthsToBankruptcy; if (b >= 0) l.Add(new[] { Loc.T("Konto im Minus", "Account overdrawn"), Tbl.Red(Loc.T($"Pleite in {b} Monat(en)", $"bankrupt in {b} month(s)")) }); } catch { }
            }
            l.Add(new[] { Loc.T("Sprache", "Language"), Loc.De ? "Deutsch" : "English" });
            return l.ToArray();
        }

        static string[] OffSystems()
        {
            try
            {
                var s = State.S; if (s == null || s.FeatB == null) return new string[0];
                return s.FeatB.Where(kv => !kv.Value).Select(kv => kv.Key).OrderBy(x => x).ToArray();
            }
            catch { return new string[0]; }
        }

        static string Strip(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<.*?>", "");

        /// <summary>Alles als reiner Text für die Zwischenablage.</summary>
        public static string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Realwirtschaft {Plugin.VERSION} – Diagnose");
            foreach (var l in StatusLines()) sb.AppendLine(Strip(l[0]) + ": " + Strip(l[1]));
            var off = OffSystems();
            sb.AppendLine("Abgeschaltet: " + (off.Length == 0 ? "keine" : string.Join(", ", off)));
            sb.AppendLine($"Warnungen/Fehler ({Plugin.ProblemCount}):");
            foreach (var p in Plugin.Problems) sb.AppendLine("  " + p);
            return sb.ToString();
        }
    }
}
