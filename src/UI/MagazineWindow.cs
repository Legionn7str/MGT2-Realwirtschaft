using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Spielemagazine (seit 1.14): Pressespiegel, Neuerscheinungen & Bestenliste, Magazine & Testseiten, Vorschauen & Titelstorys.</summary>
    public class MagazineWindow : ModWindow
    {
        protected override string Title => Loc.T("Spielemagazine", "Game magazines");
        protected override string IconName => "iconMesse";
        protected override Vector2 Size => new Vector2(1240, 820);

        int _sel = -1, _range;
        readonly Dictionary<int, int> _pick = new Dictionary<int, int>();

        public void ShowGame(int gameId) { _sel = gameId; SetTab(0); Open(); }

        static Color ScoreColor(double v) => v >= 75 ? new Color(0.25f, 0.65f, 0.25f) : v >= 50 ? new Color(0.95f, 0.75f, 0.15f) : new Color(0.85f, 0.25f, 0.2f);
        static string ScoreHex(double v) => v >= 75 ? "#1E7B1E" : v >= 50 ? "#A46000" : "#A40000";
        static string Colored(double v, string t) => $"<color={ScoreHex(v)}>{t}</color>";

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Pressespiegel", "Press reviews"), Loc.T("Neuerscheinungen & Bestenliste", "New releases & charts"), Loc.T("Magazine & Testseiten", "Magazines & review sites"), Loc.T("Vorschauen & Titelstorys", "Previews & cover stories") });
            if (!State.Active || Magazines.S == null) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen.", "No save loaded.")); return; }
            if (!Magazines.On) { UiKit.NoEntry(body, Loc.T("Die Spielemagazine sind für diesen Spielstand ausgeschaltet (Features).", "Game magazines are switched off for this save (features).")); return; }
            switch (Tab)
            {
                case 0: Review(body); break;
                case 1: Releases(body); break;
                case 2: Mags(body); break;
                default: Previews(body); break;
            }
        }

        // ================================================================== Pressespiegel
        void Review(RectTransform body)
        {
            var mine = G.AllGames.Where(g => Magazines.IsMine(g) && !g.inDevelopment && g.reviewTotal > 0 && !g.typ_bundle && !g.typ_bundleAddon)
                                 .OrderByDescending(g => g.date_year * 12 + g.date_month).ToList();
            var sel = _sel >= 0 ? G.Game(_sel) : null;
            if (!sel && mine.Count > 0) sel = mine[0];
            var list = new List<gameScript>(mine);
            if (sel && !list.Contains(sel)) list.Insert(0, sel);
            if (!sel) { UiKit.NoEntry(body, Loc.T("Noch kein Spiel getestet. Unter „Neuerscheinungen“ findest du die Tests aller Firmen.", "No game reviewed yet. \"New releases\" shows the reviews of all companies.")); return; }
            _sel = sel.myID;

            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, Loc.T("Spiel", "Game"), 14, 50);
            UiKit.Dropdown(top, list.Select(x => x.GetNameSimple() + "  ·  " + x.date_year + (Magazines.IsMine(x) ? "" : "  ·  " + G.PubName(x.developerID))).ToList(), Math.Max(0, list.IndexOf(sel)), i => { _sel = list[i].myID; Rebuild(); }, 520);
            if (Magazines.IsMine(sel)) UiKit.Button(top, Loc.T("Spiel-Details", "Game details"), () => Windows.GameInfo.Show(sel.myID), 160, 32);

            var r = Magazines.Of(sel);
            if (r == null || r.Scores.Count == 0) { UiKit.NoEntry(body, Loc.T("Zu diesem Spiel gibt es keine Tests (Bundle oder keine Magazine für seine Plattformen).", "There are no reviews for this game (bundle or no magazines for its platforms).")); return; }

            string genre = G.GenreName(sel.maingenre) + (sel.subgenre >= 0 ? " / " + G.GenreName(sel.subgenre) : "");
            string plats = string.Join(", ", Magazines.Plats(sel).Select(p => p.GetName()));
            UiKit.Label(body, "<b>" + sel.GetNameWithTag() + "</b>" + Tbl.Gray($"   {genre} · {G.SizeName(sel.gameSize)} · {plats}"), 16);

            var kpi = UiKit.HBox(body, 44, 18);
            UiKit.Label(kpi, $"<size=26><b>{Colored(r.Avg, r.Avg.ToString())}</b></size>", 14, 70, TextAnchor.MiddleCenter);
            UiKit.Label(kpi, "<b>" + Magazines.AvgName(sel.date_year) + "</b>\n" + Tbl.Gray(Loc.T($"aus {r.Scores.Count} Tests", $"from {r.Scores.Count} reviews")), 14, 170);
            int pos = r.Scores.Count(x => x.Norm >= 75), mix = r.Scores.Count(x => x.Norm >= 50 && x.Norm < 75), neg = r.Scores.Count(x => x.Norm < 50);
            UiKit.Label(kpi, Colored(80, Loc.T($"{pos} positiv", $"{pos} positive")) + "  ·  " + Colored(60, Loc.T($"{mix} gemischt", $"{mix} mixed")) + "  ·  " + Colored(30, Loc.T($"{neg} negativ", $"{neg} negative")), 14, 300);
            if (r.R0 > 0)
            {
                int d = r.Avg - r.R0;
                UiKit.Label(kpi, Loc.T($"Wertung ohne Presse: {r.R0}", $"Rating without press: {r.R0}") + "\n" + (d == 0 ? Tbl.Gray(Loc.T("die Presse liegt genau darauf", "the press matches it exactly")) : d > 0 ? Tbl.Green(Loc.T($"die Presse hebt die Wertung um {d}", $"the press raises the rating by {d}")) : Tbl.Red(Loc.T($"die Presse senkt die Wertung um {-d}", $"the press lowers the rating by {-d}"))), 13, 330);
            }
            if (sel.reviewTotal != r.Avg && r.Stored)
                UiKit.Label(kpi, Tbl.Gray(Loc.T($"heute {sel.reviewTotal} (Updates)", $"now {sel.reviewTotal} (updates)")), 13, -1);

            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            UiKit.Label(h, Tbl.Gray(Loc.T("Magazin", "Magazine")), 12, 270);
            UiKit.Label(h, Tbl.Gray(Loc.T("Wertung", "Score")), 12, 170);
            UiKit.Label(h, Tbl.Gray(Loc.T("auf 100", "out of 100")), 12, 190);
            UiKit.Label(h, Tbl.Gray(Loc.T("Fazit", "Verdict")), 12, 200);
            UiKit.Label(h, Tbl.Gray(Loc.T("Warum", "Why")), 12, -1);
            UiKit.Scroll(body, out var c, 2);
            foreach (var sc in r.Scores.OrderByDescending(x => x.Norm).ThenByDescending(x => x.Mag.Reach))
            {
                var m = sc.Mag;
                var row = UiKit.Row(c, 40, null, sc.Exclusive);
                UiKit.Label(row, "<b>" + m.Name + "</b>\n" + Tbl.Gray(RealMagazines.CountryName(m.Country) + " · " + (m.Online ? Loc.T("Online", "online") : Loc.T("Heft", "print"))), 13, 270);
                UiKit.Label(row, "<b>" + Magazines.NativeText(sc) + "</b>" + (sc.Sub != null ? Tbl.Gray("  " + string.Join("/", sc.Sub)) : ""), 14, 170);
                UiKit.Bar(row, (float)(sc.Norm / 100), ScoreColor(sc.Norm), sc.Norm.ToString("0"), 170, 18);
                UiKit.Space(row, 20);
                string aw = Magazines.Award(sc);
                UiKit.Label(row, Magazines.Verdict(sc.Norm) + (aw != null ? "\n" + Tbl.Green(aw) : ""), 13, 200);
                var why = new List<string> { Magazines.StrictName(m.Strict) };
                why.AddRange(sc.Why);
                UiKit.Label(row, Tbl.Gray(string.Join(", ", why)), 12, -1);
            }
            if (!r.Stored)
                UiKit.Para(c, Tbl.Gray(Loc.T("Dieser Pressespiegel ist nachgebaut: Das Spiel erschien vor den Spielemagazinen der Mod oder ist älter als 15 Jahre. Die Einzelwertungen passen zur Wertung des Spiels.",
                    "This press review is reconstructed: the game came out before the mod's game magazines or is older than 15 years. The individual scores match the game's rating.")), 12);
            UiKit.Para(c, Tbl.Gray(Loc.T("Positiv ab 75, gemischt ab 50. Welche Magazine testen, hängt von Jahr, Plattformen, Größe und Hype ab; jedes wertet auf seiner eigenen Skala.",
                "Positive from 75, mixed from 50. Which outlets review depends on year, platforms, size and hype; each rates on its own scale.")), 12);
        }

        // ================================================================== Neuerscheinungen & Bestenliste
        class Rel { public gameScript G; public int Avg, Count = -1; public int When; }

        void Releases(RectTransform body)
        {
            var s = Magazines.S;
            var f = UiKit.HBox(body, 32, 8);
            UiKit.Label(f, Loc.T("Zeitraum", "Period"), 14, 80);
            var opts = new[] { Loc.T("Letzte 3 Monate", "Last 3 months"), Loc.T($"Dieses Jahr ({G.Year})", $"This year ({G.Year})"), Loc.T($"Letztes Jahr ({G.Year - 1})", $"Last year ({G.Year - 1})"), Loc.T("Bestenliste aller Jahre", "All-time chart") };
            UiKit.Dropdown(f, opts, _range, v => { _range = v; Rebuild(); }, 260);
            int now = G.Year * 12 + G.Month;
            var rows = new List<Rel>();
            foreach (var g in G.AllGames)
            {
                if (!g || g.inDevelopment || g.reviewTotal <= 0 || g.date_year <= 0 || g.typ_bundle || g.typ_bundleAddon || g.schublade) continue;
                int when = g.date_year * 12 + g.date_month;
                bool ok = _range == 0 ? now - when < 3 : _range == 1 ? g.date_year == G.Year : _range == 2 ? g.date_year == G.Year - 1 : true;
                if (!ok) continue;
                var rl = new Rel { G = g, Avg = g.reviewTotal, When = when };
                if (s.Recs.TryGetValue(g.myID, out var rec)) { rl.Avg = rec.Avg; rl.Count = string.IsNullOrEmpty(rec.S) ? 0 : rec.S.Split(';').Length; }
                rows.Add(rl);
            }
            int key = SortKey("magrel", 4, out bool desc);
            IEnumerable<Rel> q;
            switch (key)
            {
                case 1: q = Order(rows, x => x.G.GetNameSimple(), desc); break;
                case 2: q = Order(rows, x => G.PubName(x.G.developerID), desc); break;
                case 3: q = Order(rows, x => x.When, desc); break;
                case 5: q = Order(rows, x => x.Count, desc); break;
                default: q = desc ? rows.OrderByDescending(x => x.Avg).ThenByDescending(x => x.When) : rows.OrderBy(x => x.Avg).ThenByDescending(x => x.When); break;
            }
            var list = q.Take(_range == 3 ? 100 : 200).ToList();
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            UiKit.Label(h, Tbl.Gray("#"), 12, 40);
            SortHead(h, Loc.T("Spiel", "Game"), 360, "magrel", 1);
            SortHead(h, Loc.T("Entwickler", "Developer"), 240, "magrel", 2);
            SortHead(h, Loc.T("Erschienen", "Released"), 120, "magrel", 3);
            SortHead(h, Loc.T("Wertung", "Rating"), 110, "magrel", 4);
            SortHead(h, Loc.T("Tests", "Reviews"), 80, "magrel", 5);
            UiKit.Scroll(body, out var c, 2);
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("In diesem Zeitraum ist nichts erschienen.", "Nothing came out in this period."));
            int n = 0;
            foreach (var x in list)
            {
                n++;
                var g = x.G; int id = g.myID;
                bool my = Magazines.IsMine(g);
                var row = UiKit.Row(c, 34, () => ShowGame(id), my);
                UiKit.Label(row, Tbl.Gray(n.ToString()), 12, 40);
                UiKit.Label(row, "<b>" + g.GetNameSimple() + "</b>\n" + Tbl.Gray(G.GenreName(g.maingenre) + " · " + G.SizeName(g.gameSize)), 13, 360);
                UiKit.Label(row, my ? Tbl.Green(Loc.T("du", "you")) : G.PubName(g.developerID), 12, 240);
                UiKit.Label(row, Reports.MonthName(g.date_month) + " " + g.date_year, 12, 120);
                UiKit.Label(row, "<b>" + Colored(x.Avg, x.Avg.ToString()) + "</b>", 15, 110);
                UiKit.Label(row, x.Count >= 0 ? x.Count.ToString() : Tbl.Gray("–"), 12, 80);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Ein Klick öffnet den Pressespiegel. Deine Spiele sind hervorgehoben.", "Click to open the press reviews. Your games are highlighted.")), 12);
        }

        // ================================================================== Magazine & Testseiten
        void Mags(RectTransform body)
        {
            // Wie die Magazine deine Spiele bisher gewertet haben
            var stats = new Dictionary<int, List<double>>();
            foreach (var g in G.AllGames.Where(Magazines.IsMine))
            {
                if (!Magazines.S.Recs.ContainsKey(g.myID)) continue;
                var r = Magazines.Of(g); if (r == null) continue;
                foreach (var sc in r.Scores) { if (!stats.TryGetValue(sc.Mag.Id, out var l)) stats[sc.Mag.Id] = l = new List<double>(); l.Add(sc.Norm - r.Avg); }
            }
            int y = G.Year;
            var mags = RealMagazines.All.OrderByDescending(m => m.ActiveIn(y)).ThenByDescending(m => m.Reach).ThenBy(m => m.From).ToList();
            int active = mags.Count(m => m.ActiveIn(y));
            UiKit.Para(body, Loc.T($"{active} Magazine und Testseiten erscheinen {y}. Jedes testet nur die Plattformen, über die es berichtet, und hat seine eigene Skala, Strenge und Lieblingsgenres. Die letzte Spalte zeigt, wie es deine Spiele im Vergleich zum Durchschnitt gewertet hat.",
                $"{active} magazines and review sites are published in {y}. Each only reviews the platforms it covers and has its own scale, strictness and favourite genres. The last column shows how it rated your games compared to the average."), 13);
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            string[] heads = { Loc.T("Magazin", "Magazine"), Loc.T("Erscheint", "Published"), Loc.T("Berichtet über", "Covers"), Loc.T("Skala", "Scale"), Loc.T("Haltung", "Stance"), Loc.T("Vorlieben", "Preferences"), Loc.T("Reichweite", "Reach"), Loc.T("Bei dir", "With you") };
            float[] w = { 270, 120, 200, 100, 120, 250, 90, 90 };
            for (int i = 0; i < heads.Length; i++) UiKit.Label(h, Tbl.Gray(heads[i]), 12, w[i]);
            UiKit.Scroll(body, out var c, 2);
            foreach (var m in mags)
            {
                bool on = m.ActiveIn(y);
                var row = UiKit.Row(c, 44);
                string name = "<b>" + m.Name + "</b>" + Tbl.Gray($"  {m.Country}") + "\n" + Tbl.Gray(Loc.De ? m.Note : m.NoteEn);
                UiKit.Label(row, on ? name : Tbl.Gray(name), 12, 270);
                UiKit.Label(row, (on ? m.Years : Tbl.Gray(m.Years)) + "\n" + Tbl.Gray(m.Online ? Loc.T("Online", "online") : Loc.T("Heft", "print")), 12, 120);
                UiKit.Label(row, Magazines.CoverageText(m), 12, 200);
                string scale = m.Scale == 100 ? "%" : m.Scale == 40 ? Loc.T("40 (4 × 10)", "40 (4 × 10)") : m.Scale == 5 ? Loc.T("5 Sterne", "5 stars") : Loc.T($"{m.Scale} Punkte", $"{m.Scale} points");
                UiKit.Label(row, scale, 12, 100);
                UiKit.Label(row, Magazines.StrictName(m.Strict), 12, 120);
                var pr = new List<string>();
                if (m.Likes.Length > 0) pr.Add(Loc.T("mag ", "likes ") + string.Join(", ", m.Likes.Select(G.GenreName)));
                if (m.Dislikes.Length > 0) pr.Add(Loc.T("nicht: ", "not: ") + string.Join(", ", m.Dislikes.Select(G.GenreName)));
                if (m.JpBias) pr.Add(Loc.T("japanische Hardware und Studios", "Japanese hardware and studios"));
                if (m.BigBias) pr.Add(Loc.T("große Produktionen", "big productions"));
                if (m.IndieBias) pr.Add(Loc.T("kleine Spiele, keine Fortsetzungen", "small games, no sequels"));
                UiKit.Label(row, Tbl.Gray(pr.Count > 0 ? string.Join("; ", pr) : "–"), 11, 250);
                UiKit.Bar(row, m.Reach / 10f, new Color(0.3f, 0.55f, 0.9f), m.Reach + "/10", 80, 16);
                UiKit.Space(row, 10);
                string you = "–";
                if (stats.TryGetValue(m.Id, out var l) && l.Count > 0) { double a = l.Average(); you = G.Colored($"{a:+0.0;-0.0;0}", a) + Tbl.Gray($" ({l.Count})"); }
                UiKit.Label(row, you, 12, 90);
            }
        }

        // ================================================================== Vorschauen & Titelstorys
        void Previews(RectTransform body)
        {
            var s = Magazines.S;
            UiKit.Scroll(body, out var c, 3);
            UiKit.Header(c, Loc.T("Exklusive Vorschau", "Exclusive preview"), "iconMesse");
            UiKit.Para(c, Tbl.Gray(Loc.T("Pro Spiel in Entwicklung kannst du einem Magazin die erste Vorschau geben: Das bringt Hype (je nach Reichweite), dieses Magazin wertet später etwas wohlwollender und setzt das Spiel eher aufs Cover. Andere Print-Magazine im selben Land sind verschnupft und werten etwas strenger.",
                "For each game in development you can give one outlet the first preview: it brings hype (depending on reach), that outlet rates a bit kinder later and is more likely to put the game on its cover. Other print magazines in the same country are miffed and rate a bit harsher.")), 12);
            var dev = Fairs.MyDevGames().ToList();
            if (dev.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Gerade kein eigenes Spiel in Entwicklung.", "No own game in development right now.")), 13);
            foreach (var g in dev)
            {
                var gg = g;
                var row = UiKit.Row(c, 38);
                float hype = 0; try { hype = g.GetHype(); } catch { }
                UiKit.Label(row, "<b>" + g.GetNameSimple() + "</b>\n" + Tbl.Gray(G.GenreName(g.maingenre) + " · " + G.SizeName(g.gameSize) + Loc.T($" · Hype {hype:0}", $" · hype {hype:0}") + (Fairs.IsAnnounced(g) ? Loc.T(" · angekündigt", " · announced") : "")), 13, 380);
                if (s.Previews.TryGetValue(g.myID, out int mid))
                {
                    var m = RealMagazines.Get(mid);
                    UiKit.Label(row, Tbl.Green(Loc.T("Exklusiv bei ", "Exclusive with ") + (m != null ? m.Name : "?")), 13, -1);
                    continue;
                }
                var targets = Magazines.PreviewTargets(g).ToList();
                if (targets.Count == 0) { UiKit.Label(row, Tbl.Gray(Loc.T("Kein Magazin berichtet über diese Plattformen.", "No outlet covers these platforms.")), 12, -1); continue; }
                if (!_pick.TryGetValue(g.myID, out int pi) || pi >= targets.Count) pi = 0;
                UiKit.Dropdown(row, targets.Select(m => m.Name + "  (+" + Magazines.PreviewHype(m, g).ToString("0") + " Hype)").ToList(), pi, v => { _pick[gg.myID] = v; }, 340, 28);
                var tl = targets;
                UiKit.Button(row, Loc.T("Vorschau geben", "Give preview"), () =>
                {
                    int k = _pick.TryGetValue(gg.myID, out int x) && x < tl.Count ? x : 0;
                    Result(Magazines.GivePreview(gg, tl[k].Id), Loc.T("Vorschau erschienen.", "Preview published."));
                }, 170, 28);
            }

            UiKit.Header(c, Loc.T("Titelstorys", "Cover stories"), "iconGames");
            int mineCount = s.Covers.Count(x => x.Mine);
            UiKit.Para(c, Tbl.Gray(Loc.T($"Jeden Monat wählen die Print-Magazine ihre Titelstory aus angekündigten Spielen mit viel Hype und frisch erschienenen Hits. Ein Cover bringt Hype. Deine Spiele bisher: {mineCount} Cover.",
                $"Every month the print magazines pick their cover story from announced games with lots of hype and fresh hits. A cover brings hype. Your games so far: {mineCount} covers.")), 12);
            if (s.Covers.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine Titelstorys (die ersten kommen zum Monatswechsel).", "No cover stories yet (the first come at the start of the month).")), 13);
            foreach (var cv in Enumerable.Reverse(s.Covers).Take(60))
            {
                var m = RealMagazines.Get(cv.MagId);
                var row = UiKit.Row(c, 28, null, cv.Mine);
                UiKit.Label(row, Tbl.Gray(G.MonthYear(cv.Week)), 12, 130);
                UiKit.Label(row, m != null ? m.Name : "?", 13, 300);
                UiKit.Label(row, (cv.Mine ? "<b>" + cv.Title + "</b>" : cv.Title), 13, -1);
            }
        }
    }
}
