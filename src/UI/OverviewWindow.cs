using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Übersicht (seit 1.8): Cockpit, Wochenberichte und Jahresbilanzen mit dauerhaftem Archiv.</summary>
    public class OverviewWindow : ModWindow
    {
        protected override string Title => Loc.T("Übersicht", "Overview");
        protected override string IconName => "iconStatistics2";
        protected override Vector2 Size => new Vector2(1180, 820);

        int _week = -1, _weekYear = -1, _year = -1;

        public void ShowWeek(int week) { _week = week; _weekYear = week / 48; SetTab(1); Open(); }
        public void ShowYear(int year) { _year = year; SetTab(2); Open(); }

        static readonly Color Warn = new Color(1f, 0.88f, 0.84f), Good = new Color(0.86f, 0.95f, 0.84f), Info = new Color(0.93f, 0.94f, 0.96f);

        protected override void Build(RectTransform body)
        {
            int unread = Reports.Unread;
            TabBar(body, new[] { Loc.T("Cockpit", "Cockpit"), Loc.T("Wochenberichte", "Weekly reports") + (unread > 0 ? $" ({unread})" : ""), Loc.T("Jahresbilanzen", "Annual reports") });
            var a = Reports.Archive;
            if (a == null) { UiKit.NoEntry(body, Loc.T("Noch keine Daten.", "No data yet.")); return; }
            if (Tab == 0) Cockpit(body, a);
            else if (Tab == 1) WeekTab(body, a);
            else YearTab(body, a);
        }

        // ================================================================== Cockpit
        static void Kpi(Transform parent, string label, string value, string sub = null, float w = 180)
        {
            var box = UiKit.Panel(parent, new Color(0.95f, 0.96f, 0.98f), 10, w, 74);
            UiKit.Label(box, Tbl.Gray(label), 12);
            UiKit.Label(box, "<b>" + value + "</b>", 18);
            if (sub != null) UiKit.Label(box, sub, 12);
        }

        void Cockpit(RectTransform body, ArchiveState a)
        {
            var last = a.Weeks.LastOrDefault();
            var kpis = UiKit.HBox(body, 78, 8);
            int broke = G.MonthsToBankruptcy;
            Kpi(kpis, Loc.T("Kontostand", "Cash"), G.MoneyShort(G.Money), broke >= 0
                ? Tbl.Red(Loc.T($"Pleite in {broke} Monat(en)", $"Bankrupt in {broke} month(s)"))
                : last != null ? G.Colored(G.MoneyShort(last.MoneyDelta), last.MoneyDelta) + Tbl.Gray(Loc.T(" letzte Woche", " last week")) : null);
            double val = 0; try { val = Market.PlayerValuation(); } catch { }
            Kpi(kpis, Loc.T("Firmenwert", "Company value"), G.MoneyShort(val));
            if (OwnCorp.IsPublic) { var me = Market.Player; Kpi(kpis, Loc.T("Aktie", "Share"), G.Price(me.Price), G.Colored(G.Pct(me.PrevPrice > 0 ? me.Price / me.PrevPrice - 1 : 0, 1, true), me.Price - me.PrevPrice)); }
            int onMarket = G.AllGames.Count(g => Catalog.IsMine(g) && g.isOnMarket), inDev = Fairs.MyDevGames().Count();
            Kpi(kpis, Loc.T("Spiele", "Games"), Loc.T($"{onMarket} am Markt", $"{onMarket} on sale"), Loc.T($"{inDev} in Entwicklung", $"{inDev} in development"));
            int emp = 0; try { emp = Staff.Workers.Count(); } catch { }
            Kpi(kpis, Loc.T("Mitarbeiter", "Employees"), emp.ToString("N0"));
            var cur = Reports.Current();
            if (cur != null) { long inc = 0, exp = 0; for (int i = 0; i < 50; i++) exp += cur.Arr[i]; for (int i = 50; i < 100; i++) inc += cur.Arr[i]; Kpi(kpis, Loc.T($"Ergebnis {cur.Year} bisher", $"Result {cur.Year} so far"), G.Colored(G.MoneyShort(inc - exp), inc - exp), Tbl.Gray(Loc.T("Umsatz ", "Revenue ") + G.MoneyShort(inc))); }

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 600, 1);
            var right = UiKit.ScrollCol(cols, 480, 0);

            UiKit.Header(left, Loc.T("Braucht Aufmerksamkeit", "Needs attention"), "iconAchtung");
            var alerts = Reports.Alerts();
            if (alerts.Count == 0) UiKit.Label(left, Tbl.Gray(Loc.T("Gerade nichts – alles im grünen Bereich.", "Nothing right now – all good.")), 14);
            foreach (var al in alerts) LinkRow(left, al.Text, al.Link, al.Level >= 2 ? Warn : al.Level == 1 ? Info : (Color?)null);

            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Letzter Wochenbericht", "Latest weekly report") + (last != null ? " – " + Reports.WeekLabel(last.Week) : ""), "iconStatistics2");
            if (last == null) UiKit.Label(left, Tbl.Gray(Loc.T("Der erste Bericht erscheint nach dieser Woche.", "The first report appears after this week.")), 14);
            else
            {
                foreach (var l in last.Lines.Where(x => x.Section == "games").Take(6)) LinkRow(left, l.Text, l.Link, l.Kind == 1 ? Good : l.Kind == 2 ? Warn : (Color?)null);
                int news = last.Lines.Count(x => x.Section == "news");
                UiKit.Button(left, Loc.T($"Ganzen Bericht öffnen ({news} Meldungen)", $"Open full report ({news} messages)"), () => ShowWeek(last.Week), 300, 32);
            }

            UiKit.Header(right, Loc.T("Nächste Termine", "Upcoming"), "iconTermine");
            foreach (var t in Upcoming()) LinkRow(right, t.Key, t.Value, null);

            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Schnellzugriff", "Quick access"), "iconOptions");
            var quick = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>(Loc.T("Spiel-Details", "Game details"), "game:-1"),
                new KeyValuePair<string, string>(Loc.T("Jahresbilanz", "Annual report"), "w:Overview:2"),
                new KeyValuePair<string, string>(Loc.T("Aktienmarkt", "Stock market"), "w:Stock:0"),
                new KeyValuePair<string, string>(Loc.T("Meine Firma", "My company"), "w:Stock:2"),
                new KeyValuePair<string, string>(Loc.T("Katalog & Updates", "Catalogue & updates"), "w:Catalog"),
                new KeyValuePair<string, string>(Loc.T("Releasekalender", "Release calendar"), "w:Calendar"),
                new KeyValuePair<string, string>(Loc.T("Tochterfirmen", "Subsidiaries"), "w:Subs"),
                new KeyValuePair<string, string>(Loc.T("Steuern", "Taxes"), "w:Tax"),
            };
            if (SteamSales.On) quick.Add(new KeyValuePair<string, string>(Loc.T("Steam-Sales", "Steam sales"), "w:Sales:0"));
            if (Cfg.Stores.Value) quick.Add(new KeyValuePair<string, string>(Loc.T("Meine Spiele in den Stores", "My games in the stores"), "w:Industry:1"));
            for (int i = 0; i < quick.Count; i += 2)
            {
                var row = UiKit.HBox(right, 36, 8);
                for (int k = i; k < Math.Min(quick.Count, i + 2); k++) { var q = quick[k]; UiKit.Button(row, q.Key, () => Nav.Open(q.Value), 220, 34); }
            }
        }

        void LinkRow(Transform parent, string text, string link, Color? tint)
        {
            bool has = Nav.Valid(link);
            var row = UiKit.Row(parent, 34, has ? (Action)(() => { if (link == "w:Overview:2") { SetTab(2); Rebuild(); } else Nav.Open(link); }) : null, tint.HasValue, null, tint);
            UiKit.Label(row, text, 14, -1);
            if (has) UiKit.Label(row, Tbl.Gray("→"), 15, 22, TextAnchor.MiddleRight);
        }

        static List<KeyValuePair<string, string>> Upcoming()
        {
            var l = new List<(int w, string t, string link)>();
            void Add(int week, string text, string link) { if (week >= G.Now) l.Add((week, text, link)); }
            try { var s = SteamSales.Next(out int w); if (s != null && SteamSales.On) Add(w, s.Name, "w:Sales:0"); } catch { }
            try { var e = Fairs.NextShowcase(out int w); if (e != null && Cfg.Fairs.Value) Add(w, e.Name + " (" + e.City + ")", "w:Industry:3"); } catch { }
            try { if (Cfg.Awards.Value) { int w = G.Year * 48 + 11 * 4 + 1; if (w < G.Now) w += 48; Add(w, Awards.ShowName(w / 48), "w:Industry:4"); } } catch { }
            try { foreach (var c in State.S.X.Media.Conventions.Where(c => c.Status == 0)) Add(c.Week, Loc.T("Fan-Convention ", "Fan convention ") + c.Name, "w:Media:3"); } catch { }
            try { int m = ((G.Month - 1) / 3 + 1) * 3; Add(G.Year * 48 + (m - 1) * 4 + 3, Loc.T("Steuervorauszahlung", "Tax prepayment"), "w:Tax"); } catch { }
            try { Add((G.Year + 1) * 48, Loc.T($"Jahresabschluss {G.Year}", $"Year-end closing {G.Year}"), "w:Overview:2"); } catch { }
            return l.OrderBy(x => x.w).Take(10).Select(x => new KeyValuePair<string, string>((x.w <= G.Now ? Loc.T("jetzt", "now") : Loc.T($"in {x.w - G.Now} Wo.", $"in {x.w - G.Now} wk")) + "  ·  " + x.t, x.link)).ToList();
        }

        // ================================================================== Wochenberichte
        void WeekTab(RectTransform body, ArchiveState a)
        {
            if (a.Weeks.Count == 0) { UiKit.NoEntry(body, Loc.T("Der erste Wochenbericht erscheint nach dieser Woche. Danach bleiben alle Berichte gespeichert.", "The first weekly report appears after this week. All reports are kept afterwards.")); return; }
            var years = a.Weeks.Select(w => w.Week / 48).Distinct().OrderByDescending(y => y).ToList();
            if (_week < 0 || !a.Weeks.Any(w => w.Week == _week)) _week = a.Weeks[a.Weeks.Count - 1].Week;
            if (_weekYear < 0 || !years.Contains(_weekYear)) _weekYear = _week / 48;
            var r = a.Weeks.First(w => w.Week == _week);
            if (r.Week > a.LastReadWeek) a.LastReadWeek = r.Week;

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 4, 0, 330, 0);
            var top = UiKit.HBox(left, 32, 6);
            UiKit.Label(top, Loc.T("Jahr", "Year"), 14, 50);
            UiKit.Dropdown(top, years.Select(y => y.ToString()).ToList(), Math.Max(0, years.IndexOf(_weekYear)), i => { _weekYear = years[i]; var f = a.Weeks.LastOrDefault(w => w.Week / 48 == _weekYear); if (f != null) _week = f.Week; Rebuild(); }, 120);
            UiKit.Label(top, Tbl.Gray(Loc.T($"{a.Weeks.Count} Berichte", $"{a.Weeks.Count} reports")), 12, -1);
            UiKit.Scroll(left, out var list, 3);
            foreach (var w in a.Weeks.Where(x => x.Week / 48 == _weekYear).OrderByDescending(x => x.Week))
            {
                var ww = w;
                bool sel = w.Week == _week, unread = w.Week > a.LastReadWeek;
                var row = UiKit.Row(list, 40, () => { _week = ww.Week; Rebuild(); }, sel, null, sel ? UiKit.TabActive : (Color?)null);
                var v = UiKit.VBox(row, 0);
                UiKit.Label(v, (unread ? "<b>" : "") + Reports.WeekLabel(w.Week) + (unread ? "</b>" : ""), 14);
                UiKit.Label(v, G.Colored(G.MoneyShort(w.MoneyDelta), w.MoneyDelta) + Tbl.Gray(Loc.T($" · {w.Lines.Count(x => x.Section == "news")} Meldungen", $" · {w.Lines.Count(x => x.Section == "news")} messages")), 12);
            }

            var right = UiKit.ScrollCol(cols, -1, 1);
            var nav = UiKit.HBox(right, 34, 8);
            int idx = a.Weeks.IndexOf(r);
            var bp = UiKit.Button(nav, "◀ " + Loc.T("Vorwoche", "Previous"), () => { _week = a.Weeks[idx - 1].Week; _weekYear = _week / 48; Rebuild(); }, 150, 32);
            UiKit.SetInteractable(bp, idx > 0);
            UiKit.Label(nav, "<b>" + Reports.WeekLabel(r.Week) + "</b>", 18, -1, TextAnchor.MiddleCenter);
            var bn = UiKit.Button(nav, Loc.T("Folgewoche", "Next") + " ▶", () => { _week = a.Weeks[idx + 1].Week; _weekYear = _week / 48; Rebuild(); }, 150, 32);
            UiKit.SetInteractable(bn, idx < a.Weeks.Count - 1);

            var kp = UiKit.HBox(right, 78, 8);
            Kpi(kp, Loc.T("Kontostand", "Cash"), G.MoneyShort(r.Money), G.Colored(G.MoneyShort(r.MoneyDelta), r.MoneyDelta), 170);
            Kpi(kp, Loc.T("Einnahmen", "Income"), G.MoneyShort(r.Income), null, 160);
            Kpi(kp, Loc.T("Ausgaben", "Expenses"), G.MoneyShort(r.Expenses), null, 160);
            if (r.Value > 0) Kpi(kp, Loc.T("Firmenwert", "Company value"), G.MoneyShort(r.Value), null, 160);
            if (r.SharePrice > 0) Kpi(kp, Loc.T("Aktie", "Share"), G.Price(r.SharePrice), G.Colored(G.Pct(r.SharePrev > 0 ? r.SharePrice / r.SharePrev - 1 : 0, 1, true), r.SharePrice - r.SharePrev), 150);

            Section(right, r, "alert", Loc.T("Hinweise", "Notes"), "iconAchtung");
            Section(right, r, "games", Loc.T("Deine Spiele", "Your games"), "iconGames");
            Section(right, r, "news", Loc.T("Meldungen der Woche", "Messages of the week"), "iconNews");
        }

        void Section(Transform parent, WeekReport r, string sec, string title, string icon)
        {
            var lines = r.Lines.Where(l => l.Section == sec).ToList();
            if (lines.Count == 0) return;
            UiKit.Header(parent, title + $" ({lines.Count})", icon);
            foreach (var l in lines) LinkRow(parent, l.Text, l.Link, l.Kind == 1 ? Good : l.Kind == 2 ? Warn : (Color?)null);
        }

        // ================================================================== Jahresbilanzen
        void YearTab(RectTransform body, ArchiveState a)
        {
            var cur = Reports.Current();
            var all = a.Years.OrderBy(y => y.Year).ToList();
            if (cur != null && !all.Any(y => y.Year == cur.Year)) all.Add(cur);
            if (all.Count == 0) { UiKit.NoEntry(body, Loc.T("Noch keine Jahresbilanz.", "No annual report yet.")); return; }
            if (_year < 0 || !all.Any(y => y.Year == _year)) _year = (all.LastOrDefault(y => y != cur) ?? all.Last()).Year;
            int i = all.FindIndex(y => y.Year == _year);
            var r = all[i];
            var prev = i > 0 ? all[i - 1] : null;
            bool live = r == cur;

            var nav = UiKit.HBox(body, 34, 8);
            var bp = UiKit.Button(nav, "◀ " + (i > 0 ? all[i - 1].Year.ToString() : ""), () => { _year = all[i - 1].Year; Rebuild(); }, 110, 32); UiKit.SetInteractable(bp, i > 0);
            UiKit.Dropdown(nav, all.Select(y => y.Year + (y == cur ? Loc.T(" (laufend)", " (running)") : "")).ToList(), i, k => { _year = all[k].Year; Rebuild(); }, 180);
            var bn = UiKit.Button(nav, (i < all.Count - 1 ? all[i + 1].Year.ToString() : "") + " ▶", () => { _year = all[i + 1].Year; Rebuild(); }, 110, 32); UiKit.SetInteractable(bn, i < all.Count - 1);
            UiKit.Label(nav, "<b>" + Loc.T($"Jahresbilanz {r.Year}", $"Annual report {r.Year}") + "</b>" + (live ? Tbl.Gray(Loc.T("  · vorläufig, das Jahr läuft noch", "  · provisional, the year is still running")) : Tbl.Gray(Loc.T($"  · {a.Years.Count} Jahre im Archiv", $"  · {a.Years.Count} years archived"))), 17, -1);

            long inc = 0, exp = 0; for (int k = 0; k < 50; k++) exp += r.Arr[k]; for (int k = 50; k < 100; k++) inc += r.Arr[k];
            long pinc = 0, pexp = 0; if (prev != null) { for (int k = 0; k < 50; k++) pexp += prev.Arr[k]; for (int k = 50; k < 100; k++) pinc += prev.Arr[k]; }
            string Chg(double now, double then) => prev == null || Math.Abs(then) < 1 ? "" : "  " + G.Colored(G.Pct(now / then - 1, 0, true), now - then);

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 520, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            // --- Kennzahlen
            UiKit.Header(left, Loc.T("Kennzahlen", "Key figures"), "iconStatistics2");
            UiKit.KV(left, Loc.T("Umsatz", "Revenue"), "<b>" + G.MoneyShort(inc) + "</b>" + Chg(inc, pinc), 230);
            UiKit.KV(left, Loc.T("Ausgaben", "Expenses"), G.MoneyShort(exp) + Chg(exp, pexp), 230);
            UiKit.KV(left, Loc.T("Jahresergebnis", "Net result"), "<b>" + G.Colored(G.MoneyShort(inc - exp), inc - exp) + "</b>" + (prev != null ? Tbl.Gray(Loc.T("  Vorjahr ", "  prior year ") + G.MoneyShort(pinc - pexp)) : ""), 230);
            UiKit.KV(left, Loc.T("Marge", "Margin"), inc > 0 ? G.Pct((double)(inc - exp) / inc, 1) : "–", 230);
            UiKit.KV(left, Loc.T("Davon Steuern", "Of which taxes"), G.MoneyShort(r.Arr[(int)Book.Taxes]), 230);
            UiKit.KV(left, Loc.T("Kontostand Jahresende", "Cash at year end"), G.MoneyShort(r.MoneyEnd) + Chg(r.MoneyEnd, prev?.MoneyEnd ?? 0), 230);
            if (r.Value > 0) UiKit.KV(left, Loc.T("Firmenwert", "Company value"), G.MoneyShort(r.Value) + Chg(r.Value, prev?.Value ?? 0), 230);
            if (r.SharePrice > 0) UiKit.KV(left, Loc.T("Aktienkurs / Börsenwert", "Share price / market cap"), G.Price(r.SharePrice) + " / " + G.MoneyShort(r.MarketCap) + Chg(r.SharePrice, prev?.SharePrice ?? 0), 230);
            if (r.MyStake > 0) UiKit.KV(left, Loc.T("Dein Anteil", "Your stake"), G.Pct(r.MyStake), 230);
            UiKit.KV(left, Loc.T("Mitarbeiter", "Employees"), r.Employees.ToString("N0") + Chg(r.Employees, prev?.Employees ?? 0), 230);
            UiKit.KV(left, Loc.T("Tochterfirmen", "Subsidiaries"), r.Subsidiaries.ToString(), 230);
            UiKit.KV(left, Loc.T("Veröffentlichte Spiele", "Games released"), r.Released + (r.AvgReview > 0 ? Tbl.Gray(Loc.T($"  Ø Wertung {r.AvgReview:0} %", $"  avg rating {r.AvgReview:0}%")) : ""), 230);
            long units = prev != null && prev.Units > 0 ? r.Units - prev.Units : -1;
            UiKit.KV(left, Loc.T("Verkaufte Einheiten", "Units sold"), units >= 0 ? units.ToString("N0") : Tbl.Gray(Loc.T($"gesamt {r.Units:N0}", $"total {r.Units:N0}")), 230);
            UiKit.KV(left, Loc.T("Awards (Siege / Nominierungen)", "Awards (wins / nominations)"), r.AwardsWon + " / " + r.AwardsNominated, 230);
            if (r.Fans > 0) UiKit.KV(left, Loc.T("Fans", "Fans"), r.Fans.ToString("N0") + Chg(r.Fans, prev?.Fans ?? 0), 230);
            UiKit.KV(left, Loc.T("Kundenvertrauen", "Customer trust"), r.Trust.ToString("0"), 230);

            // --- Verlauf aller Jahre
            var hist = all.Where(y => y != cur || all.Count == 1).ToList();
            if (hist.Count >= 2)
            {
                UiKit.Separator(left);
                var revs = hist.Select(y => (float)(Enumerable.Range(50, 50).Sum(k => (double)y.Arr[k]))).ToList();
                var res = hist.Select(y => (float)(Enumerable.Range(50, 50).Sum(k => (double)y.Arr[k]) - Enumerable.Range(0, 50).Sum(k => (double)y.Arr[k]))).ToList();
                UiKit.LineChart(left, revs, 500, 170, UiKit.Blue, Loc.T("Umsatz (blau) und Ergebnis (grün) je Jahr", "Revenue (blue) and result (green) per year"), res, UiKit.Green, hist.First().Year.ToString(), hist.Last().Year.ToString(), x => G.MoneyShort(x));
            }

            // --- Top-Spiele
            if (r.TopGames.Count > 0)
            {
                UiKit.Separator(left);
                UiKit.Header(left, Loc.T("Umsatzstärkste Spiele des Jahres", "Top-grossing games of the year"), "iconGames");
                foreach (var t in r.TopGames)
                {
                    var p = t.Split('|'); if (p.Length < 3) continue;
                    long rev = long.TryParse(p[1], out long rv) ? rv : 0; int gid = p.Length > 3 && int.TryParse(p[3], out int g) ? g : -1;
                    var row = UiKit.Row(left, 32, gid >= 0 ? (Action)(() => Windows.GameInfo.Show(gid)) : null);
                    UiKit.Label(row, p[0], 14, -1);
                    UiKit.Label(row, p[2] != "0" ? Tbl.Gray(p[2] + " %") : "", 13, 60, TextAnchor.MiddleRight);
                    UiKit.Label(row, "<b>" + G.MoneyShort(rev) + "</b>", 14, 120, TextAnchor.MiddleRight);
                }
            }

            // --- Nach System
            UiKit.Header(right, Loc.T("Nach System", "By system"), "iconOptions");
            var sys = Reports.BySystem(r);
            var head = UiKit.HBox(right, 26, 6, TextAnchor.MiddleLeft, 8);
            SortHead(head, Loc.T("System", "System"), -1, "sys", 1);
            SortHead(head, Loc.T("Einnahmen", "Income"), 120, "sys", 2, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Ausgaben", "Expenses"), 120, "sys", 3, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Saldo", "Net"), 120, "sys", 4, TextAnchor.MiddleRight);
            int key = SortKey("sys", 4, out bool desc);
            IEnumerable<Reports.SysLine> ord = key == 1 ? Order(sys, s => s.Name, desc) : key == 2 ? Order(sys, s => s.Income, desc) : key == 3 ? Order(sys, s => s.Expense, desc) : Order(sys, s => s.Income - s.Expense, desc);
            foreach (var s in ord)
            {
                var row = UiKit.Row(right, 28, null, s.Name.StartsWith(Loc.T("Spielbetrieb", "Core")), null, s.Name.StartsWith(Loc.T("Spielbetrieb", "Core")) ? new Color(0.93f, 0.95f, 1f) : (Color?)null);
                UiKit.Label(row, s.Name, 13, -1);
                UiKit.Label(row, s.Income > 0 ? G.MoneyShort(s.Income) : "–", 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, s.Expense > 0 ? G.MoneyShort(s.Expense) : "–", 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, "<b>" + G.Colored(G.MoneyShort(s.Income - s.Expense), s.Income - s.Expense) + "</b>", 13, 120, TextAnchor.MiddleRight);
            }

            // --- Alle Posten (Gewinn- und Verlustrechnung)
            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Alle Posten (wie die Bilanz des Spiels, mit Unterposten)", "All items (like the game's balance sheet, with sub-items)"), "iconBank");
            var folded = (long[])r.Arr.Clone();
            FinDetail.FoldInto(folded, r.Log);
            void Rows(int[] rows, bool income)
            {
                UiKit.Label(right, "<b>" + (income ? Loc.T("Einnahmen", "Income") : Loc.T("Ausgaben", "Expenses")) + "</b>", 15);
                foreach (int row in rows)
                {
                    if (folded[row] == 0) continue;
                    var rr = UiKit.Row(right, 28, null, true, null, new Color(0.95f, 0.96f, 0.98f));
                    UiKit.Label(rr, "<b>" + FinDetail.RowName(row) + "</b>", 14, -1);
                    UiKit.Label(rr, "<b>" + G.MoneyShort(folded[row]) + "</b>", 14, 140, TextAnchor.MiddleRight);
                    var parts = FinDetail.Parts(row, r.Arr, r.Log);
                    if (parts.Count <= 1) continue;
                    foreach (var p in parts)
                    {
                        var pr = UiKit.HBox(right, 22, 6, TextAnchor.MiddleLeft, 26);
                        UiKit.Label(pr, Tbl.Gray(p.Name), 12, -1);
                        UiKit.Label(pr, Tbl.Gray(G.MoneyShort(p.Value)), 12, 140, TextAnchor.MiddleRight);
                    }
                }
            }
            Rows(FinDetail.IncomeRows, true);
            Rows(FinDetail.ExpenseRows, false);
        }
    }
}
