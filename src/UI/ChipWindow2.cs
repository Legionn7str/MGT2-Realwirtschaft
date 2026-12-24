using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Halbleiterfenster, zweiter Teil (seit 1.19): Neuer Chip, Fertigung, Kunden &amp; Konsolen, Lizenzen, Team &amp; Begriffe.</summary>
    public partial class ChipWindow
    {
        // ================================================================== Neuer Chip
        int _type, _purpose = -1, _parent = -1, _node = -1, _focus; double _target = 1.0, _budgetF = 1.0, _weeksF = 1.0; string _name = ""; bool _own;
        Text _fc, _fcNotes; List<double> _nodes = new List<double>();

        void PlanSuccessor(int id)
        {
            var d = C.Designs.FirstOrDefault(x => x.Id == id); if (d == null) return;
            _type = d.Type; _parent = id; _name = Chips.NextName(d); _own = false; Go(2);
        }

        void NewDesign(RectTransform body)
        {
            double y = G.YearF; var con = Chips.Consoles();
            var types = new[] { 0, 1, 2, 3 }.Where(t => ChipTech.TypeAvailable(t, y, out _)).ToList(); if (types.Count == 0) { UiKit.NoEntry(body, Loc.T("Gerade lässt sich nichts entwerfen.", "Nothing can be designed right now.")); return; }
            if (!types.Contains(_type)) { _type = types[0]; _parent = -1; }
            if (_purpose < 0) _purpose = con.Any ? 2 : 0; if (!con.Any) _purpose = 0;
            var parents = C.Designs.Where(d => d.Type == _type && (d.Status == 2 || d.Status == 4)).OrderByDescending(d => d.Id).Take(8).ToList();
            if (_parent >= 0 && !parents.Any(p => p.Id == _parent)) _parent = -1;
            UiKit.Scroll(body, out var c, 8);
            Overdrawn(c);

            // --- drei Fragen
            var q = UiKit.HBox(c, 32, 10);
            UiKit.Label(q, "<b>" + Loc.T("Was?", "What?") + "</b>", 14, 44);
            UiKit.Dropdown(q, types.Select(ChipTech.TypeName).ToList(), types.IndexOf(_type), v => { _type = types[v]; _parent = -1; _name = ""; Rebuild(); }, 220);
            UiKit.Label(q, "<b>" + Loc.T("Wofür?", "What for?") + "</b>", 14, 58);
            UiKit.Dropdown(q, con.Any ? new[] { Loc.T("Nur PC-Markt", "PC market only"), Loc.T("Nur eigene Konsolen", "Own consoles only"), Loc.T("Beides", "Both") } : new[] { Loc.T("PC-Markt", "PC market") }, _purpose, v => { _purpose = v; Rebuild(); }, 200);
            if (parents.Count > 0)
            {
                UiKit.Label(q, "<b>" + Loc.T("Nachfolger von?", "Successor to?") + "</b>", 14, 122);
                UiKit.Dropdown(q, new[] { Loc.T("ganz neu", "all-new") }.Concat(parents.Select(p => p.Name)).ToList(), parents.FindIndex(p => p.Id == _parent) + 1, v => { _parent = v == 0 ? -1 : parents[v - 1].Id; _name = v == 0 ? "" : Chips.NextName(parents[v - 1]); Rebuild(); }, 230);
            }
            if (string.IsNullOrEmpty(_name)) _name = Chips.DefaultName(_type);
            UiKit.Label(q, "<b>" + Loc.T("Name", "Name") + "</b>", 14, 46); UiKit.Input(q, _name, s => _name = s ?? "", 200, 30);
            UiKit.Para(c, Tbl.Gray(_parent >= 0 ? Loc.T("Nachfolger: 20 % billiger, 15 % schneller und sicherer, weil dein Team die Technik schon kennt.", "Successor: 20% cheaper, 15% faster and safer because your team already knows the technology.") : Loc.T("Tipp: Wenn du schon einen Chip dieser Art hast, ist ein Nachfolger billiger und sicherer.", "Tip: if you already have a chip of this kind, a successor is cheaper and safer.")), 12);

            // --- drei Vorschläge
            var row = UiKit.HBox(c, -1, 10);
            var plans = Chips.Proposals(_type, _purpose, _parent); double best = plans.Count > 0 ? plans.Max(p => p.Total) : 0;
            foreach (var p in plans) Proposal(row, p, con, p.Total >= best - 1);

            // --- selbst einstellen
            var hb = UiKit.HBox(c, 30, 8);
            UiKit.Button(hb, _own ? Loc.T("Eigene Einstellungen ausblenden", "Hide own settings") : Loc.T("Lieber selbst einstellen", "Set it up myself"), () => { _own = !_own; Rebuild(); }, 260, 28);
            if (_own) OwnDesign(c);
        }

        void Proposal(Transform row, Chips.Plan p, Chips.Outlook con, bool best)
        {
            var b = UiKit.Panel(row, best ? Green : Neutral, 12); var pp = p; var f = p.F;
            UiKit.Label(b, "<b>" + p.Title + "</b>" + (best ? "  <color=#1E7B1E>★</color>" : ""), 16);
            UiKit.Para(b, Tbl.Gray(p.Info), 12);
            void K(string k, string v, string tip = null) => UiKit.KV(b, k, v, 150, 13, tip);
            K(Loc.T("Kostet dich", "Costs you"), "<b>" + G.MoneyShort(p.Budget) + "</b>" + Tbl.Gray(Loc.T($" über {G.Weeks(p.Weeks)}", $" over {G.Weeks(p.Weeks)}")));
            K(Loc.T("Fertig etwa", "Ready about"), When(f.ReleaseYear));
            K(Loc.T("Tempo beim Start", "Speed at launch"), "<b>" + G.Pct(f.Rel, 0) + "</b>" + Tbl.Gray(Loc.T(" des besten am Markt", " of the market's best")));
            if (_purpose != 1) K(Loc.T("Gewinn je Stück", "Profit each"), PriceC(f.Price - f.UnitCost - (_type == 0 && f.ReleaseYear >= 1982 ? f.Price * 0.05 : 0)) + Tbl.Gray($" ({G.Price(f.Price)} − {G.Price(f.UnitCost)})"));
            if (_purpose != 0 && con.Any)
            {
                K(Loc.T("Spart je Konsole", "Saves per console"), PriceC(p.SaveUnit), Loc.T("Gegenüber einem gekauften Chip.", "Compared with a bought chip."));
                K(Loc.T("Konsolenverkäufe", "Console sales"), G.Colored(G.Pct(p.PerfSales, 1, true), p.PerfSales), Loc.T("Gilt, wenn du ihn vor dem Verkaufsstart in eine neue Konsole einbaust.", "Applies if you fit it into a new console before its launch."));
            }
            K(Loc.T("Risiko Nachbesserung", "Risk of rework"), G.Pct(f.Respin, 0), Loc.T("Wahrscheinlichkeit, dass der erste Testchip nicht läuft. Dann dauert es 2–4 Monate länger und kostet etwas mehr.", "Chance that the first test chip fails. Then it takes 2–4 months longer and costs a bit more."));
            K(Loc.T("Bringt unterm Strich", "Brings in total"), "<b>" + Plus(p.Total) + "</b>", Loc.T("Vorsichtig geschätzt über etwa fünf Jahre, Entwicklungskosten schon abgezogen.", "Cautious estimate over about five years, development cost already deducted."));
            UiKit.Label(b, Tbl.Gray(ChipTech.NodeName(p.Node) + ", " + Chips.FocusName(p.Focus)), 12);
            var act = UiKit.HBox(b, 32, 6);
            UiKit.Button(act, Loc.T("So bauen", "Build this"), () => Start(pp.Node, pp.Target, pp.Budget, pp.Weeks, pp.Focus), 130, 30);
            UiKit.Button(act, Loc.T("Anpassen", "Adjust"), () => { Take(pp); _own = true; Rebuild(); }, 110, 30, Loc.T("Übernimmt den Vorschlag in die Regler darunter.", "Copies the proposal to the sliders below."));
        }

        void Take(Chips.Plan p)
        {
            _nodes = NodeList(); _node = Math.Max(0, _nodes.FindIndex(n => Math.Abs(n - p.Node) < 1e-6)); _target = p.Target; _focus = p.Focus;
            _budgetF = p.Budget / Math.Max(1, Chips.RefCost(_type, p.Node, p.Target, _parent)); _weeksF = p.Weeks / (double)Math.Max(1, Chips.RefTime(_type, G.YearF, _parent));
        }

        void Start(double node, double target, double budget, int weeks, int focus)
        {
            string e = Chips.StartDesign(_name, _type, node, target, budget, weeks, focus, _parent);
            if (e == null) { _name = ""; _parent = -1; _own = false; Tab = 1; SetPref("tab", 1); } Chips.Touch();
            Result(e, Loc.T("Dein Team legt los.", "Your team gets going."));
        }

        static List<double> NodeList() => ChipTech.Available(G.YearF, false).Union(Chips.OwnFabNodes()).Distinct().OrderByDescending(n => n).ToList();

        void OwnDesign(Transform c)
        {
            _nodes = NodeList(); if (_node < 0 || _node >= _nodes.Count) _node = _nodes.Count - 1;
            var cols = UiKit.HBox(c, -1, 16); var l = UiKit.VBox(cols, 5, 0, 700, 0); var r = UiKit.VBox(cols, 4);
            DropRow(l, Loc.T("Fertigung", "Process"), _nodes.Select((n, i) => ChipTech.NodeName(n) + (Chips.OwnFabNodes().Contains(n) ? Loc.T(" (eigene Fabrik)", " (own fab)") : i == _nodes.Count - 1 ? Loc.T(" (neueste)", " (newest)") : "")).ToList(), _node, v => { _node = v; Forecast(); }, 170, 260);
            DropRow(l, Loc.T("Schwerpunkt", "Focus"), new[] { 0, 1, 2, 3 }.Select(Chips.FocusName).ToList(), _focus, v => { _focus = v; Rebuild(); }, 170, 260);
            UiKit.Para(l, Tbl.Gray(Chips.FocusInfo(_focus)), 12);
            SliderRow(l, Loc.T("Zieltempo", "Target speed"), 0.7f, 1.4f, (float)_target, false, v => G.Pct(v, 0) + Loc.T(" des besten am Markt", " of the market's best"), v => { _target = v; Forecast(); }, 170, 240);
            SliderRow(l, Loc.T("Budget", "Budget"), Mathf.Log(0.4f), Mathf.Log(2.5f), Mathf.Log((float)G.Clamp(_budgetF, 0.4, 2.5)), false, v => G.MoneyShort(Chips.RefCost(_type, _nodes[_node], _target, _parent) * Math.Exp(v)), v => { _budgetF = Math.Exp(v); Forecast(); }, 170, 240);
            SliderRow(l, Loc.T("Zeit", "Time"), 0.6f, 1.6f, (float)G.Clamp(_weeksF, 0.6, 1.6), false, v => G.Weeks((int)Math.Round(Chips.RefTime(_type, G.YearF, _parent) * v)), v => { _weeksF = v; Forecast(); }, 170, 240);
            UiKit.Button(l, Loc.T("So bauen", "Build this"), () => { double n = _nodes[_node]; Start(n, _target, Chips.RefCost(_type, n, _target, _parent) * _budgetF, Math.Max(8, (int)Math.Round(Chips.RefTime(_type, G.YearF, _parent) * _weeksF)), _focus); }, 170, 32);
            UiKit.Header(r, Loc.T("Was dabei herauskommt", "What you get"), "iconMarktforschung");
            _fc = UiKit.Para(r, "", 14); _fcNotes = UiKit.Para(r, "", 12); Forecast();
        }

        void Forecast()
        {
            if (!_fc || _nodes.Count == 0) return;
            double n = _nodes[G.Clamp(_node, 0, _nodes.Count - 1)], b = Chips.RefCost(_type, n, _target, _parent) * _budgetF; int w = Math.Max(8, (int)Math.Round(Chips.RefTime(_type, G.YearF, _parent) * _weeksF));
            var p = Chips.Evaluate(_type, _purpose, n, _target, _budgetF, _weeksF, _focus, _parent, Chips.Consoles()); var f = p.F;
            _fc.text = Loc.T(
                $"Tempo beim Start: <b>{G.Pct(f.RelLow, 0)} – {G.Pct(f.RelHigh, 0)}</b> des besten am Markt\nFertig etwa <b>{When(f.ReleaseYear)}</b>\nVon 100 gefertigten Chips funktionieren etwa {f.Yield * 100:0}\nHerstellung <b>{G.Price(f.UnitCost)}</b>, Verkaufspreis etwa {G.Price(f.Price)}\nRisiko einer Nachbesserung: {G.Pct(f.Respin, 0)}\nBringt unterm Strich etwa <b>{Plus(p.Total)}</b>",
                $"Speed at launch: <b>{G.Pct(f.RelLow, 0)} – {G.Pct(f.RelHigh, 0)}</b> of the market's best\nReady about <b>{When(f.ReleaseYear)}</b>\nAbout {f.Yield * 100:0} of 100 chips made will work\nProduction <b>{G.Price(f.UnitCost)}</b>, selling price about {G.Price(f.Price)}\nRisk of rework: {G.Pct(f.Respin, 0)}\nBrings about <b>{Plus(p.Total)}</b> in total");
            _fcNotes.text = f.Notes.Count == 0 ? Loc.T("Solider Plan.", "Solid plan.") : "• " + string.Join("\n• ", f.Notes);
        }

        // ================================================================== Fertigung
        double _fabNodeNm = -1; int _fabSize; string _fabName = "";
        void Manufacturing(RectTransform body)
        {
            double y = G.YearF; var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 620, 0); var r = UiKit.ScrollCol(cols);

            // --- Fahrplan
            UiKit.Header(l, Loc.T("Wann kommt welche Fertigung?", "Which process arrives when?"), "iconAbgabetermin");
            UiKit.Para(l, Tbl.Gray(Loc.T("Kleinere Zahl heißt: feinere Technik, schnellere und kleinere Chips. Du bekommst eine Meldung, sobald eine neue da ist, und einen Hinweis ein Jahr vorher.", "A smaller number means finer technology, faster and smaller chips. You get a message as soon as a new one is here, and a heads-up a year before.")), 12);
            var h = UiKit.HBox(l, 20, 6); foreach (var (t, w) in new[] { (Loc.T("Fertigung", "Process"), 86f), (Loc.T("ab", "from"), 56f), (Loc.T("Stand", "Status"), 176f), (Loc.T("Preis je Scheibe", "Price per disc"), 112f), (Loc.T("Zum Vergleich", "For comparison"), -1f) }) UiKit.Label(h, "<b>" + t + "</b>", 12, w);
            var road = Chips.Roadmap(); int cur = road.FindIndex(n => n.Newest); bool full = Pref("road", 0) == 1;
            foreach (var n in road.Where((n, i) => full || i >= cur - 2 && i <= cur + 5))
            {
                var row = UiKit.Row(l, 26, null, n.Newest, null, n.Newest ? Green : n.Next ? Yellow : (Color?)null);
                UiKit.Label(row, (n.Newest ? "<b>" : "") + ChipTech.NodeName(n.Node) + (n.Newest ? "</b>" : ""), 13, 86); UiKit.Label(row, n.Year.ToString(), 13, 56);
                string st = n.Blocked ? Tbl.Red(Loc.T("für dich gesperrt", "not open to you")) : n.Newest ? Loc.T("neueste Technik", "newest technology") : n.Here ? Loc.T("verfügbar", "available") : n.WeeksLeft < 48 ? Loc.T($"kommt in {Math.Max(1, n.WeeksLeft / 4)} Monaten", $"arrives in {Math.Max(1, n.WeeksLeft / 4)} months") : Loc.T($"kommt in {n.WeeksLeft / 48.0:0.#} Jahren", $"arrives in {n.WeeksLeft / 48.0:0.#} years");
                UiKit.Label(row, st + (n.Mine > 0 ? Tbl.Gray(Loc.T($" · {n.Mine} deiner Chips", $" · {n.Mine} of your chips")) : ""), 12, 176); UiKit.Label(row, (n.Here ? "" : "~") + G.Price(n.Wafer), 12, 112); UiKit.Label(row, Tbl.Gray(n.Use), 12, -1);
            }
            UiKit.Button(l, full ? Loc.T("Nur die nächsten zeigen", "Show only the next ones") : Loc.T("Alle Jahre zeigen", "Show all years"), () => { SetPref("road", full ? 0 : 1); Rebuild(); }, 200, 26);

            // --- Auftragsfertiger
            UiKit.Header(l, Loc.T("Dein Auftragsfertiger", "Your foundry"), "iconProduktion2");
            double alloc = Chips.FoundryAllocWeek(), use = C.WafersWeek;
            var br = UiKit.HBox(l, 24, 8); UiKit.Label(br, Loc.T("Ausgelastet", "In use"), 13, 110); UiKit.Bar(br, (float)(alloc > 0 ? use / alloc : 0), use > alloc * 0.95 ? new Color(0.9f, 0.45f, 0.3f) : new Color(0.35f, 0.65f, 0.95f), $"{G.Num(use * 4)} / {G.Num(alloc * 4)} " + Loc.T("Scheiben im Monat", "discs a month"), 330, 20);
            if (C.ShortageWeek > 1) UiKit.Para(l, Tbl.Red(Loc.T($"Letzte Woche konnten {G.Num(C.ShortageWeek)} Chips nicht geliefert werden, weil die Scheiben nicht reichten.", $"Last week {G.Num(C.ShortageWeek)} chips couldn't be delivered because there weren't enough discs.")), 12);
            UiKit.Para(l, Tbl.Gray(Loc.T("Je mehr du dort ausgibst, desto mehr Scheiben teilt er dir zu.", "The more you spend there, the more discs it allocates to you.") + (y < 1987 ? Loc.T(" Vor 1987 gibt es nur teure Restplätze bei großen Herstellern (60 % Aufschlag).", " Before 1987 there are only expensive spare slots at big makers (60% surcharge).") : "")), 12);
            if (ChipTech.Shortage(y)) UiKit.Para(l, Tbl.Red(Loc.T("Chipkrise: 30 % weniger Scheiben, 15 % höhere Preise.", "Chip shortage: 30% fewer discs, 15% higher prices.")), 12);

            // --- Fabrikrechner
            UiKit.Header(r, Loc.T("Lohnt sich eine eigene Fabrik?", "Does an own fab pay off?"), "iconBuild");
            var nodes = ChipTech.Available(y, true).OrderBy(n => n).ToList(); int ni = nodes.FindIndex(n => Math.Abs(n - _fabNodeNm) < 1e-6);
            if (ni < 0) { ni = Math.Max(0, nodes.FindIndex(n => Chips.WafersMonth(n) == nodes.Max(Chips.WafersMonth))); _fabNodeNm = nodes[ni]; }
            DropRow(r, Loc.T("Fertigung", "Process"), nodes.Select(n => ChipTech.NodeName(n) + Tbl.Gray(Loc.T($"  du brauchst {G.Num(Chips.WafersMonth(n))} Scheiben/Monat", $"  you need {G.Num(Chips.WafersMonth(n))} discs/month"))).ToList(), ni, v => { _fabNodeNm = nodes[v]; Rebuild(); }, 110, 400);
            var cs = new[] { 0, 1, 2 }.Select(s => Chips.CheckFab(_fabNodeNm, s)).ToList();
            void T(string name, Func<Chips.FabCase, string> v, bool bold = false, string tip = null) { var row = UiKit.HBox(r, 22, 4); UiKit.Label(row, bold ? "<b>" + name + "</b>" : name, 13, -1); foreach (var f in cs) UiKit.Label(row, bold ? "<b>" + v(f) + "</b>" : v(f), 13, 118, TextAnchor.MiddleRight); if (tip != null) UiKit.Tooltip(row.gameObject, tip); }
            string[] sn = { Loc.T("klein", "small"), Loc.T("mittel", "medium"), Loc.T("riesig", "huge") };
            T("", f => Tbl.Gray(sn[f.Size])); T(Loc.T("Baukosten", "Building cost"), f => G.MoneyShort(f.Cost)); T(Loc.T("Scheiben im Monat", "Discs a month"), f => G.Num(f.Capacity));
            T(Loc.T("Du sparst beim Fertiger", "You save at the foundry"), f => Money(f.SavedMonth), false, Loc.T("Pro Monat. Eigene Scheiben kosten nur etwa 30 % des Einkaufspreises.", "Per month. Own discs cost only about 30% of the purchase price."));
            T(Loc.T("Aufträge anderer Firmen", "Orders from other firms"), f => Money(f.ExternMonth), false, Loc.T("Pro Monat. Freie Plätze verkaufst du an andere. Dieser Markt ist vor 1990 noch winzig.", "Per month. You sell spare capacity to others. This market is still tiny before 1990."));
            T(Loc.T("Laufende Kosten", "Running costs"), f => Money(-f.Fixed)); UiKit.Separator(r);
            T(Loc.T("Bleibt im Monat", "Left per month"), f => Money(f.Net), true); T(Loc.T("Bezahlt nach", "Paid off after"), f => f.Payback > 0 ? (f.Payback < 6 ? Tbl.Green($"{f.Payback:0.0} ") : $"{f.Payback:0.0} ") + Loc.T("Jahren", "years") : Tbl.Red(Loc.T("nie", "never")), true, Loc.T("Rechnet ein, dass deine Chips nach und nach in neuere Fertigung wandern.", "Takes into account that your chips gradually move on to newer processes."));
            var best = cs.Where(f => f.Payback > 0).OrderBy(f => f.Payback).FirstOrDefault();
            UiKit.Para(r, best == null ? Tbl.Red(Loc.T("Nein, gerade nicht: Du brauchst dafür zu wenige Scheiben.", "No, not right now: you need too few discs.")) : best.Payback < 6 ? Tbl.Green(Loc.T($"Ja, die Größe „{sn[best.Size]}“ rechnet sich.", $"Yes, size \"{sn[best.Size]}\" pays off.")) : Loc.T("Nur wenn du viel wächst. Bis dahin ist der Auftragsfertiger günstiger.", "Only if you grow a lot. Until then the foundry is cheaper."), 13);
            DropRow(r, Loc.T("Größe", "Size"), new[] { 0, 1, 2 }.Select(ChipTech.FabSizeName).ToList(), _fabSize, v => { _fabSize = v; Rebuild(); }, 110, 300);
            var bl = UiKit.HBox(r, 32, 8); UiKit.Input(bl, _fabName, s => _fabName = s ?? "", 220, 30, Loc.T("Name (optional)", "Name (optional)")); var sel = cs[_fabSize];
            UiKit.Button(bl, Loc.T($"Fabrik bauen ({G.MoneyShort(sel.Cost)})", $"Build fab ({G.MoneyShort(sel.Cost)})"), () => { string e = Chips.BuildFab(sel.Node, sel.Size, _fabName); if (e == null) _fabName = ""; Chips.Touch(); Result(e, Loc.T("Der Bau beginnt.", "Construction begins.")); }, 240, 30, Loc.T($"Bauzeit {G.Weeks(sel.Weeks)}. Du bezahlst über die Bauzeit verteilt.", $"Construction takes {G.Weeks(sel.Weeks)}. You pay spread over that time."));

            // --- eigene Fabriken
            UiKit.Header(r, Loc.T($"Deine Fabriken ({C.Fabs.Count(f => f.Status != 3)})", $"Your fabs ({C.Fabs.Count(f => f.Status != 3)})"), "iconGebaeude");
            if (!C.Fabs.Any(f => f.Status != 3)) UiKit.Para(r, Tbl.Gray(Loc.T("Noch keine. Alle Chips kommen vom Auftragsfertiger.", "None yet. All chips come from the foundry.")), 13);
            foreach (var f in C.Fabs.Where(f => f.Status != 3))
            {
                var ff = f; double net = f.Status == 1 ? Chips.FabMonth(f) : 0; var p = UiKit.Panel(r, f.Status == 1 ? LightColor(net > 0 ? 2 : 0) : Neutral, 10);
                UiKit.Label(p, "<b>" + f.Name + "</b>" + Tbl.Gray("  " + ChipTech.NodeName(f.Node)) + "   " + (f.Status == 0 ? Loc.T($"im Bau, fertig in {G.Weeks(f.ReadyWeek - G.Now)}", $"being built, ready in {G.Weeks(f.ReadyWeek - G.Now)}") : f.Status == 2 ? Loc.T($"ausgegliedert, dir gehören {G.Pct(f.Stake, 0)}", $"spun off, you own {G.Pct(f.Stake, 0)}") : Loc.T("bringt ", "brings ") + Plus(net) + Loc.T(" im Monat", " a month")), 13);
                if (f.Status == 1) UiKit.Para(p, Tbl.Gray(Loc.T($"Auslastung: {G.Pct((f.UsedWeek + f.ExternalWeek) * 4 / Math.Max(1, f.Capacity), 0)}, davon eigene Chips {G.Pct(f.UsedWeek * 4 / Math.Max(1, f.Capacity), 0)}. Restwert {G.MoneyShort(Chips.FabNbv(f))}.", $"Utilisation: {G.Pct((f.UsedWeek + f.ExternalWeek) * 4 / Math.Max(1, f.Capacity), 0)}, own chips {G.Pct(f.UsedWeek * 4 / Math.Max(1, f.Capacity), 0)}. Remaining value {G.MoneyShort(Chips.FabNbv(f))}.")), 12);
                var a = UiKit.HBox(p, 28, 6);
                if (f.Status == 1) foreach (double s in new[] { 0.49, 0.85 }) { double sl = s; UiKit.Button(a, Loc.T($"{sl * 100:0} % verkaufen (+{G.MoneyShort(Chips.SpinValue(f) * sl)})", $"Sell {sl * 100:0}% (+{G.MoneyShort(Chips.SpinValue(f) * sl)})"), () => Result(Chips.SpinOff(ff, sl), Loc.T("Ausgegliedert.", "Spun off.")), 210, 26, Loc.T("Deine Chips werden dort weiter gefertigt, etwas günstiger als am Markt.", "Your chips are still made there, slightly cheaper than on the market.")); }
                if (f.Status <= 1) Confirm2(a, "fab" + f.Id, Loc.T("Schließen", "Close"), () => { string e = Chips.CloseFab(ff); Chips.Touch(); Result(e, Loc.T("Stillgelegt.", "Closed.")); }, 100, Loc.T("Der Restwert wird abgeschrieben.", "The remaining value is written off."));
            }
        }

        // ================================================================== Kunden & Konsolen
        int _offerChip = -1, _offerTier = 1; readonly Dictionary<int, int> _pick = new Dictionary<int, int>();
        void Sales(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1); var l = UiKit.ScrollCol(cols, 620, 0); var r = UiKit.ScrollCol(cols);
            var fin = C.Designs.Where(d => d.Status == 2).OrderByDescending(d => d.Score).ToList();

            // --- eigene Konsolen
            UiKit.Header(l, Loc.T("Deine Konsolen", "Your consoles"), "iconKonsolenEntwicklung");
            var consoles = Chips.OwnConsoles().ToList();
            if (consoles.Count == 0) UiKit.Para(l, Tbl.Gray(Loc.T("Du hast noch keine eigene Konsole. Eigene Chips machen sie später billiger und schneller.", "You don't have an own console yet. Own chips will make it cheaper and faster later.")), 13);
            foreach (var p in consoles)
            {
                var pp = p; int pid = p.myID, cost = 0; try { cost = p.GetAktuellProductionsCosts(); } catch { }
                var mine = C.OwnConsoles.Where(o => o.PlatformId == pid).ToList(); double save = mine.Sum(o => o.SavingPerUnit), total = mine.Sum(o => o.Saving), sf = ConsoleChips.SalesFactor(p);
                var b = UiKit.Panel(l, mine.Count > 0 ? Green : Yellow, 10);
                UiKit.Label(b, "<b>" + p.GetName() + "</b>" + Tbl.Gray(p.isUnlocked ? Loc.T($"   {G.Num(p.units)} verkauft", $"   {G.Num(p.units)} sold") : Loc.T("   in Entwicklung", "   in development")), 14);
                if (p.isUnlocked) UiKit.Para(b, Loc.T($"Herstellung {G.Price(cost)} je Konsole", $"Production {G.Price(cost)} per console") + (save > 0.5 ? Loc.T($" statt {G.Price(cost + save)}. Das hat dir schon {Plus(total)} gebracht.", $" instead of {G.Price(cost + save)}. That has already brought you {Plus(total)}.") : ".") + (Math.Abs(sf - 1) > 0.004 ? " " + Loc.T("Verkäufe durch schnelle Chips: ", "Sales thanks to fast chips: ") + G.Colored(G.Pct(sf - 1, 0, true), sf - 1) : ""), 12);
                foreach (int slot in new[] { 0, 1, 2 })
                {
                    var o = mine.FirstOrDefault(x => x.Slot == slot || x.Slot == 3 && slot <= 1); var d = o != null ? C.Designs.FirstOrDefault(x => x.Id == o.DesignId) : null;
                    var row = UiKit.HBox(b, 24, 6); UiKit.Label(row, ChipTech.TypeShort(slot) + ":", 12, 56);
                    UiKit.Label(row, d != null ? "<b>" + d.Name + "</b>" + (p.isUnlocked ? Tbl.Gray(Loc.T(" spart ", " saves ")) + PriceC(o.SavingPerUnit) : "") : Tbl.Gray(Loc.T("gekaufter Chip", "bought chip")), 12, -1);
                    var fit = fin.Where(x => x.Type == slot || x.Type == 3 && slot == 0).Where(x => d == null || x.Id != d.Id).ToList(); if (fit.Count == 0) continue;
                    var opts = new List<string> { Loc.T("Einbauen …", "Fit …") }; opts.AddRange(fit.Select(x => x.Name + Tbl.Gray($"  {G.Price(Chips.UnitCost(x))}, {G.Pct(ChipTech.Rel(x, G.YearF), 0)}")));
                    UiKit.Dropdown(row, opts, 0, v => { if (v > 0) { string e = Chips.AssignOwnConsole(pp, fit[v - 1]); Chips.Touch(); Result(e, Loc.T("Chip eingebaut.", "Chip fitted.")); } }, 230, 24);
                    if (o != null) { var oo = o; UiKit.Button(row, "✕", () => { Chips.Unassign(oo); Chips.Touch(); Rebuild(); }, 28, 24, Loc.T("Wieder gekaufte Chips verwenden", "Use bought chips again")); }
                }
            }
            UiKit.Para(l, Tbl.Gray(Loc.T("In Konsolen, die schon im Handel sind, zählt nur der Preis des Chips. Bei neuen Konsolen zählt auch sein Tempo: Wähle ihn am besten gleich in der Konsolenentwicklung.", "In consoles already on sale only the chip's price matters. For new consoles its speed counts too: best pick it right in console development.")), 12);

            // --- laufende Verträge
            var con = C.Contracts.Where(k => k.Active).ToList(); UiKit.Header(l, Loc.T($"Laufende Lieferverträge ({con.Count})", $"Running supply contracts ({con.Count})"), "iconPublishingOfferVertrag");
            if (con.Count == 0) UiKit.Para(l, Tbl.Gray(Loc.T("Noch keiner. Rechts kannst du Kunden ansprechen.", "None yet. You can approach customers on the right.")), 13);
            foreach (var k in con)
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == k.DesignId); double per = d == null ? 0 : k.Price * (k.Kind == 1 && d.Type == 0 && G.YearF >= 1982 ? 0.95 : 1) - Chips.UnitCost(d);
                UiKit.Para(l, $"<b>{(k.Kind == 1 ? k.Partner : k.Platform)}</b> – {d?.Name}: {G.Price(k.Price)} {Loc.T("je Stück, Gewinn", "each, profit")} {PriceC(per)}. {Loc.T("Bisher", "So far")} {G.MoneyShort(k.Revenue)}" + (k.Kind == 1 ? Loc.T($", bis {G.MonthYear(k.UntilWeek)}", $", until {G.MonthYear(k.UntilWeek)}") : "") + (k.Shortfall > 0 ? Tbl.Red(Loc.T($", {G.Num(k.Shortfall)} Stück nicht geliefert", $", {G.Num(k.Shortfall)} units not delivered")) : ""), 12);
            }

            // --- Kunden ansprechen
            UiKit.Header(r, Loc.T("Neue Kunden ansprechen", "Approach new customers"), "iconPublisher");
            if (fin.Count == 0) { UiKit.Para(r, Tbl.Gray(Loc.T("Dafür brauchst du zuerst einen fertigen Chip.", "You need a finished chip for this first.")), 13); return; }
            if (!fin.Any(d => d.Id == _offerChip)) _offerChip = fin.OrderByDescending(d => ChipTech.Rel(d, G.YearF)).First().Id; var ch = fin.First(d => d.Id == _offerChip);
            var top = UiKit.HBox(r, 30, 8);
            UiKit.Dropdown(top, fin.Select(d => d.Name + Tbl.Gray($"  {ChipTech.TypeShort(d.Type)}, {G.Pct(ChipTech.Rel(d, G.YearF), 0)}")).ToList(), fin.IndexOf(ch), v => { _offerChip = fin[v].Id; Rebuild(); }, 270);
            UiKit.Dropdown(top, new[] { Loc.T("Kampfpreis", "Aggressive price"), Loc.T("Fairer Preis", "Fair price"), Loc.T("Selbstbewusster Preis", "Confident price") }, _offerTier, v => { _offerTier = v; Rebuild(); }, 210);
            UiKit.Para(r, Tbl.Gray(Loc.T($"Ein Versuch kostet {G.MoneyShort(Chips.PitchCost())} für Muster und Reisen. Nach einer Absage kannst du es in sechs Monaten wieder versuchen. Lieferst du weniger als vereinbart, zahlst du Strafe.", $"An attempt costs {G.MoneyShort(Chips.PitchCost())} for samples and travel. After a rejection you can try again in six months. If you deliver less than agreed you pay a penalty.")), 12);
            int shown = -1;
            foreach (var c in Chips.Customers())
            {
                if (c.Kind != shown) { shown = c.Kind; UiKit.Label(r, "<b>" + (c.Kind == 0 ? Loc.T("Kommende Konsolen anderer Hersteller", "Upcoming consoles from other makers") : Loc.T("PC-Hersteller", "PC makers")) + "</b>", 13); }
                if (c.Kind == 1 && ch.Type == 2) { UiKit.Para(r, Tbl.Gray(Loc.T("PC-Hersteller kaufen Soundchips nicht direkt.", "PC makers don't buy sound chips directly.")), 12); break; }
                var cc = c; var o = Chips.MakeOffer(c, ch, _offerTier); var row = UiKit.Row(r, 40, null, false, null, o.Block != null ? (Color?)null : o.Chance >= 0.4 ? Green : o.Chance >= 0.2 ? Yellow : (Color?)null);
                UiKit.Label(row, "<b>" + c.Name + "</b>\n" + Tbl.Gray(c.What), 12, -1);
                if (o.Block != null) { UiKit.Label(row, Tbl.Gray(o.Block), 12, 330); continue; }
                UiKit.Label(row, Loc.T($"Chance {G.Pct(o.Chance, 0)}\n", $"Chance {G.Pct(o.Chance, 0)}\n") + Tbl.Gray(G.Price(o.Price) + Loc.T(" je Stück", " each")), 12, 112);
                UiKit.Label(row, Loc.T("etwa ", "about ") + Plus(o.Year) + "\n" + Tbl.Gray(Loc.T("im Jahr", "a year")), 12, 126);
                UiKit.Button(row, Loc.T("Anbieten", "Offer"), () => { string e = Chips.PitchTo(cc, ch, _offerTier, out bool won); Chips.Touch(); if (e == null && !won) e = Loc.T($"{cc.Name} hat abgelehnt.", $"{cc.Name} declined."); Result(e, Loc.T($"{cc.Name} hat unterschrieben!", $"{cc.Name} has signed!")); }, 92, 28);
            }
        }

        // ================================================================== Lizenzen
        void Licensing(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Deine Entwürfe an andere vermieten", "Renting your designs to others"), "iconLizenz");
            UiKit.Para(c, Loc.T("Ab etwa 1990 zahlen andere Firmen dafür, deinen Entwurf in eigenen Geräten zu benutzen: einmal sofort und dann einen kleinen Betrag je Chip. Du selbst musst nichts herstellen, und deine eigenen Verkäufe leiden nicht.", "From about 1990 other companies pay to use your design in their devices: once at the start and then a small amount per chip. You don't have to make anything, and your own sales don't suffer."), 13);
            var free = C.Designs.Where(x => x.Status == 2 && x.Type != 2 && !C.Licenses.Any(l => l.Active && l.DesignId == x.Id)).ToList();
            if (G.YearF < 1990) UiKit.Para(c, Tbl.Gray(Loc.T($"Dieser Markt entsteht erst in etwa {1990 - G.Year} Jahr(en).", $"This market only appears in about {1990 - G.Year} year(s).")), 13);
            else foreach (var d in free)
            {
                var dd = d; double rel = ChipTech.Rel(d, G.YearF); var r = UiKit.Row(c, 30);
                UiKit.Label(r, "<b>" + d.Name + "</b>", 13, 240); UiKit.Label(r, Tbl.Gray(ChipTech.TypeName(d.Type) + ", " + G.Pct(rel, 0)), 12, 240); UiKit.Label(r, Loc.T("bringt sofort etwa ", "brings at once about ") + Plus(Chips.LicenseUpfront(d) * G.Clamp(rel, 0.6, 1.3)), 13, -1);
                var bt = UiKit.Button(r, Loc.T("Lizenzieren", "License"), () => { string e = Chips.License(dd); Chips.Touch(); Result(e, Loc.T("Lizenz vergeben.", "Licence granted.")); }, 130, 26); UiKit.SetInteractable(bt, rel >= 0.6);
            }
            UiKit.Header(c, Loc.T($"Vergebene Lizenzen ({C.Licenses.Count})", $"Licences granted ({C.Licenses.Count})"), "iconLizenzBuch");
            if (C.Licenses.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine.", "None yet.")), 13);
            foreach (var x in C.Licenses.AsEnumerable().Reverse())
            {
                var d = C.Designs.FirstOrDefault(q => q.Id == x.DesignId); var r = Tbl.Row(c, x.Active);
                Tbl.Cell(r, d?.Name ?? "?", 240); Tbl.Cell(r, x.Licensee, 220); Tbl.Cell(r, Loc.T($"sofort {G.MoneyShort(x.Upfront)}", $"upfront {G.MoneyShort(x.Upfront)}"), 170); Tbl.Cell(r, Loc.T("insgesamt ", "in total ") + Plus(x.Revenue), 190); Tbl.Cell(r, x.Active ? Tbl.Green(Loc.T("läuft", "running")) : Tbl.Gray(Loc.T("ausgelaufen", "expired")), 120);
            }
        }

        // ================================================================== Team & Begriffe
        void Team(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1); var l = UiKit.ScrollCol(cols, 640, 0); var r = UiKit.ScrollCol(cols); var ch = C.Chief;
            UiKit.Header(l, Loc.T("Dein Entwicklungsteam", "Your development team"), "iconPersonal");
            var br = UiKit.HBox(l, 24, 8); UiKit.Label(br, Loc.T("Erfahrung", "Experience"), 13, 130); UiKit.Bar(br, (float)(C.Skill / 100), new Color(0.35f, 0.65f, 0.95f), $"{C.Skill:0} / 100", 260, 20);
            UiKit.Para(l, Tbl.Gray(Loc.T($"Wächst mit jedem fertigen Chip ({C.Completed} bisher). Erfahrene Teams bauen schnellere Chips mit weniger Fehlern.", $"Grows with every finished chip ({C.Completed} so far). Experienced teams build faster chips with fewer bugs.")), 12);
            var b2 = UiKit.HBox(l, 24, 8); UiKit.Label(b2, Loc.T("Bekanntheit", "Brand"), 13, 130); UiKit.Bar(b2, (float)C.Brand, new Color(0.45f, 0.75f, 0.45f), G.Pct(C.Brand, 0), 260, 20);
            UiKit.Para(l, Tbl.Gray(Loc.T("Wächst, solange du am PC-Markt verkaufst. Bekannte Marken verkaufen mehr und gewinnen leichter Kunden.", "Grows as long as you sell on the PC market. Well-known brands sell more and win customers more easily.")), 12);
            UiKit.KV(l, Loc.T("Teamkosten im Monat", "Team cost a month"), G.MoneyShort(Chips.StaffMonthly() + ch.Salary), 200);

            UiKit.Header(l, Loc.T("Chefentwickler", "Chief architect"), "iconLeitenderDesigner");
            if (ch.Name != "")
            {
                var p = UiKit.Panel(l, Green, 12); UiKit.Label(p, "<b>" + ch.Name + "</b>" + Tbl.Gray(Loc.T($"   Können {ch.Skill:0}, Fachgebiet: {Chips.SpecName(ch.Type)}", $"   skill {ch.Skill:0}, field: {Chips.SpecName(ch.Type)}")), 15);
                UiKit.Para(p, string.Join("   ", new[] { 0, 1, 2, 3 }.Where(t => ChipTech.TypeAvailable(t, G.YearF, out _)).Select(t => ChipTech.TypeShort(t) + " " + G.Colored(G.Pct(Chips.ChiefPerf(t) - 1, 1, true), 1))), 13);
                UiKit.Para(p, Tbl.Gray(Loc.T($"{G.MoneyShort(ch.Salary)} im Monat, seit {G.MonthYear(ch.Since)}", $"{G.MoneyShort(ch.Salary)} a month, since {G.MonthYear(ch.Since)}")), 12);
                var a = UiKit.HBox(p, 28, 6); Confirm2(a, "chief", Loc.T("Entlassen", "Dismiss"), () => { Chips.FireChief(); Chips.Touch(); Rebuild(); }, 110, Loc.T("Kostet zwei Monatsgehälter.", "Costs two months' salary."));
            }
            else UiKit.Para(l, Tbl.Gray(Loc.T("Noch niemand. Ein guter Kopf macht alle neuen Chips schneller, senkt das Risiko und bringt dem Team mehr bei. Im eigenen Fachgebiet wirkt er voll, sonst zur Hälfte.", "Nobody yet. A good mind makes all new chips faster, lowers the risk and teaches the team more. In their own field they have full effect, otherwise half.")), 12);
            UiKit.Label(l, "<b>" + Loc.T($"Dieses Jahr zu haben ({G.Year})", $"Available this year ({G.Year})") + "</b>", 13);
            foreach (var c in Chips.ChiefCandidates())
            {
                var cc = c; var row = UiKit.Row(l, 34); UiKit.Label(row, "<b>" + c.Name + "</b>\n" + Tbl.Gray(Chips.SpecName(c.Type)), 12, -1); UiKit.Label(row, Loc.T($"Können {c.Skill:0}", $"skill {c.Skill:0}") + "\n" + Tbl.Green("+" + G.Pct(Chips.ChiefPreview(c), 1)) + Tbl.Gray(Loc.T(" Tempo", " speed")), 12, 110);
                UiKit.Label(row, G.MoneyShort(Chips.ChiefSalary(c.Skill)) + "\n" + Tbl.Gray(Loc.T("im Monat", "a month")), 12, 100, TextAnchor.MiddleRight); UiKit.Button(row, Loc.T("Einstellen", "Hire"), () => { string e = Chips.HireChief(cc); Chips.Touch(); Result(e, Loc.T($"{cc.Name} fängt an.", $"{cc.Name} starts.")); }, 104, 28, Loc.T("Dazu kommt eine Antrittsprämie von drei Monatsgehältern.", "Plus a signing bonus of three months' salary."));
            }

            // --- Begriffe
            UiKit.Header(r, Loc.T("Der Weg eines Chips", "The life of a chip"), "iconInfo"); StepsSmall(r);
            UiKit.Header(r, Loc.T("Was bedeutet das?", "What does that mean?"), "iconHelpTooltip");
            void B(string w, string t) => UiKit.Para(r, "<b>" + w + "</b>: " + t, 13);
            B(Loc.T("Fertigung (1,5 µm, 90 nm …)", "Process (1.5 µm, 90 nm …)"), Loc.T("Wie fein die Leitungen auf dem Chip sind. Kleiner ist moderner: schnellere und kleinere Chips, aber teurer zu entwickeln.", "How fine the lines on the chip are. Smaller is more modern: faster and smaller chips, but costlier to develop."));
            B(Loc.T("Siliziumscheibe (Wafer)", "Silicon disc (wafer)"), Loc.T("Darauf werden viele Chips auf einmal hergestellt und dann ausgesägt. Du bezahlst pro Scheibe, deshalb sind kleine Chips billiger.", "Many chips are made on it at once and then cut out. You pay per disc, so small chips are cheaper."));
            B(Loc.T("Ausbeute", "Yield"), Loc.T("Wie viele Chips einer Scheibe funktionieren. Große Chips und ganz neue Fertigung haben mehr Ausschuss.", "How many chips on a disc work. Big chips and brand-new processes have more waste."));
            B(Loc.T("Testchip (Tape-out)", "Test chip (tape-out)"), Loc.T("Das erste echte Muster kurz vor Schluss. Läuft es nicht, folgt eine Nachbesserung (Respin).", "The first real sample shortly before the end. If it doesn't work, a rework (respin) follows."));
            B(Loc.T("Auftragsfertiger (Foundry)", "Foundry"), Loc.T("Eine Firma, die deine Chips herstellt. Sie teilt dir nur eine begrenzte Zahl Scheiben zu.", "A company that makes your chips. It only allocates a limited number of discs to you."));
            B(Loc.T("Marktspitze", "Market leader"), Loc.T("Der schnellste Chip, den man kaufen kann. Prozessoren werden etwa alle zwei Jahre doppelt so schnell, Grafikchips noch schneller. Deshalb fällt dein Chip im Vergleich jedes Jahr zurück.", "The fastest chip money can buy. Processors double in speed about every two years, graphics chips even faster. That's why your chip falls behind every year."));
            B(Loc.T("Verkleinern", "Shrinking"), Loc.T("Derselbe Chip in neuerer Fertigung. Gleiches Tempo, aber billiger, und fast ohne Risiko.", "The same chip in a newer process. Same speed, but cheaper, and almost without risk."));
            B(Loc.T("x86-Gebühr", "x86 royalty"), Loc.T("5 % vom Verkaufspreis jedes PC-Prozessors für die nötigen Patente. In deinen Kosten schon enthalten.", "5% of the selling price of every PC processor for the necessary patents. Already included in your costs."));
        }
    }
}
