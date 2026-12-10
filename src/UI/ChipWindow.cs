using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Halbleitersparte: Übersicht, Chips, neuer Entwurf, Fertigung, Absatz, Lizenzen.</summary>
    public class ChipWindow : ModWindow
    {
        protected override string Title => Loc.T("Halbleiter", "Semiconductors");
        protected override string IconName => "iconHardwareCPU";
        static ChipState C => State.S.X.Chip;

        // Formular „Neuer Entwurf“
        int _type = 0, _node = -1; double _target = 1.0, _budgetF = 1.0, _weeksF = 1.0; string _name = "";
        Text _fc, _fcNotes;
        // Formular „Fabrik“
        int _fabNode = -1, _fabSize = 1; string _fabName = "";
        string _divName = "";
        readonly Dictionary<int, int> _pick = new Dictionary<int, int>();

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Chips.Value) { UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert (Systeme/Halbleiter).", "Disabled in config (Systeme/Halbleiter).")), 14); return; }
            if (!C.Founded) { Founding(body); return; }
            TabBar(body, new[] { Loc.T("Übersicht", "Overview"), Loc.T("Chips", "Chips"), Loc.T("Neuer Entwurf", "New design"), Loc.T("Fertigung", "Manufacturing"), Loc.T("Absatz & Konsolen", "Sales & consoles"), Loc.T("Lizenzen", "Licensing") });
            switch (Tab)
            {
                case 0: Overview(body); break;
                case 1: ChipList(body); break;
                case 2: NewDesign(body); break;
                case 3: Manufacturing(body); break;
                case 4: Sales(body); break;
                default: Licensing(body); break;
            }
        }

        // ------------------------------------------------------------------ Gründung
        void Founding(RectTransform body)
        {
            UiKit.Header(body, Loc.T("Eigene Halbleitersparte gründen", "Found a semiconductor division"), "iconHardwareCPU");
            UiKit.Para(body, Loc.T("Mit einer Chipsparte entwirfst du eigene Prozessoren, Grafikchips, Soundchips und später Systems-on-Chip. Gefertigt wird beim Auftragsfertiger (ab 1987 wie bei TSMC, davor nur teure Restkapazität großer Hersteller) oder in eigenen Fabriken. Die Chips verkaufst du am PC-Markt, baust sie in eigene Konsolen ein, lieferst sie an andere Konsolenhersteller oder lizenzierst die Designs.\n\nDie Leistung zählt gegenüber der Marktspitze: Die Konkurrenz wird nach dem Mooreschen Gesetz alle ein bis zwei Jahre doppelt so schnell. Entwürfe kosten je nach Fertigungsknoten von unter einer Million (1976) bis über 500 Millionen Dollar (5 nm), eine eigene Fabrik heute 15–20 Milliarden.",
                                   "A chip division lets you design your own processors, graphics chips, sound chips and later systems on chip. Manufacturing happens at a foundry (from 1987 like TSMC, before that only expensive spare capacity at big makers) or in your own fabs. You sell chips on the PC market, put them in your own consoles, supply other console makers or license the designs.\n\nPerformance counts against the market leader: the competition doubles in speed every one to two years (Moore's law). Designs cost from under one million (1976) to over 500 million dollars (5 nm); an own fab costs 15–20 billion today."), 13);
            var r = UiKit.HBox(body, 30, 8);
            UiKit.Label(r, Loc.T("Name der Sparte", "Division name"), 14, 200);
            if (string.IsNullOrEmpty(_divName)) _divName = G.CompanyName + " Semiconductor";
            UiKit.Input(r, _divName, s => _divName = s ?? "", 360, 30);
            UiKit.KV(body, Loc.T("Gründungskosten", "Founding cost"), "<b>" + G.MoneyShort(Chips.FoundCost()) + "</b>", 200);
            UiKit.KV(body, Loc.T("Grundteam pro Monat", "Core team per month"), G.MoneyShort(Chips.StaffMonthly()), 200);
            UiKit.KV(body, Loc.T("Neuester Fertigungsknoten", "Newest process node"), ChipTech.NodeName(ChipTech.Leading(G.YearF)), 200);
            UiKit.BigButton(body, Loc.T("Halbleitersparte gründen", "Found semiconductor division"), "iconHardwareCPU", () => Result(Chips.Found(_divName), Loc.T("Sparte gegründet.", "Division founded.")), 340, 40);
        }

        // ------------------------------------------------------------------ Übersicht
        void Overview(RectTransform body)
        {
            double y = G.YearF;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 4, 0, 480, 0);
            var right = UiKit.VBox(cols, 4);
            UiKit.Header(left, C.Name, "iconHardwareCPU");
            UiKit.KV(left, Loc.T("Gegründet", "Founded"), (C.FoundedWeek / 48).ToString(), 240);
            UiKit.KV(left, Loc.T("Erfahrung des Teams", "Team experience"), C.Skill.ToString("0"), 240);
            UiKit.KV(left, Loc.T("Fertige Chips", "Finished chips"), C.Completed.ToString(), 240);
            UiKit.KV(left, Loc.T("Bekanntheit am PC-Markt", "PC market brand"), G.Pct(C.Brand, 0), 240);
            UiKit.Separator(left);
            UiKit.KV(left, Loc.T("Umsatz dieses Jahr", "Revenue this year"), G.MoneyShort(C.RevenueYear), 240);
            UiKit.KV(left, Loc.T("Ergebnis dieses Jahr", "Result this year"), G.Colored(G.MoneyShort(C.ProfitYear), C.ProfitYear), 240);
            UiKit.KV(left, Loc.T("Umsatz Vorjahr", "Revenue last year"), G.MoneyShort(C.RevenueLastYear), 240);
            UiKit.KV(left, Loc.T("Ergebnis Vorjahr", "Result last year"), G.Colored(G.MoneyShort(C.ProfitLastYear), C.ProfitLastYear), 240);
            UiKit.Separator(left);
            UiKit.KV(left, Loc.T("Zuteilung Auftragsfertiger", "Foundry allocation"), G.Num(Chips.FoundryAllocWeek() * 4) + Loc.T(" Wafer/Monat", " wafers/month"), 240);
            UiKit.KV(left, Loc.T("Davon genutzt", "Used"), G.Num(C.WafersWeek * 4) + Loc.T(" Wafer/Monat", " wafers/month"), 240);
            if (C.ShortageWeek > 1) UiKit.KV(left, Loc.T("Nicht lieferbar (Woche)", "Undeliverable (week)"), Tbl.Red(G.Num(C.ShortageWeek) + Loc.T(" Chips", " chips")), 240);
            if (ChipTech.Shortage(y)) UiKit.Label(left, Tbl.Red(Loc.T("Chipkrise: Zuteilungen −30 %, Waferpreise +15 %.", "Chip shortage: allocations −30%, wafer prices +15%.")), 13);
            if (y < 1987) UiKit.Label(left, Tbl.Gray(Loc.T("Vor 1987 gibt es keine reinen Auftragsfertiger: Restkapazität kostet 60 % mehr.", "Before 1987 there are no pure foundries: spare capacity costs 60% more.")), 12);

            UiKit.Header(right, Loc.T("Marktspitze und Konkurrenz", "Market leaders and rivals"), "iconMarketAnalyse");
            foreach (int t in new[] { 0, 1, 2, 3 })
            {
                if (!ChipTech.TypeAvailable(t, y, out _)) continue;
                string best = ChipTech.BestRival(t);
                UiKit.KV(right, ChipTech.TypeName(t), (best != "" ? "<b>" + best + "</b> · " : "") + ChipTech.Incumbents(t, y), 200, 13);
            }
            UiKit.KV(right, Loc.T("Neuester Knoten", "Newest node"), ChipTech.NodeName(ChipTech.Leading(y)), 200, 13);
            if (C.RevHist.Count > 1)
                UiKit.LineChart(right, C.RevHist, 520, 200, UiKit.Blue, Loc.T("Umsatz und Ergebnis je Monat", "Revenue and result per month"), C.ProfitHist, UiKit.Green);
        }

        // ------------------------------------------------------------------ Chips
        void ChipList(RectTransform body)
        {
            double y = G.YearF;
            Tbl.Head(body, Loc.T("Chip", "Chip"), 170, Loc.T("Typ", "Type"), 60, Loc.T("Knoten", "Node"), 70, Loc.T("Status", "Status"), 130, Loc.T("Leistung", "Perf."), 70, Loc.T("Stückkosten", "Unit cost"), 90, Loc.T("Preis", "Price"), 80, Loc.T("Anteil", "Share"), 70, Loc.T("Stück/Woche", "Units/wk"), 90, Loc.T("Umsatz ges.", "Revenue"), 100, Loc.T("Quelle", "Source"), 110);
            UiKit.Scroll(body, out var c, 2);
            var list = C.Designs.Where(d => d.Status != 3).OrderBy(d => d.Status == 4 ? 1 : 0).ThenByDescending(d => d.Id).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Chips. Starte einen Entwurf im Reiter „Neuer Entwurf“.", "No chips yet. Start a design in the \"New design\" tab."));
            foreach (var d in list)
            {
                var r = Tbl.Row(c, d.Status == 2);
                Tbl.Cell(r, "<b>" + d.Name + "</b>", 170); Tbl.Cell(r, ChipTech.TypeShort(d.Type), 60); Tbl.Cell(r, ChipTech.NodeName(d.Node), 70);
                string st = d.Status == 0 ? Loc.T($"Entwurf {Chips.Progress(d) * 100:0} %", $"Design {Chips.Progress(d) * 100:0}%") + (d.TapedOut ? " · Tape-out" : "")
                          : d.Status == 1 ? Tbl.Red(Loc.T($"Respin {Chips.Progress(d) * 100:0} %", $"Respin {Chips.Progress(d) * 100:0}%"))
                          : d.Status == 2 ? Tbl.Green(Loc.T("in Produktion", "in production")) : Tbl.Gray(Loc.T("ausgelaufen", "discontinued"));
                Tbl.Cell(r, st, 130);
                double rel = ChipTech.Rel(d, d.Status <= 1 ? (d.StartWeek + d.Weeks + d.ExtraWeeks) / 48.0 : y);
                Tbl.Cell(r, (d.Status <= 1 ? "~" : "") + G.Pct(rel, 0), 70, true);
                Tbl.Cell(r, G.Price(Chips.UnitCost(d)), 90, true);
                Tbl.Cell(r, d.Status == 2 ? G.Price(ChipTech.Price(d, y)) : "–", 80, true);
                Tbl.Cell(r, d.Share > 0.0005 ? G.Pct(d.Share, 1) : "–", 70, true);
                Tbl.Cell(r, d.UnitsWeek > 0 ? G.Num(d.UnitsWeek) : "–", 90, true);
                Tbl.Cell(r, G.MoneyShort(d.Revenue), 100, true);
                var fab = Chips.FabOf(d);
                Tbl.Cell(r, fab != null ? fab.Name : Loc.T("Auftragsfertiger", "Foundry"), 110);

                var a = UiKit.HBox(c, 26, 6, TextAnchor.MiddleLeft, 8);
                UiKit.Space(a, 16);
                var dd = d;
                if (d.Status <= 1)
                {
                    UiKit.Label(a, Tbl.Gray(Loc.T($"Budget {G.MoneyShort(d.Budget)} · ausgegeben {G.MoneyShort(d.Spent)} · Fläche {d.Area:0} mm²", $"Budget {G.MoneyShort(d.Budget)} · spent {G.MoneyShort(d.Spent)} · area {d.Area:0} mm²")), 12, 520);
                    UiKit.Button(a, Loc.T("Abbrechen", "Cancel"), () => { Chips.Cancel(dd); Rebuild(); }, 110, 24);
                    continue;
                }
                if (d.Status != 2) continue;
                UiKit.Button(a, ChipTech.TierName(d.PriceTier), () => { dd.PriceTier = (dd.PriceTier + 1) % 3; Rebuild(); }, 130, 24, Loc.T("Preisstufe am PC-Markt wechseln", "Change PC market price tier"));
                UiKit.Button(a, d.PcMarket ? Loc.T("PC-Markt: an", "PC market: on") : Loc.T("PC-Markt: aus", "PC market: off"), () => { dd.PcMarket = !dd.PcMarket; Rebuild(); }, 130, 24);
                var fabs = C.Fabs.Where(f => (f.Status == 1 || f.Status == 2) && Math.Abs(f.Node - d.Node) < 1e-6).ToList();
                if (fabs.Count > 0)
                    UiKit.Button(a, Loc.T("Quelle wechseln", "Switch source"), () =>
                    {
                        int i = fabs.FindIndex(f => f.Id == dd.FabId);
                        int next = i + 1 >= fabs.Count ? -1 : fabs[i + 1].Id;
                        Result(Chips.SetSource(dd, next), Loc.T("Fertigung umgestellt.", "Source switched."));
                    }, 130, 24);
                UiKit.Button(a, Loc.T("Auslaufen lassen", "Discontinue"), () => { Chips.Retire(dd); Rebuild(); }, 130, 24);
                UiKit.Label(a, Tbl.Gray(Loc.T($"Ausbeute {G.Pct(ChipTech.Yield(d.Node, y, d.Area), 0)} · {d.Area:0} mm² · {G.Num(d.UnitsTotal)} Stück", $"Yield {G.Pct(ChipTech.Yield(d.Node, y, d.Area), 0)} · {d.Area:0} mm² · {G.Num(d.UnitsTotal)} units")), 12, -1);
            }
        }

        // ------------------------------------------------------------------ Neuer Entwurf
        void NewDesign(RectTransform body)
        {
            double y = G.YearF;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 6, 0, 600, 0);
            var right = UiKit.VBox(cols, 5);
            var types = new[] { 0, 1, 2, 3 }.Where(t => ChipTech.TypeAvailable(t, y, out _)).ToList();
            if (!types.Contains(_type)) _type = types.Count > 0 ? types[0] : 0;
            DropRow(left, Loc.T("Chiptyp", "Chip type"), types.Select(ChipTech.TypeName).ToList(), Math.Max(0, types.IndexOf(_type)), v => { _type = types[v]; Rebuild(); }, 200, 360);
            var nodes = ChipTech.Available(y, false).Union(Chips.OwnFabNodes()).Distinct().OrderByDescending(n => n).ToList();
            if (_node < 0 || _node >= nodes.Count) _node = nodes.Count - 1;
            DropRow(left, Loc.T("Fertigungsknoten", "Process node"), nodes.Select(n => ChipTech.NodeName(n) + (Chips.OwnFabNodes().Contains(n) ? Loc.T(" (eigene Fabrik)", " (own fab)") : "")).ToList(), _node, v => { _node = v; UpdateForecast(nodes); }, 200, 360);
            SliderRow(left, Loc.T("Zielleistung", "Target performance"), 0.7f, 1.4f, (float)_target, false, v => G.Pct(v, 0) + Loc.T(" der Marktspitze", " of the leader"), v => { _target = v; UpdateForecast(nodes); }, 200, 220);
            double refB = ChipTech.RefDesignCost(_type, nodes[_node], _target);
            int refW = ChipTech.RefWeeks(_type, y);
            SliderRow(left, Loc.T("Entwicklungsbudget", "Design budget"), Mathf.Log(0.4f), Mathf.Log(2.5f), Mathf.Log((float)_budgetF), false, v => G.MoneyShort(ChipTech.RefDesignCost(_type, nodes[_node], _target) * Math.Exp(v)) + $"  ({Math.Exp(v) * 100:0} %)", v => { _budgetF = Math.Exp(v); UpdateForecast(nodes); }, 200, 220);
            SliderRow(left, Loc.T("Entwicklungszeit", "Design time"), 0.6f, 1.6f, (float)_weeksF, false, v => G.Weeks((int)Math.Round(refW * v)) + $"  ({v * 100:0} %)", v => { _weeksF = v; UpdateForecast(nodes); }, 200, 220);
            var nr = UiKit.HBox(left, 30, 8);
            UiKit.Label(nr, Loc.T("Name", "Name"), 14, 200);
            if (string.IsNullOrEmpty(_name)) _name = Chips.DefaultName(_type);
            UiKit.Input(nr, _name, s => _name = s ?? "", 360, 30);
            UiKit.BigButton(left, Loc.T("Entwurf starten", "Start design"), "iconHardwareCPU", () =>
            {
                double n = nodes[_node];
                string e = Chips.StartDesign(_name, _type, n, _target, ChipTech.RefDesignCost(_type, n, _target) * _budgetF, Math.Max(8, (int)Math.Round(ChipTech.RefWeeks(_type, G.YearF) * _weeksF)));
                if (e == null) { _name = ""; Tab = 1; }
                Result(e, Loc.T("Entwurf gestartet.", "Design started."));
            }, 300, 38);
            UiKit.Para(left, Tbl.Gray(Loc.T("Das Budget wird wöchentlich gezahlt. Bei 85 % folgt das Tape-out: Ein Designfehler kostet einen Respin (8–16 Wochen, neue Masken). Mehr Zielleistung bedeutet eine größere Chipfläche, also weniger Chips je Wafer und schlechtere Ausbeute.",
                                               "The budget is paid weekly. At 85% comes the tape-out: a bug forces a respin (8–16 weeks, new masks). Higher target performance means a bigger die, so fewer chips per wafer and lower yield.")), 12);

            UiKit.Header(right, Loc.T("Prognose", "Forecast"), "iconMarktforschung");
            _fc = UiKit.Para(right, "", 14);
            UiKit.Header(right, Loc.T("Einschätzung der Ingenieure", "Engineers' assessment"), "iconInfo");
            _fcNotes = UiKit.Para(right, "", 13);
            UpdateForecast(nodes);
        }

        void UpdateForecast(List<double> nodes)
        {
            if (!_fc || nodes == null || nodes.Count == 0) return;
            double n = nodes[G.Clamp(_node, 0, nodes.Count - 1)];
            double b = ChipTech.RefDesignCost(_type, n, _target) * _budgetF;
            int w = Math.Max(8, (int)Math.Round(ChipTech.RefWeeks(_type, G.YearF) * _weeksF));
            var f = Chips.Predict(_type, n, _target, b, w);
            _fc.text = Loc.T(
                $"Leistung zum Start: <b>{G.Pct(f.RelLow, 0)} – {G.Pct(f.RelHigh, 0)}</b> der Marktspitze\nFertig etwa {G.MonthName(1 + (int)((f.ReleaseYear % 1) * 12))} {(int)f.ReleaseYear}\nChipfläche {f.Area:0} mm², Ausbeute {G.Pct(f.Yield, 0)}\nStückkosten etwa <b>{G.Price(f.UnitCost)}</b>, Marktpreis etwa {G.Price(f.Price)}\nBruttomarge etwa <b>{G.Pct(f.Margin, 0)}</b>\nRisiko Respin: {G.Pct(f.Respin, 0)}\nBudget {G.MoneyShort(b)} ({G.Pct(f.BudgetRatio, 0)} des Richtwerts), Zeit {G.Weeks(w)}",
                $"Performance at launch: <b>{G.Pct(f.RelLow, 0)} – {G.Pct(f.RelHigh, 0)}</b> of the leader\nReady about {G.MonthName(1 + (int)((f.ReleaseYear % 1) * 12))} {(int)f.ReleaseYear}\nDie area {f.Area:0} mm², yield {G.Pct(f.Yield, 0)}\nUnit cost about <b>{G.Price(f.UnitCost)}</b>, market price about {G.Price(f.Price)}\nGross margin about <b>{G.Pct(f.Margin, 0)}</b>\nRespin risk: {G.Pct(f.Respin, 0)}\nBudget {G.MoneyShort(b)} ({G.Pct(f.BudgetRatio, 0)} of guide), time {G.Weeks(w)}");
            _fcNotes.text = f.Notes.Count == 0 ? Loc.T("Solider Plan.", "Solid plan.") : "• " + string.Join("\n• ", f.Notes);
        }

        // ------------------------------------------------------------------ Fertigung
        void Manufacturing(RectTransform body)
        {
            double y = G.YearF;
            var cols = UiKit.HBox(body, 250, 16);
            var left = UiKit.VBox(cols, 3, 0, 520, 0);
            var right = UiKit.VBox(cols, 5);
            UiKit.Header(left, Loc.T("Auftragsfertiger: Waferpreise", "Foundry wafer prices"), "iconProduktion2");
            var h = UiKit.HBox(left, 20, 6);
            UiKit.Label(h, "<b>" + Loc.T("Knoten", "Node") + "</b>", 12, 90); UiKit.Label(h, "<b>" + Loc.T("Wafer", "Wafer") + "</b>", 12, 100, TextAnchor.MiddleRight);
            UiKit.Label(h, "<b>" + Loc.T("Ausbeute 100 mm²", "Yield 100 mm²") + "</b>", 12, 140, TextAnchor.MiddleRight); UiKit.Label(h, "<b>" + Loc.T("Alter", "Age") + "</b>", 12, 90, TextAnchor.MiddleRight);
            foreach (var n in ChipTech.Available(y, false).OrderBy(x => x).Take(6))
            {
                var r = UiKit.HBox(left, 18, 6);
                UiKit.Label(r, ChipTech.NodeName(n), 12, 90); UiKit.Label(r, G.Price(ChipTech.WaferPrice(n, y)), 12, 100, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Pct(ChipTech.Yield(n, y, 100), 0), 12, 140, TextAnchor.MiddleRight); UiKit.Label(r, G.Weeks((int)(ChipTech.Age(n, y) * 48)), 12, 90, TextAnchor.MiddleRight);
            }
            UiKit.Label(left, Tbl.Gray(Loc.T($"Zuteilung: {G.Num(Chips.FoundryAllocWeek() * 4)} Wafer/Monat. Sie wächst mit deinen Ausgaben beim Fertiger.", $"Allocation: {G.Num(Chips.FoundryAllocWeek() * 4)} wafers/month. It grows with your foundry spending.")), 12);

            UiKit.Header(right, Loc.T("Neue Fabrik bauen", "Build a new fab"), "iconBuild");
            var nodes = ChipTech.Available(y, true).OrderByDescending(n => n).ToList();
            if (_fabNode < 0 || _fabNode >= nodes.Count) _fabNode = nodes.Count - 1;
            DropRow(right, Loc.T("Knoten", "Node"), nodes.Select(ChipTech.NodeName).ToList(), _fabNode, v => { _fabNode = v; Rebuild(); }, 140, 300);
            DropRow(right, Loc.T("Größe", "Size"), new[] { 0, 1, 2 }.Select(ChipTech.FabSizeName).ToList(), _fabSize, v => { _fabSize = v; Rebuild(); }, 140, 300);
            double fn = nodes[_fabNode];
            double cost = ChipTech.FabCost(y, _fabSize, fn);
            UiKit.Label(right, Loc.T($"Kosten {G.MoneyShort(cost)} · Bauzeit {G.Weeks(ChipTech.FabBuildWeeks(fn, y))} · Fixkosten etwa {G.MoneyShort(cost * 0.011)}/Monat · Abschreibung über 5 Jahre",
                                     $"Cost {G.MoneyShort(cost)} · build time {G.Weeks(ChipTech.FabBuildWeeks(fn, y))} · fixed costs about {G.MoneyShort(cost * 0.011)}/month · depreciated over 5 years"), 12);
            UiKit.Label(right, Tbl.Gray(Loc.T("Eigene Wafer kosten nur rund 30 % des Fertigerpreises, aber die Fixkosten laufen immer. Freie Kapazität verkaufst du an andere Chipfirmen.", "Own wafers cost only about 30% of the foundry price, but fixed costs always run. Spare capacity is sold to other chip firms.")), 12);
            var br = UiKit.HBox(right, 32, 8);
            UiKit.Input(br, _fabName, s => _fabName = s ?? "", 220, 30, Loc.T("Name (optional)", "Name (optional)"));
            UiKit.Button(br, Loc.T("Fabrik bauen", "Build fab"), () => { string e = Chips.BuildFab(fn, _fabSize, _fabName); if (e == null) _fabName = ""; Result(e, Loc.T("Bau gestartet.", "Construction started.")); }, 160, 30);

            UiKit.Separator(body);
            Tbl.Head(body, Loc.T("Fabrik", "Fab"), 180, Loc.T("Knoten", "Node"), 70, Loc.T("Status", "Status"), 150, Loc.T("Kapazität", "Capacity"), 100, Loc.T("Eigene", "Own"), 90, Loc.T("Fremd", "3rd party"), 90, Loc.T("Buchwert", "Book value"), 100, "", 320);
            UiKit.Scroll(body, out var c, 2);
            if (C.Fabs.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine eigenen Fabriken. Alle Chips kommen vom Auftragsfertiger.", "No own fabs yet. All chips come from the foundry."));
            foreach (var f in C.Fabs)
            {
                var r = Tbl.Row(c, f.Status == 1);
                Tbl.Cell(r, "<b>" + f.Name + "</b>", 180); Tbl.Cell(r, ChipTech.NodeName(f.Node), 70);
                string st = f.Status == 0 ? Loc.T($"im Bau, fertig in {G.Weeks(f.ReadyWeek - G.Now)}", $"building, ready in {G.Weeks(f.ReadyWeek - G.Now)}") : f.Status == 1 ? Tbl.Green(Loc.T("in Betrieb", "operating"))
                          : f.Status == 2 ? Loc.T($"ausgegliedert ({G.Pct(f.Stake, 0)} Anteil)", $"spun off ({G.Pct(f.Stake, 0)} stake)") : Tbl.Gray(Loc.T("stillgelegt", "closed"));
                Tbl.Cell(r, st, 150); Tbl.Cell(r, G.Num(f.Capacity), 100, true);
                Tbl.Cell(r, f.Status >= 1 ? G.Num(f.UsedWeek * 4) : "–", 90, true); Tbl.Cell(r, f.Status == 1 ? G.Num(f.ExternalWeek * 4) : "–", 90, true);
                Tbl.Cell(r, G.MoneyShort(f.Status == 2 ? Chips.FabNbv(f) * f.Stake : f.Status == 0 ? f.Cost : Chips.FabNbv(f)), 100, true);
                var ff = f;
                if (f.Status == 1)
                {
                    UiKit.Button(r, Loc.T("49 % verkaufen", "Sell 49%"), () => Result(Chips.SpinOff(ff, 0.49), Loc.T("Ausgegliedert.", "Spun off.")), 105, 24, Loc.T($"Wert etwa {G.MoneyShort(Chips.SpinValue(f))}", $"Value about {G.MoneyShort(Chips.SpinValue(f))}"));
                    UiKit.Button(r, Loc.T("85 % verkaufen", "Sell 85%"), () => Result(Chips.SpinOff(ff, 0.85), Loc.T("Ausgegliedert.", "Spun off.")), 105, 24, Loc.T($"Wert etwa {G.MoneyShort(Chips.SpinValue(f))}", $"Value about {G.MoneyShort(Chips.SpinValue(f))}"));
                }
                if (f.Status <= 1) UiKit.Button(r, Loc.T("Stilllegen", "Close"), () => Result(Chips.CloseFab(ff), Loc.T("Stillgelegt.", "Closed.")), 100, 24);
            }
        }

        // ------------------------------------------------------------------ Absatz
        void Sales(RectTransform body)
        {
            double y = G.YearF;
            UiKit.Header(body, Loc.T("PC- und Mobilmarkt", "PC and mobile market"), "iconMarketAnalyse");
            Tbl.Head(body, Loc.T("Segment", "Segment"), 200, Loc.T("Markt/Jahr", "Market/yr"), 110, Loc.T("Ø Preis", "Avg price"), 90, Loc.T("Dein Anteil", "Your share"), 100, Loc.T("Spitzenmodell", "Leading model"), 220, Loc.T("Platzhirsche", "Incumbents"), 260);
            foreach (int t in new[] { 0, 1, 2, 3 })
            {
                if (ChipTech.MarketUnits(t, y) <= 0) continue;
                var r = Tbl.Row(body);
                double share = C.Designs.Where(d => d.Type == t && d.Status == 2).Sum(d => d.Share);
                Tbl.Cell(r, ChipTech.TypeName(t), 200); Tbl.Cell(r, G.Num(ChipTech.MarketUnits(t, y)), 110, true); Tbl.Cell(r, G.Price(ChipTech.Asp(t, y)), 90, true);
                Tbl.Cell(r, share > 0.0005 ? "<b>" + G.Pct(share, 1) + "</b>" : "–", 100, true); Tbl.Cell(r, ChipTech.BestRival(t), 220); Tbl.Cell(r, Tbl.Gray(ChipTech.Incumbents(t, y)), 260);
            }

            UiKit.Header(body, Loc.T("Lieferverträge mit Konsolenherstellern", "Supply contracts with console makers"), "iconKonsoleSells");
            if (C.Contracts.Count == 0) UiKit.Label(body, Tbl.Gray(Loc.T("Noch keine. Kündigt ein NPC-Hersteller eine Konsole an, gibt es 6–18 Monate vor dem Start eine Ausschreibung, wenn du einen passenden fertigen Chip hast.", "None yet. When an NPC maker plans a console there is a tender 6–18 months before launch if you have a suitable finished chip.")), 12);
            foreach (var k in C.Contracts)
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == k.DesignId);
                var r = Tbl.Row(body, k.Active);
                Tbl.Cell(r, "<b>" + k.Platform + "</b>", 200); Tbl.Cell(r, k.Partner, 170); Tbl.Cell(r, d != null ? d.Name : "?", 160);
                Tbl.Cell(r, G.Price(k.Price) + Loc.T(" je Konsole", " per console"), 150); Tbl.Cell(r, G.Num(k.Units) + Loc.T(" Stück", " units"), 120, true);
                Tbl.Cell(r, G.MoneyShort(k.Revenue), 110, true); Tbl.Cell(r, k.Shortfall > 0 ? Tbl.Red(Loc.T($"{G.Num(k.Shortfall)} nicht geliefert", $"{G.Num(k.Shortfall)} not delivered")) : (k.Active ? "" : Tbl.Gray(Loc.T("beendet", "ended"))), 170);
            }

            UiKit.Header(body, Loc.T("Eigene Konsolen", "Own consoles"), "iconKonsolenEntwicklung");
            var finished = C.Designs.Where(d => d.Status == 2).ToList();
            var consoles = Chips.OwnConsoles().ToList();
            if (consoles.Count == 0) UiKit.Label(body, Tbl.Gray(Loc.T("Du hast noch keine eigene Konsole oder Handheld.", "You don't have an own console or handheld yet.")), 12);
            UiKit.Scroll(body, out var c, 2);
            foreach (var p in consoles)
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, "<b>" + p.GetName() + "</b>", 200);
                Tbl.Cell(r, p.isUnlocked ? Loc.T($"im Handel, {G.Num(p.units)} verkauft", $"on sale, {G.Num(p.units)} sold") : Loc.T("in Entwicklung", "in development"), 180);
                int cost = 0; try { cost = p.GetAktuellProductionsCosts(); } catch { }
                Tbl.Cell(r, Loc.T("Stückkosten ", "Unit cost ") + G.Price(cost), 150);
                var assigned = C.OwnConsoles.Where(o => o.PlatformId == p.myID).ToList();
                double sf = ConsoleChips.SalesFactor(p);
                Tbl.Cell(r, (assigned.Count == 0 ? Tbl.Gray(Loc.T("Fremdchips", "third-party chips")) : string.Join(", ", assigned.Select(o => (C.Designs.FirstOrDefault(x => x.Id == o.DesignId)?.Name ?? "?") + " (" + G.Colored((o.SavingPerUnit >= 0 ? "−" : "+") + G.Price(Math.Abs(o.SavingPerUnit)), o.SavingPerUnit) + ")")))
                    + (Math.Abs(sf - 1) > 0.004 ? "  " + G.Colored(Loc.T("Verkäufe ", "sales ") + G.Pct(sf - 1, 0, true), sf - 1) : ""), 330);
                if (finished.Count > 0)
                {
                    int pid = p.myID;
                    if (!_pick.ContainsKey(pid)) _pick[pid] = 0;
                    UiKit.Dropdown(r, finished.Select(d => d.Name + " (" + ChipTech.TypeShort(d.Type) + ")").ToList(), Math.Min(_pick[pid], finished.Count - 1), v => _pick[pid] = v, 170, 24);
                    var pp = p;
                    UiKit.Button(r, Loc.T("Einbauen", "Fit"), () => Result(Chips.AssignOwnConsole(pp, finished[Math.Min(_pick[pid], finished.Count - 1)]), Loc.T("Chip eingebaut.", "Chip fitted.")), 90, 24, Loc.T("Ersetzt den gekauften Chip dieses Typs. Ein SoC ersetzt CPU und Grafik.", "Replaces the bought chip of this type. An SoC replaces CPU and graphics."));
                    if (assigned.Count > 0) UiKit.Button(r, Loc.T("Ausbauen", "Remove"), () => { foreach (var o in assigned) Chips.Unassign(o); Rebuild(); }, 90, 24);
                }
            }
        }

        // ------------------------------------------------------------------ Lizenzen
        void Licensing(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Ab etwa 1990 lassen sich fertige CPU-, Grafik- und SoC-Designs nach dem Vorbild von ARM lizenzieren: eine Einmalzahlung plus eine Gebühr je Chip, den der Lizenznehmer verkauft. Die Einnahmen sinken, wenn das Design altert. Eigene PC-Prozessoren zahlen umgekehrt 5 % x86-Lizenzgebühr.",
                                   "From about 1990 finished CPU, graphics and SoC designs can be licensed ARM-style: an upfront payment plus a royalty for every chip the licensee sells. Income falls as the design ages. Your own PC processors in turn pay a 5% x86 royalty."), 12);
            Tbl.Head(body, Loc.T("Design", "Design"), 200, Loc.T("Lizenznehmer", "Licensee"), 180, Loc.T("Einmalzahlung", "Upfront"), 120, Loc.T("Gebühr/Chip", "Royalty/chip"), 110, Loc.T("Chips", "Chips"), 120, Loc.T("Einnahmen", "Income"), 120, Loc.T("Status", "Status"), 100);
            UiKit.Scroll(body, out var c, 2);
            foreach (var l in C.Licenses)
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == l.DesignId);
                var r = Tbl.Row(c, l.Active);
                Tbl.Cell(r, d != null ? d.Name : "?", 200); Tbl.Cell(r, l.Licensee, 180); Tbl.Cell(r, G.MoneyShort(l.Upfront), 120, true);
                Tbl.Cell(r, G.Price(l.RoyaltyPerChip), 110, true); Tbl.Cell(r, G.Num(l.Units), 120, true); Tbl.Cell(r, G.MoneyShort(l.Revenue), 120, true);
                Tbl.Cell(r, l.Active ? Tbl.Green(Loc.T("aktiv", "active")) : Tbl.Gray(Loc.T("ausgelaufen", "expired")), 100);
            }
            UiKit.Space(c, -1, 8);
            UiKit.Label(c, "<b>" + Loc.T("Lizenzierbare Designs", "Licensable designs") + "</b>", 13);
            foreach (var d in C.Designs.Where(x => x.Status == 2 && x.Type != 2 && !C.Licenses.Any(l => l.Active && l.DesignId == x.Id)))
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, d.Name, 200); Tbl.Cell(r, ChipTech.TypeShort(d.Type), 80); Tbl.Cell(r, G.Pct(ChipTech.Rel(d, G.YearF), 0) + Loc.T(" Leistung", " perf."), 120);
                Tbl.Cell(r, Loc.T("etwa ", "about ") + G.MoneyShort(Chips.LicenseUpfront(d)) + Loc.T(" vorab", " upfront"), 180);
                var dd = d;
                UiKit.Button(r, Loc.T("Lizenzieren", "License"), () => Result(Chips.License(dd), Loc.T("Lizenz vergeben.", "Licence granted.")), 130, 24);
            }
        }
    }
}
