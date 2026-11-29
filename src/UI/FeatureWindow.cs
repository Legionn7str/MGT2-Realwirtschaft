using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Features des Mods: vor dem Spielstart wählbar (Menü „Neues Spiel“), im Spielstand nur zur Ansicht.</summary>
    public class FeatureWindow : ModWindow
    {
        protected override string Title => Loc.T("Realwirtschaft: Features", "Realwirtschaft: features");
        protected override string IconName => "iconOptions";
        protected override Vector2 Size => new Vector2(1100, 780);
        public override bool PausesGame => false;
        static bool Edit => Feat.PendingActive;
        string _search = "";
        int _genre = -1, _decade = 0;
        bool _onlyMine;

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Systeme", "Systems"), Loc.T("Marken reservieren", "Reserve brands") });
            if (Tab == 1) { BrandsTab(body); return; }
            UiKit.Para(body, Edit
                ? Loc.T("Wähle vor dem Start, welche Systeme in diesem Spiel laufen. Mit dem neuen Spielstand werden sie festgeschrieben und lassen sich danach nicht mehr ändern – so passen alle Daten zusammen. Die Vorgaben kommen aus der Config.",
                        "Choose before starting which systems run in this game. They are locked in with the new save and can't be changed later – so all data stays consistent. Defaults come from the config.")
                : Loc.T("Diese Einstellungen sind in diesem Spielstand festgeschrieben. Für ein neues Spiel wählst du sie im Menü „Neues Spiel“ über den Knopf „Realwirtschaft-Features“.",
                        "These settings are locked in this save. For a new game choose them in the \"New game\" menu via the \"Realwirtschaft features\" button."), 13);
            if (Edit)
            {
                var top = UiKit.HBox(body, 32, 8);
                UiKit.Button(top, Loc.T("Alle Systeme an", "All systems on"), () => { foreach (var o in Feat.Bools.Where(x => x.Section != "Sandbox")) Feat.PendingB[o.Key] = true; Rebuild(); }, 180, 30);
                UiKit.Button(top, Loc.T("Alle Systeme aus", "All systems off"), () => { foreach (var o in Feat.Bools) Feat.PendingB[o.Key] = false; Rebuild(); }, 180, 30);
                UiKit.Button(top, Loc.T("Vorgaben der Config", "Config defaults"), () => { Feat.CancelPending(); Feat.BeginPending(); Rebuild(); }, 200, 30);
                UiKit.Label(top, Tbl.Gray(Loc.T($"{Feat.Bools.Count(o => Feat.PendingB.TryGetValue(o.Key, out var v) && v)} von {Feat.Bools.Count} Systemen an", $"{Feat.Bools.Count(o => Feat.PendingB.TryGetValue(o.Key, out var v) && v)} of {Feat.Bools.Count} systems on")), 13);
            }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 520, 0);
            var right = UiKit.ScrollCol(cols);
            for (int gi = 0; gi < Feat.Groups.Length; gi++)
            {
                var g = Feat.Groups[gi];
                var col = gi < 2 ? left : right;
                UiKit.Header(col, Loc.De ? g[0] : g[1], g[0] == "Realismus" ? "iconOptions" : g[0] == "Sandbox" ? "iconInfo" : "iconNewAufgaben");
                for (int i = 2; i < g.Length; i++)
                {
                    string key = g[i];
                    var b = Feat.BoolByKey(key);
                    if (b != null) { BoolRow(col, b); continue; }
                    var f = Feat.FloatByKey(key);
                    if (f != null) FloatRow(col, f);
                }
                UiKit.Space(col, -1, 6);
            }
        }

        // ================================================================== Marken
        static readonly int[] DecFrom = { 0, 0, 1985, 1995, 2005, 2015 }, DecTo = { 9999, 1984, 1994, 2004, 2014, 9999 };

        void BrandsTab(RectTransform body)
        {
            var all = Brands.All;
            var res = Brands.Reserved;
            UiKit.Para(body, Edit
                ? Loc.T("Wähle deine Lieblingsmarken. NPC-Firmen entwickeln sie in diesem Spiel nie – die Namen bleiben für dich frei, sobald ihre Zeit kommt (ein Hinweis erscheint im ursprünglichen Startjahr). Du entwickelst sie einfach als neues Spiel unter diesem Namen. Reservieren geht nur jetzt vor dem Start, freigeben später jederzeit.",
                        "Pick your favourite brands. NPC companies will never develop them in this game – the names stay free for you once their time comes (you get a hint in the original launch year). Just develop them as a new game under that name. Reserving is only possible now before the start; releasing works any time.")
                : Loc.T("Deine reservierten Marken. NPC-Firmen entwickeln sie nicht. Neue Reservierungen sind nur beim Spielstart möglich; freigeben kannst du jederzeit.", "Your reserved brands. NPC companies don't develop them. New reservations are only possible at game start; you can release them any time."), 13);
            if (all.Count == 0) { UiKit.Label(body, Tbl.Red(Loc.T("Keine Markenliste gefunden (NpcIPs.txt).", "No brand list found (NpcIPs.txt).")), 13); return; }
            var top = UiKit.HBox(body, 32, 8);
            UiKit.Label(top, Loc.T("Suche", "Search"), 13, 50);
            UiKit.Input(top, _search, v => { _search = v ?? ""; Rebuild(); }, 200, 28, Loc.T("Name …", "Name …"));
            var genres = all.Select(e => e.Genre).Where(x => x >= 0).Distinct().OrderBy(Esports.GenreName).ToList();
            var gOpts = new List<string> { Loc.T("Alle Genres", "All genres") }; gOpts.AddRange(genres.Select(Esports.GenreName));
            UiKit.Dropdown(top, gOpts, _genre < 0 ? 0 : genres.IndexOf(_genre) + 1, v => { _genre = v == 0 ? -1 : genres[v - 1]; Rebuild(); }, 190, 28);
            UiKit.Dropdown(top, new[] { Loc.T("Alle Jahre", "All years"), Loc.T("bis 1984", "until 1984"), "1985–1994", "1995–2004", "2005–2014", Loc.T("ab 2015", "from 2015") }, _decade, v => { _decade = v; Rebuild(); }, 140, 28);
            UiKit.Toggle(top, Loc.T("nur reservierte", "reserved only"), _onlyMine, on => { _onlyMine = on; Rebuild(); }, 150, 24);
            Text count = UiKit.Label(top, "", 12, -1);
            void UpdateCount() { if (count) count.text = Tbl.Gray(Loc.T($"{Brands.Reserved.Count} reserviert", $"{Brands.Reserved.Count} reserved")); }
            UpdateCount();
            if (Edit && res.Count > 0)
                UiKit.Button(body, Loc.T("Alle Reservierungen aufheben", "Clear all reservations"), () => { Feat.PendingIps.Clear(); Rebuild(); }, 240, 26);

            var list = all.Where(e => (_genre < 0 || e.Genre == _genre || e.SubGenre == _genre) && e.Year >= DecFrom[_decade] && e.Year <= DecTo[_decade]
                                      && (_search.Length == 0 || e.Name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)
                                      && (!_onlyMine && Edit || res.Contains(e.Name))).ToList();
            Tbl.Head(body, Loc.T("Marke", "Brand"), 300, Loc.T("Jahr", "Year"), 50, Loc.T("Genre", "Genre"), 170, Loc.T("Ursprünglich von", "Originally by"), 200, Loc.T("Status", "Status"), 200);
            UiKit.Scroll(body, out var c, 2);
            const int Max = 120;
            foreach (var e in list.Take(Max))
            {
                var ee = e;
                var row = UiKit.HBox(c, 26, 6);
                bool on = res.Contains(e.Name);
                if (Edit)
                {
                    UiKit.Toggle(row, e.Name, on, v => { if (v) Feat.PendingIps.Add(ee.Name); else Feat.PendingIps.Remove(ee.Name); UpdateCount(); }, 300, 24);
                }
                else Tbl.Cell(row, "<b>" + e.Name + "</b>", 300);
                Tbl.Cell(row, e.Year.ToString(), 50, true);
                Tbl.Cell(row, Esports.GenreName(e.Genre) + (e.SubGenre >= 0 ? Tbl.Gray(" / " + Esports.GenreName(e.SubGenre)) : ""), 170);
                Tbl.Cell(row, Brands.PubName(e.Pub), 200);
                if (!Edit)
                {
                    var mine = Brands.MyGameFor(e.Name);
                    Tbl.Cell(row, mine ? Tbl.Green(Loc.T("umgesetzt: ", "made: ") + mine.GetNameSimple()) : e.Year <= G.Year ? Loc.T("frei für dich", "free for you") : Tbl.Gray(Loc.T($"ab {e.Year}", $"from {e.Year}")), 150);
                    UiKit.Button(row, Loc.T("Freigeben", "Release"), () => Result(Brands.Release(ee.Name)), 90, 22, Loc.T("Reservierung aufgeben: Andere Firmen dürfen die Marke danach entwickeln. Lässt sich nicht rückgängig machen.", "Give up the reservation: other companies may develop the brand afterwards. Can't be undone."));
                }
            }
            if (list.Count > Max) UiKit.Label(c, Tbl.Gray(Loc.T($"… und {list.Count - Max} weitere – Suche oder Filter eingrenzen.", $"… and {list.Count - Max} more – narrow the search or filters.")), 12, -1);
            if (list.Count == 0) UiKit.Label(c, Tbl.Gray(Edit ? Loc.T("Keine Marke passt zu den Filtern.", "No brand matches the filters.") : Loc.T("Keine reservierten Marken in diesem Spielstand.", "No reserved brands in this save.")), 12, -1);
        }

        void BoolRow(Transform col, BOpt o)
        {
            bool val = Edit ? (Feat.PendingB.TryGetValue(o.Key, out var v) ? v : o.Default) : o.Value;
            var row = UiKit.HBox(col, 26, 6);
            var t = UiKit.Toggle(row, Feat.Name(o.Key), val, on => { if (Edit) Feat.PendingB[o.Key] = on; }, 440, 24);
            t.interactable = Edit;
            UiKit.Tooltip(t.gameObject, o.Desc);
            if (!Edit) UiKit.Label(row, val ? Tbl.Green(Loc.T("an", "on")) : Tbl.Gray(Loc.T("aus", "off")), 12, 50);
        }

        void FloatRow(Transform col, FOpt o)
        {
            float val = Edit ? (Feat.PendingF.TryGetValue(o.Key, out var v) ? v : o.Default) : o.Value;
            var row = UiKit.HBox(col, 28, 6);
            UiKit.Label(row, Feat.Name(o.Key), 13, 240);
            if (Edit)
            {
                Text lbl = null;
                var s = UiKit.Slider(row, o.Min, o.Max, val, false, x => { float r = (float)Math.Round(x * 20) / 20f; Feat.PendingF[o.Key] = r; if (lbl) lbl.text = r.ToString("0.00", Loc.Culture); }, 180);
                UiKit.Tooltip(s.gameObject, o.Desc);
                lbl = UiKit.Label(row, val.ToString("0.00", Loc.Culture), 13, 60);
            }
            else UiKit.Label(row, val.ToString("0.00", Loc.Culture), 13, 60);
        }
    }
}
