using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>„Bereiche & Abteilungen“ (seit 1.18.4): Einnahmen, Ausgaben und Ergebnis je Firmenbereich, für jedes Jahr und im Vergleich.</summary>
    public partial class OverviewWindow
    {
        int _divYear = -1, _divMeasure, _divFrom = -1;
        bool _divAll; string _div = "games";
        const int YearCols = 8;

        static string Net(double v) => G.Colored(G.MoneyShort(v), v);

        void DivisionTab(RectTransform body)
        {
            var years = Divisions.Years();
            if (years.Count == 0) { UiKit.NoEntry(body, Loc.T("Noch keine Zahlen. Nach dem ersten Monat gibt es hier etwas zu sehen.", "No figures yet. There is something to see here after the first month.")); return; }
            if (!years.Any(y => y.Y == _divYear)) _divYear = years.Last().Y;
            int i = years.FindIndex(y => y.Y == _divYear);

            var nav = UiKit.HBox(body, 34, 8);
            UiKit.Dropdown(nav, new[] { Loc.T("Ein Jahr genau", "One year in detail"), Loc.T("Alle Jahre im Vergleich", "Compare all years") }, _divAll ? 1 : 0, v => { _divAll = v == 1; Rebuild(); }, 230);
            if (_divAll) { DivisionMatrix(body, nav, years); return; }
            UiKit.SetInteractable(UiKit.Button(nav, "◀ " + (i > 0 ? years[i - 1].Y.ToString() : ""), () => { _divYear = years[i - 1].Y; Rebuild(); }, 100, 32), i > 0);
            UiKit.Dropdown(nav, years.Select(y => y.Y + (y.Live ? Loc.T(" (läuft noch)", " (running)") : "")).ToList(), i, k => { _divYear = years[k].Y; Rebuild(); }, 170);
            UiKit.SetInteractable(UiKit.Button(nav, (i < years.Count - 1 ? years[i + 1].Y.ToString() : "") + " ▶", () => { _divYear = years[i + 1].Y; Rebuild(); }, 100, 32), i < years.Count - 1);
            var cur = years[i]; var prev = i > 0 ? years[i - 1] : null;
            UiKit.Label(nav, "<b>" + Loc.T($"Ganze Firma {cur.Y}: ", $"Whole company {cur.Y}: ") + Net(cur.Net) + "</b>" + (cur.Live ? Tbl.Gray(Loc.T("  bisher", "  so far")) : ""), 14, -1);

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 710, 0); var r = UiKit.ScrollCol(cols);
            void Group(bool service, string title, string sub)
            {
                var lines = cur.Lines.Where(x => x.Def.Service == service && (x.Income != 0 || x.Expense != 0)).ToList();
                if (lines.Count == 0) return;
                UiKit.Header(l, title);
                UiKit.Para(l, Tbl.Gray(sub), 12);
                var h = UiKit.HBox(l, 22, 6, TextAnchor.MiddleLeft, 8);
                UiKit.Label(h, "<b>" + Loc.T("Bereich", "Division") + "</b>", 12, -1);
                foreach (var t in new[] { Loc.T("Einnahmen", "Income"), Loc.T("Ausgaben", "Expenses"), Loc.T("Ergebnis", "Result"), prev != null ? prev.Y.ToString() : "" }) UiKit.Label(h, "<b>" + t + "</b>", 12, 100, TextAnchor.MiddleRight);
                foreach (var x in lines.OrderByDescending(x => x.Net))
                {
                    string key = x.Def.Key; bool sel = key == _div;
                    var row = UiKit.Row(l, 32, () => { _div = key; Rebuild(); }, sel, x.Def.Info, sel ? new Color(0.80f, 0.90f, 1f) : (Color?)null);
                    UiKit.Icon(row, UiKit.Sprite(x.Def.Icon), 22);
                    UiKit.Label(row, sel ? "<b>" + x.Def.Name + "</b>" : x.Def.Name, 13, -1);
                    UiKit.Label(row, x.Income > 0 ? G.MoneyShort(x.Income) : "–", 13, 100, TextAnchor.MiddleRight);
                    UiKit.Label(row, x.Expense > 0 ? G.MoneyShort(x.Expense) : "–", 13, 100, TextAnchor.MiddleRight);
                    UiKit.Label(row, "<b>" + Net(x.Net) + "</b>", 13, 100, TextAnchor.MiddleRight);
                    var pl = prev?.Get(key); UiKit.Label(row, pl == null || pl.Income == 0 && pl.Expense == 0 ? Tbl.Gray("–") : Tbl.Gray(G.MoneyShort(pl.Net)), 12, 100, TextAnchor.MiddleRight);
                }
                var s = UiKit.HBox(l, 24, 6, TextAnchor.MiddleLeft, 8);
                UiKit.Label(s, Tbl.Gray(Loc.T("zusammen", "together")), 12, -1);
                UiKit.Label(s, G.MoneyShort(lines.Sum(x => x.Income)), 12, 100, TextAnchor.MiddleRight); UiKit.Label(s, G.MoneyShort(lines.Sum(x => x.Expense)), 12, 100, TextAnchor.MiddleRight);
                UiKit.Label(s, "<b>" + Net(lines.Sum(x => x.Net)) + "</b>", 12, 100, TextAnchor.MiddleRight); UiKit.Label(s, "", 12, 100);
            }
            Group(false, Loc.T("Geschäftsbereiche", "Business divisions"), Loc.T("Sie verdienen Geld. Klick auf eine Zeile zeigt rechts die Einzelheiten.", "They earn money. Click a row for details on the right."));
            Group(true, Loc.T("Abteilungen für alle", "Shared departments"), Loc.T("Sie arbeiten für die ganze Firma und kosten deshalb meist nur Geld.", "They work for the whole company, so they mostly just cost money."));
            UiKit.Separator(l);
            var tot = UiKit.HBox(l, 28, 6, TextAnchor.MiddleLeft, 8);
            UiKit.Label(tot, "<b>" + Loc.T("Ganze Firma", "Whole company") + "</b>", 14, -1);
            UiKit.Label(tot, "<b>" + G.MoneyShort(cur.Income) + "</b>", 13, 100, TextAnchor.MiddleRight); UiKit.Label(tot, "<b>" + G.MoneyShort(cur.Expense) + "</b>", 13, 100, TextAnchor.MiddleRight);
            UiKit.Label(tot, "<b>" + Net(cur.Net) + "</b>", 14, 100, TextAnchor.MiddleRight); UiKit.Label(tot, prev != null ? Tbl.Gray(G.MoneyShort(prev.Net)) : "", 12, 100, TextAnchor.MiddleRight);
            if (cur.Estimated) UiKit.Para(l, Tbl.Gray(Loc.T("Für dieses Jahr wurde noch nicht mitgeschrieben, wer wo gearbeitet hat. Die Gehälter sind deshalb nach deiner heutigen Belegschaft verteilt. Ab jetzt wird jeden Monat gemessen.", "Who worked where wasn't recorded for this year yet, so wages are split by your current staff. From now on it is measured every month.")), 12);
            DivisionDetail(r, years, cur, prev);
        }

        // ================================================================== Ein Bereich im Detail
        void DivisionDetail(Transform c, List<Divisions.Year> years, Divisions.Year cur, Divisions.Year prev)
        {
            var d = Divisions.Get(_div) ?? Divisions.All[0]; var x = cur.Get(d.Key); var p = prev?.Get(d.Key);
            UiKit.Header(c, d.Name + " " + cur.Y, d.Icon);
            UiKit.Para(c, Tbl.Gray(d.Info), 12);
            if (x.Income == 0 && x.Expense == 0) UiKit.Para(c, Loc.T("In diesem Jahr gab es hier keine Buchungen.", "There were no bookings here this year."), 13);
            else
            {
                string Chg(double now, double then) => p == null || Math.Abs(then) < 1 ? "" : "  " + Tbl.Gray(G.Pct(now / then - 1, 0, true) + Loc.T($" zu {prev.Y}", $" vs {prev.Y}"));
                if (x.Income > 0) UiKit.KV(c, Loc.T("Einnahmen", "Income"), G.MoneyShort(x.Income) + Chg(x.Income, p?.Income ?? 0), 190);
                UiKit.KV(c, Loc.T("Ausgaben", "Expenses"), G.MoneyShort(x.Expense) + Chg(x.Expense, p?.Expense ?? 0), 190);
                UiKit.KV(c, Loc.T("Ergebnis", "Result"), "<b>" + Net(x.Net) + "</b>", 190);
                if (x.OneOff > 0) UiKit.KV(c, Loc.T("Ohne einmalige Käufe", "Without one-off purchases"), Net(x.Net + x.OneOff), 190, 14, Loc.T($"Darin stecken {G.MoneyShort(x.OneOff)} für Gründung, Kauf oder Ausbau. So lief das normale Geschäft ohne sie.", $"This includes {G.MoneyShort(x.OneOff)} for founding, buying or expanding. This is how normal business went without them."));
                if (x.Income > 0 && !d.Service) UiKit.KV(c, Loc.T("Bleibt von 100 $ Einnahmen", "Kept from $100 income"), G.Colored($"{x.Net / x.Income * 100:0} $", x.Net), 190);
                double inc = cur.Income;
                if (d.Service && inc > 0) UiKit.KV(c, Loc.T("Kostet von 100 $ Umsatz", "Costs per $100 revenue"), $"{(x.Expense - x.Income) / inc * 100:0.0} $" + (p != null && prev.Income > 0 ? Tbl.Gray(Loc.T($"   {prev.Y}: {(p.Expense - p.Income) / prev.Income * 100:0.0} $", $"   {prev.Y}: ${(p.Expense - p.Income) / prev.Income * 100:0.0}")) : ""), 190, 14, Loc.T("So viel von 100 $ Einnahmen der ganzen Firma gehen für diese Abteilung drauf.", "How much of every $100 the whole company earns goes to this department."));
                else if (x.Income > 0 && inc > 0) UiKit.KV(c, Loc.T("Anteil am Firmenumsatz", "Share of company revenue"), G.Pct(x.Income / inc, 0), 190);
                if (x.Heads >= 0.5) UiKit.KV(c, Loc.T("Mitarbeiter im Schnitt", "Average staff"), $"{x.Heads:0}", 190);
            }

            var hist = years.Where(y => !y.Live || years.Count == 1).ToList(); int first = hist.FindIndex(y => { var q = y.Get(d.Key); return q.Income != 0 || q.Expense != 0; });
            if (first > 0) hist = hist.Skip(first).ToList();
            if (first >= 0 && hist.Count >= 2)
            {
                var net = hist.Select(y => (float)y.Get(d.Key).Net).ToList(); var inc = hist.Select(y => (float)y.Get(d.Key).Income).ToList();
                UiKit.LineChart(c, net, 450, 160, UiKit.Blue, d.Service ? Loc.T("Ergebnis je Jahr", "Result per year") : Loc.T("Ergebnis (blau) und Einnahmen (grün)", "Result (blue) and income (green)"), d.Service ? null : inc, UiKit.Green, hist.First().Y.ToString(), hist.Last().Y.ToString(), v => G.MoneyShort(v));
                if (!d.Service)
                {
                    var best = hist.OrderByDescending(y => y.Get(d.Key).Net).First(); var worst = hist.OrderBy(y => y.Get(d.Key).Net).First();
                    UiKit.Para(c, Loc.T($"Bestes Jahr {best.Y} mit ", $"Best year {best.Y} with ") + Net(best.Get(d.Key).Net) + Loc.T($", schwächstes {worst.Y} mit ", $", weakest {worst.Y} with ") + Net(worst.Get(d.Key).Net) + Loc.T(". Alle fertigen Jahre zusammen: ", ". All finished years together: ") + "<b>" + Net(hist.Sum(y => y.Get(d.Key).Net)) + "</b>", 12);
                }
            }

            if (x.Items.Count > 0)
            {
                UiKit.Header(c, Loc.T("Woraus sich das zusammensetzt", "What it is made of"), "iconInfo");
                foreach (var it in x.Items)
                {
                    var row = UiKit.HBox(c, -1, 6); double v = it.Income - it.Expense;
                    UiKit.Label(row, it.Name + (it.OneOff ? Tbl.Gray(Loc.T(" (einmalig)", " (one-off)")) : ""), 13, -1);
                    UiKit.Label(row, Net(v), 13, 110, TextAnchor.MiddleRight);
                }
            }
        }

        // ================================================================== Alle Jahre nebeneinander
        void DivisionMatrix(RectTransform body, Transform nav, List<Divisions.Year> years)
        {
            UiKit.Dropdown(nav, new[] { Loc.T("Ergebnis", "Result"), Loc.T("Einnahmen", "Income"), Loc.T("Ausgaben", "Expenses") }, _divMeasure, v => { _divMeasure = v; Rebuild(); }, 150);
            int maxFrom = Math.Max(0, years.Count - YearCols); if (_divFrom < 0 || _divFrom > maxFrom) _divFrom = maxFrom;
            UiKit.SetInteractable(UiKit.Button(nav, Loc.T("◀ früher", "◀ earlier"), () => { _divFrom = Math.Max(0, _divFrom - 4); Rebuild(); }, 100, 32), _divFrom > 0);
            UiKit.SetInteractable(UiKit.Button(nav, Loc.T("später ▶", "later ▶"), () => { _divFrom = Math.Min(maxFrom, _divFrom + 4); Rebuild(); }, 100, 32), _divFrom < maxFrom);
            UiKit.Label(nav, Tbl.Gray(Loc.T("Klick auf eine Zahl öffnet das Jahr.", "Click a figure to open the year.")), 12, -1);
            var show = years.Skip(_divFrom).Take(YearCols).ToList();
            double Val(Divisions.Line x) => _divMeasure == 0 ? x.Net : _divMeasure == 1 ? x.Income : x.Expense;
            string Txt(double v) => Math.Abs(v) < 0.5 ? Tbl.Gray("–") : _divMeasure == 0 ? Net(v) : G.MoneyShort(v);

            UiKit.Scroll(body, out var c, 2);
            const float W = 92;
            var h = UiKit.HBox(c, 24, 4, TextAnchor.MiddleLeft, 8);
            UiKit.Label(h, "<b>" + Loc.T("Bereich", "Division") + "</b>", 13, -1);
            foreach (var y in show) UiKit.Label(h, "<b>" + y.Y + (y.Live ? "*" : "") + "</b>", 13, W, TextAnchor.MiddleRight);
            UiKit.Label(h, "<b>" + Loc.T("alle Jahre", "all years") + "</b>", 13, 104, TextAnchor.MiddleRight);
            foreach (bool service in new[] { false, true })
            {
                UiKit.Label(c, "<b>" + (service ? Loc.T("Abteilungen für alle", "Shared departments") : Loc.T("Geschäftsbereiche", "Business divisions")) + "</b>", 13);
                foreach (var d in Divisions.All.Where(d => d.Service == service && years.Any(y => { var q = y.Get(d.Key); return q.Income != 0 || q.Expense != 0; })))
                {
                    string key = d.Key; var row = UiKit.Row(c, 30, () => { _div = key; Rebuild(); }, key == _div, d.Info, key == _div ? new Color(0.80f, 0.90f, 1f) : (Color?)null);
                    UiKit.Icon(row, UiKit.Sprite(d.Icon), 20);
                    UiKit.Label(row, d.Name, 13, -1);
                    foreach (var y in show) { int yy = y.Y; UiKit.Button(row, Txt(Val(y.Get(key))), () => { _div = key; _divYear = yy; _divAll = false; Rebuild(); }, W, 24); }
                    UiKit.Label(row, "<b>" + Txt(years.Sum(y => Val(y.Get(key)))) + "</b>", 13, 104, TextAnchor.MiddleRight);
                }
            }
            UiKit.Separator(c);
            var t = UiKit.HBox(c, 28, 4, TextAnchor.MiddleLeft, 8);
            UiKit.Label(t, "<b>" + Loc.T("Ganze Firma", "Whole company") + "</b>", 14, -1);
            double All(Divisions.Year y) => _divMeasure == 0 ? y.Net : _divMeasure == 1 ? y.Income : y.Expense;
            foreach (var y in show) UiKit.Label(t, "<b>" + Txt(All(y)) + "</b>", 13, W, TextAnchor.MiddleRight);
            UiKit.Label(t, "<b>" + Txt(years.Sum(All)) + "</b>", 13, 104, TextAnchor.MiddleRight);
            if (years.Any(y => y.Live)) UiKit.Para(c, Tbl.Gray(Loc.T("* Das Jahr läuft noch.", "* This year is still running.")), 12);

            var sel = Divisions.Get(_div); var hist = years.Where(y => !y.Live).ToList();
            if (sel != null && hist.Count >= 2)
                UiKit.LineChart(c, hist.Select(y => (float)Val(y.Get(_div))).ToList(), 1120, 180, UiKit.Blue, sel.Name + ": " + (_divMeasure == 0 ? Loc.T("Ergebnis", "result") : _divMeasure == 1 ? Loc.T("Einnahmen", "income") : Loc.T("Ausgaben", "expenses")) + Loc.T(" je Jahr", " per year"), null, null, hist.First().Y.ToString(), hist.Last().Y.ToString(), v => G.MoneyShort(v));
        }
    }
}
