using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// Halbleitersparte (seit 1.19 neu aufgebaut): Lohnt es sich?, Meine Chips, Neuer Chip, Fertigung, Kunden &amp; Konsolen, Lizenzen,
    /// Team &amp; Begriffe. Zweiter Teil in ChipWindow2.cs.
    /// </summary>
    public partial class ChipWindow : ModWindow
    {
        protected override string Title => Founded ? C.Name + " – " + Loc.T("Halbleiter", "Semiconductors") : Loc.T("Halbleiter", "Semiconductors");
        protected override string IconName => "iconHardwareCPU";
        protected override Vector2 Size => new Vector2(1320, 850);
        static ChipState C => State.S.X.Chip;
        static bool Founded { get { try { return Chips.Founded; } catch { return false; } } }
        string _divName = "";

        static readonly Color Green = new Color(0.86f, 0.95f, 0.84f), Yellow = new Color(1f, 0.95f, 0.78f), Red = new Color(1f, 0.87f, 0.83f), Neutral = new Color(0.95f, 0.96f, 0.98f), Blue = new Color(0.84f, 0.92f, 1f);
        static Color LightColor(int l) => l == 2 ? Green : l == 1 ? Yellow : Red;
        static string Dot(int l) => l == 2 ? "<color=#2E9E2E>●</color> " : l == 1 ? "<color=#D09000>●</color> " : "<color=#C03020>●</color> ";
        static string Money(double v) => G.Colored(G.MoneyShort(v), v);
        static string Plus(double v) => G.Colored((v >= 0 ? "+" : "−") + G.MoneyShort(Math.Abs(v)), v);
        static string PriceC(double v) => G.Colored((v < 0 ? "−" : "") + G.Price(Math.Abs(v)), v);
        static string When(double year) => year < 0 ? "–" : G.MonthName(1 + (int)((year % 1) * 12)) + " " + (int)year;
        static string TypeIcon(int t) => t == 1 ? "iconHardwareGPU" : t == 2 ? "iconHardwareSound" : "iconHardwareCPU";
        void Go(int tab) { Tab = tab; SetPref("tab", tab); Rebuild(); }

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Chips.Value) { UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert (Systeme/Halbleiter).", "Disabled in config (Systeme/Halbleiter).")), 14); return; }
            if (!C.Founded) { Founding(body); return; }
            Chips.EnsureBooks();
            if (Tab < 0 || Tab > 6) Tab = 0;
            TabBar(body, new[] { Loc.T("Lohnt es sich?", "Does it pay?"), Loc.T("Meine Chips", "My chips"), Loc.T("Neuer Chip", "New chip"), Loc.T("Fertigung", "Manufacturing"), Loc.T("Kunden & Konsolen", "Customers & consoles"), Loc.T("Lizenzen", "Licensing"), Loc.T("Team & Begriffe", "Team & terms") });
            switch (Tab)
            {
                case 0: Overview(body); break;
                case 1: ChipList(body); break;
                case 2: NewDesign(body); break;
                case 3: Manufacturing(body); break;
                case 4: Sales(body); break;
                case 5: Licensing(body); break;
                default: Team(body); break;
            }
        }

        // ================================================================== Gründung
        void Founding(RectTransform body)
        {
            UiKit.Header(body, Loc.T("Eigene Halbleitersparte gründen", "Found a semiconductor division"), "iconHardwareCPU");
            UiKit.Para(body, Loc.T("Mit einer Chipsparte entwirfst du eigene Prozessoren, Grafik- und Soundchips. Sie bringt auf drei Wegen Geld: Du verkaufst die Chips an PC-Käufer, du baust sie in deine eigenen Konsolen ein (dann kostet jede Konsole weniger) oder du belieferst andere Hersteller. Gefertigt wird bei einem Auftragsfertiger, später auf Wunsch in deiner eigenen Fabrik.",
                "A chip division lets you design your own processors, graphics and sound chips. It earns money in three ways: you sell the chips to PC buyers, you put them into your own consoles (then every console costs less) or you supply other makers. A foundry makes them, later your own fab if you like."), 14);
            Steps(body);
            var r = UiKit.HBox(body, 30, 8);
            UiKit.Label(r, Loc.T("Name der Sparte", "Division name"), 14, 200);
            if (string.IsNullOrEmpty(_divName)) _divName = G.CompanyName + " Semiconductor";
            UiKit.Input(r, _divName, s => _divName = s ?? "", 360, 30);
            UiKit.KV(body, Loc.T("Gründungskosten", "Founding cost"), "<b>" + G.MoneyShort(Chips.FoundCost()) + "</b>", 200);
            UiKit.KV(body, Loc.T("Grundteam pro Monat", "Core team per month"), G.MoneyShort(Chips.StaffMonthly()), 200);
            UiKit.Para(body, Tbl.Gray(Loc.T("Rechne damit, dass die ersten zwei Jahre Geld kosten: Der erste Chip muss erst entwickelt werden.", "Expect the first two years to cost money: the first chip has to be developed first.")), 13);
            UiKit.BigButton(body, Loc.T("Halbleitersparte gründen", "Found semiconductor division"), "iconHardwareCPU", () => Result(Chips.Found(_divName), Loc.T("Sparte gegründet.", "Division founded.")), 340, 40);
        }

        /// <summary>Konto im Minus: Was geht trotzdem noch, und wie lange?</summary>
        static void Overdrawn(Transform parent)
        {
            if (G.Money >= 0 || G.UnlimitedMoney) return;
            double room = Math.Max(0, G.Room), left = Math.Max(0, Bank.CurrentLimit() - G.M.kredit); int m = G.MonthsToBankruptcy;
            var b = UiKit.Panel(parent, room > 0 ? Yellow : Red, 10);
            UiKit.Para(b, "<b>" + Loc.T($"Dein Konto ist mit {G.MoneyShort(-G.Money)} im Minus.", $"Your account is overdrawn by {G.MoneyShort(-G.Money)}.") + "</b> " + (room > 0 ? Loc.T($"Du kannst trotzdem entwickeln: Aus deinem Kreditrahmen sind noch {G.MoneyShort(room)} frei. Budgets werden Woche für Woche bezahlt.", $"You can still develop: {G.MoneyShort(room)} of your credit line is still available. Budgets are paid week by week.") : Loc.T("Dein Kreditrahmen ist ausgeschöpft. Neue Budgets gehen erst wieder, wenn Geld hereinkommt.", "Your credit line is used up. New budgets are only possible once money comes in.")), 13);
            if (m >= 0) UiKit.Para(b, Tbl.Red(Loc.T($"Bleibt das Konto noch {m} Monate im Minus, ist die Firma pleite.", $"If the account stays negative for {m} more months, the company is bankrupt.")) + (left + G.Money > 0 ? " " + Loc.T("Unter Finanzen → Bank kannst du den Kontokorrent abrufen. Dann bist du wieder im Plus und der Zähler stoppt, kostet aber Zinsen.", "Under Finance → Bank you can draw on the overdraft. Then you are back in the black and the countdown stops, but it costs interest.") : ""), 12);
        }

        /// <summary>Der Weg eines Chips in vier Bildern.</summary>
        static void Steps(Transform parent)
        {
            var row = UiKit.HBox(parent, -1, 6);
            void Box(string n, string title, string text, Color c) { var b = UiKit.Panel(row, c, 8); UiKit.Label(b, "<b>" + n + " " + title + "</b>", 13); UiKit.Para(b, text, 12); }
            Box("1", Loc.T("Entwerfen", "Design"), Loc.T("Dein Team entwickelt 1–2 Jahre. Kostet jede Woche Geld.", "Your team develops for 1–2 years. Costs money every week."), Blue);
            Box("2", Loc.T("Testchip", "Test chip"), Loc.T("Läuft das erste Muster nicht, wird nachgebessert: 2–4 Monate mehr.", "If the first sample fails it is reworked: 2–4 more months."), Yellow);
            Box("3", Loc.T("Fertigen", "Make"), Loc.T("Viele Chips liegen auf einer Siliziumscheibe. Kleine Chips sind billiger.", "Many chips sit on one silicon disc. Small chips are cheaper."), Neutral);
            Box("4", Loc.T("Verdienen", "Earn"), Loc.T("Verkaufen, in eigene Konsolen einbauen oder andere beliefern.", "Sell, fit into own consoles or supply others."), Green);
        }

        // ================================================================== Lohnt es sich?
        void Overview(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 660, 0); var r = UiKit.ScrollCol(cols);
            Overdrawn(r);
            var books = Chips.Books(); string verdict = Chips.Verdict(out int light);
            var box = UiKit.Panel(l, LightColor(light), 12);
            UiKit.Para(box, "<b>" + verdict + "</b>", 15);
            double save = books.Sum(b => b.Save), outside = books.Sum(b => b.Out);
            if (books.Count > 0) UiKit.Para(box, Loc.T($"Davon stecken {Plus(outside)} in deiner Bilanz und {Plus(save)} in billigeren Konsolen.", $"Of that {Plus(outside)} show in your books and {Plus(save)} in cheaper consoles."), 13);

            // --- Woher es kommt: dieses Jahr, letztes Jahr, seit Gründung
            UiKit.Header(l, Loc.T("Woher das Geld kommt und wohin es geht", "Where the money comes from and goes"), "iconFinanzverlauf");
            void Line(string name, double a, double b, double c, bool bold = false, string tip = null)
            {
                var row = UiKit.HBox(l, 21, 4); string B(string s) => bold ? "<b>" + s + "</b>" : s;
                UiKit.Label(row, B(name), 13, -1); foreach (double v in new[] { a, b, c }) UiKit.Label(row, Math.Abs(v) < 1 ? Tbl.Gray("–") : B(Money(v)), 13, 112, TextAnchor.MiddleRight);
                if (tip != null) UiKit.Tooltip(row.gameObject, tip);
            }
            var h = UiKit.HBox(l, 20, 4); UiKit.Label(h, "", 12, -1);
            foreach (var t in new[] { G.Year + Loc.T(" bisher", " so far"), (G.Year - 1).ToString(), Loc.T("seit Gründung", "since founding") }) UiKit.Label(h, Tbl.Gray(t), 12, 112, TextAnchor.MiddleRight);
            var fl = Chips.Flows();
            foreach (var f in fl.Where(f => f.Key != "save").OrderByDescending(f => f.All)) Line(f.Name, f.Now, f.Last, f.All);
            UiKit.Separator(l);
            double S(Func<Chips.Flow, double> g, bool withSave) => fl.Where(f => withSave || f.Key != "save").Sum(g);
            Line(Loc.T("Ergebnis in deiner Bilanz", "Result in your books"), S(f => f.Now, false), S(f => f.Last, false), S(f => f.All, false), true);
            var sv = fl.FirstOrDefault(f => f.Key == "save");
            if (sv != null) Line("+ " + sv.Name, sv.Now, sv.Last, sv.All, false, Loc.T("Ein eigener Chip ist billiger als ein gekaufter. Dieser Vorteil steckt in den niedrigeren Herstellkosten deiner Konsolen und taucht deshalb nicht bei den Halbleitern auf.", "An own chip is cheaper than a bought one. This benefit is hidden in the lower production cost of your consoles and therefore doesn't show under semiconductors."));
            Line(Loc.T("Unterm Strich", "All in all"), S(f => f.Now, true), S(f => f.Last, true), S(f => f.All, true), true);
            double nbv = C.Fabs.Where(f => f.Status <= 1).Sum(f => f.Status == 0 ? f.Cost : Chips.FabNbv(f));
            if (nbv > 0) UiKit.Para(l, Tbl.Gray(Loc.T($"Deine Fabriken sind außerdem noch {G.MoneyShort(nbv)} wert. Der Bau zählt nicht als Ausgabe, sondern Jahr für Jahr als Wertverlust.", $"Your fabs are also still worth {G.MoneyShort(nbv)}. Building them doesn't count as an expense but as wear year by year.")), 12);

            // --- Verlauf
            var done = books.Where(b => !b.Live || books.Count == 1).ToList();
            if (books.Count >= 2) UiKit.LineChart(l, books.Select(b => (float)b.Sum).ToList(), 630, 170, UiKit.Blue, Loc.T("Aufgelaufen seit der Gründung (blau mit, grün ohne Ersparnis)", "Accumulated since founding (blue with, green without savings)"), books.Select(b => (float)b.SumOut).ToList(), UiKit.Green, books.First().Y.ToString(), books.Last().Y.ToString(), v => G.MoneyShort(v));
            UiKit.Header(l, Loc.T("Jahr für Jahr", "Year by year"), "iconFinanzJahr");
            var th = UiKit.HBox(l, 20, 4); int[] w = { 54, 90, 90, 90, 96, 90, 96 }; string[] tn = { Loc.T("Jahr", "Year"), Loc.T("Einnahmen", "Income"), Loc.T("Ausgaben", "Expenses"), Loc.T("Bilanz", "Books"), Loc.T("Ersparnis", "Savings"), Loc.T("Jahr gesamt", "Year total"), Loc.T("aufgelaufen", "accumulated") };
            for (int i = 0; i < tn.Length; i++) UiKit.Label(th, "<b>" + tn[i] + "</b>", 12, w[i], i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            foreach (var b in books.AsEnumerable().Reverse())
            {
                var row = UiKit.HBox(l, 20, 4); string[] v = { b.Y + (b.Live ? "*" : ""), G.MoneyShort(b.Rev), G.MoneyShort(b.Cost), Money(b.Out), Math.Abs(b.Save) < 1 ? "–" : Money(b.Save) + (b.Est ? "°" : ""), "<b>" + Money(b.Net) + "</b>", Money(b.Sum) };
                for (int i = 0; i < v.Length; i++) UiKit.Label(row, v[i], 12, w[i], i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            UiKit.Para(l, Tbl.Gray(Loc.T("* läuft noch.", "* still running.") + (books.Any(b => b.Est && b.Save != 0) ? Loc.T("  ° nachträglich auf die Jahre verteilt, die Gesamtsumme stimmt genau.", "  ° split across the years afterwards, the total is exact.") : "")), 12);

            // --- rechts: Empfehlungen
            Tips(r);
            Pipeline(r);
            UiKit.Header(r, Loc.T("Der Weg eines Chips", "The life of a chip"), "iconInfo"); StepsSmall(r);
        }

        static void StepsSmall(Transform r)
        {
            UiKit.Para(r, Loc.T("<b>Entwerfen</b> (1–2 Jahre) → <b>Testchip</b> (klappt er nicht, dauert es 2–4 Monate länger) → <b>Fertigen</b> (beim Auftragsfertiger oder in eigener Fabrik) → <b>Verdienen</b> (PC-Markt, eigene Konsolen, andere Hersteller). Chips veralten schnell: Nach zwei bis drei Jahren braucht jeder einen Nachfolger.",
                "<b>Design</b> (1–2 years) → <b>test chip</b> (if it fails, 2–4 more months) → <b>make</b> (at a foundry or in an own fab) → <b>earn</b> (PC market, own consoles, other makers). Chips age quickly: after two to three years each needs a successor."), 12);
        }

        void Tips(Transform r)
        {
            UiKit.Header(r, Loc.T("Was du jetzt tun kannst", "What you can do now"), "iconNewAufgaben");
            var tips = Chips.Tips();
            if (tips.Count == 0) { UiKit.Para(r, Tbl.Gray(Loc.T("Alles gut eingestellt. Mehr ist gerade nicht herauszuholen.", "Everything is well set. There is nothing more to gain right now.")), 13); return; }
            bool all = Pref("alltips", 0) == 1;
            foreach (var t in all ? tips : tips.Take(6).ToList())
            {
                var tt = t; var p = UiKit.Panel(r, Neutral, 10); var row = UiKit.HBox(p, 34, 8);
                UiKit.Label(row, "<b>" + t.Text + "</b>", 13, -1);
                if (t.Month >= 1) UiKit.Label(row, (t.Rough ? Loc.T("etwa ", "about ") : "") + Plus(t.Month) + "\n" + Tbl.Gray(Loc.T("im Monat", "a month")), 12, 112, TextAnchor.MiddleRight);
                UiKit.Button(row, t.Button, () => DoTip(tt), 138, 28);
                UiKit.Para(p, Tbl.Gray(t.Why), 12);
            }
            if (tips.Count > 6) UiKit.Button(r, all ? Loc.T("Nur die wichtigsten zeigen", "Show only the most important") : Loc.T($"Alle {tips.Count} Vorschläge zeigen", $"Show all {tips.Count} suggestions"), () => { SetPref("alltips", all ? 0 : 1); Rebuild(); }, 260, 26);
            UiKit.Para(r, Tbl.Gray(Loc.T("Ausgerechnet mit denselben Formeln wie im Spiel. Werte mit „etwa“ hängen auch vom Glück ab.", "Calculated with the same formulas as the game. Values with \"about\" also depend on luck.")), 12);
        }

        void DoTip(Chips.Tip t)
        {
            if (t.Do != null) { string e = t.Do(); Chips.Touch(); Result(e, Loc.T("Erledigt.", "Done.")); return; }
            if (t.Goto.StartsWith("design:")) { int id = int.Parse(t.Goto.Substring(7)); if (id >= 0) PlanSuccessor(id); else Go(2); return; }
            if (t.Goto.StartsWith("fab:")) { double.TryParse(t.Goto.Substring(4), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double n); _fabNodeNm = n; _fabSize = 0; Go(3); return; }
            Go(t.Goto == "customers" ? 4 : t.Goto == "team" ? 6 : 0);
        }

        /// <summary>Laufende Entwürfe mit Fortschritt.</summary>
        void Pipeline(Transform r)
        {
            var l = C.Designs.Where(d => d.Status <= 1).OrderBy(d => d.StartWeek + d.Weeks + d.ExtraWeeks).ToList(); if (l.Count == 0) return;
            UiKit.Header(r, Loc.T("In Entwicklung", "In development"), "iconDevelopment");
            foreach (var d in l) DesignRow(r, d);
        }

        void DesignRow(Transform r, ChipDesign d)
        {
            var dd = d; int end = d.StartWeek + d.Weeks + d.ExtraWeeks; double p = Chips.Progress(d);
            var row = UiKit.HBox(r, 30, 8);
            UiKit.Icon(row, UiKit.Sprite(TypeIcon(d.Type)), 22);
            UiKit.Label(row, "<b>" + d.Name + "</b>\n" + Tbl.Gray(d.Shrink ? Loc.T("verkleinerte Fassung", "shrunk version") : Loc.T($"erwartet {G.Pct(ChipTech.Rel(d, end / 48.0), 0)} Leistung", $"expected {G.Pct(ChipTech.Rel(d, end / 48.0), 0)} performance")), 12, -1);
            UiKit.Bar(row, (float)p, d.Status == 1 ? new Color(0.9f, 0.55f, 0.3f) : new Color(0.35f, 0.65f, 0.95f), d.Status == 1 ? Loc.T("wird nachgebessert", "being reworked") : d.TapedOut ? Loc.T("Testchip läuft", "test chip works") : Loc.T($"Entwurf {p * 100:0} %", $"design {p * 100:0}%"), 150, 20);
            UiKit.Label(row, Loc.T("fertig ", "done ") + G.MonthYear(end), 12, 112);
            Confirm2(row, "cancel" + d.Id, Loc.T("Abbrechen", "Cancel"), () => { Chips.Cancel(dd); Chips.Touch(); Rebuild(); }, 96, Loc.T($"Die ausgegebenen {G.MoneyShort(d.Spent)} sind dann verloren.", $"The {G.MoneyShort(d.Spent)} spent would be lost."));
        }

        string _confirm = "";
        /// <summary>Knopf, der beim ersten Klick nachfragt.</summary>
        void Confirm2(Transform row, string key, string text, Action act, float w, string tip)
        {
            bool ask = _confirm == key;
            UiKit.Button(row, ask ? Loc.T("Wirklich?", "Really?") : text, () => { if (!ask) { _confirm = key; Rebuild(); return; } _confirm = ""; act(); }, w, 26, tip);
        }

        // ================================================================== Meine Chips
        int _rivalType = -1;
        void ChipList(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 850, 0, 8); var r = UiKit.ScrollCol(cols);
            var act = C.Designs.Where(d => d.Status == 2).Select(Chips.Check).OrderByDescending(h => h.Month).ToList();
            UiKit.Header(l, Loc.T($"Im Einsatz ({act.Count})", $"In use ({act.Count})"), "iconHardwareCPU");
            if (act.Count == 0) UiKit.NoEntry(l, Loc.T("Noch keine fertigen Chips. Im Reiter „Neuer Chip“ bekommst du drei fertige Vorschläge.", "No finished chips yet. The \"New chip\" tab gives you three ready-made proposals."));
            foreach (var h in act) Card(l, h);
            var dev = C.Designs.Where(d => d.Status <= 1).ToList();
            if (dev.Count > 0) { UiKit.Header(l, Loc.T($"In Entwicklung ({dev.Count})", $"In development ({dev.Count})"), "iconDevelopment"); foreach (var d in dev) DesignRow(l, d); }
            var old = C.Designs.Where(d => d.Status == 4).OrderByDescending(d => d.Id).ToList();
            if (old.Count > 0)
            {
                UiKit.Header(l, Loc.T($"Frühere Chips ({old.Count})", $"Former chips ({old.Count})"), "iconArchiv");
                foreach (var d in old) { var row = UiKit.HBox(l, 20, 6); UiKit.Label(row, d.Name, 12, 220); UiKit.Label(row, Tbl.Gray(ChipTech.TypeShort(d.Type) + ", " + ChipTech.NodeName(d.Node)), 12, 130); UiKit.Label(row, Loc.T("hat unterm Strich ", "brought in total ") + Plus(Chips.Life(d)) + Loc.T(" gebracht", ""), 12, -1); }
            }

            // --- Konkurrenz
            var types = new[] { 0, 1, 2, 3 }.Where(t => ChipTech.MarketUnits(t, G.YearF) > 0).ToList();
            if (!types.Contains(_rivalType)) _rivalType = act.Count > 0 && types.Contains(act[0].D.Type) ? act[0].D.Type : types.FirstOrDefault();
            UiKit.Header(r, Loc.T("Wie gut sind deine Chips?", "How good are your chips?"), "iconMarketAnalyse");
            UiKit.Dropdown(UiKit.HBox(r, 30, 8), types.Select(ChipTech.TypeName).ToList(), Math.Max(0, types.IndexOf(_rivalType)), v => { _rivalType = types[v]; Rebuild(); }, 260);
            UiKit.Para(r, Tbl.Gray(Loc.T("100 % ist der schnellste Chip am Markt.", "100% is the fastest chip on the market.")), 12);
            foreach (var x in Chips.Rivals(_rivalType))
            {
                var row = UiKit.HBox(r, 24, 6);
                UiKit.Label(row, x.Mine ? "<b>" + x.Name + "</b>" : x.Name, 12, -1);
                UiKit.Bar(row, (float)Math.Min(1, x.Rel / 1.6), x.Mine ? new Color(0.30f, 0.70f, 0.35f) : new Color(0.62f, 0.68f, 0.76f), G.Pct(x.Rel, 0), 150, 18);
                UiKit.Label(row, Tbl.Gray(x.Year.ToString()), 12, 40, TextAnchor.MiddleRight);
            }
            UiKit.Para(r, Tbl.Gray(Loc.T("Starke Konkurrenten: ", "Strong rivals: ") + ChipTech.Incumbents(_rivalType, G.YearF)), 12);
            UiKit.Para(r, Loc.T($"Weltmarkt: {G.Num(ChipTech.MarketUnits(_rivalType, G.YearF))} Stück im Jahr zu etwa {G.Price(ChipTech.Asp(_rivalType, G.YearF))}. Dein Anteil: {G.Pct(C.Designs.Where(d => d.Type == _rivalType && d.Status == 2).Sum(d => d.Share), 1)}.", $"World market: {G.Num(ChipTech.MarketUnits(_rivalType, G.YearF))} units a year at about {G.Price(ChipTech.Asp(_rivalType, G.YearF))}. Your share: {G.Pct(C.Designs.Where(d => d.Type == _rivalType && d.Status == 2).Sum(d => d.Share), 1)}."), 12);
        }

        /// <summary>Steckbrief eines Chips: was er kostet, bringt, wo er steckt und was zu tun ist.</summary>
        void Card(Transform l, Chips.Health h)
        {
            var d = h.D; var p = UiKit.Panel(l, LightColor(h.Light), 12);
            var top = UiKit.HBox(p, 28, 8);
            UiKit.Icon(top, UiKit.Sprite(TypeIcon(d.Type)), 26);
            UiKit.Label(top, "<b>" + d.Name + "</b>" + Tbl.Gray("   " + ChipTech.TypeName(d.Type) + ", " + ChipTech.NodeName(d.Node) + (d.Focus > 0 ? ", " + Chips.FocusName(d.Focus) : "") + (d.Gen > 1 ? Loc.T($", {d.Gen}. Generation", $", generation {d.Gen}") : "")), 15, -1);
            UiKit.Label(top, "<b>" + Plus(h.Month) + "</b> " + Loc.T("im Monat", "a month"), 14, 190, TextAnchor.MiddleRight);
            UiKit.Para(p, Dot(h.Light) + "<b>" + h.Text + "</b>", 13);
            var cols = UiKit.HBox(p, -1, 12);
            var a = UiKit.VBox(cols, 1, 0, 290, 0); var b = UiKit.VBox(cols, 1, 0, 290, 0); var c = UiKit.VBox(cols, 1);
            UiKit.Label(a, Tbl.Gray(Loc.T("Ein Chip am PC-Markt", "One chip on the PC market")), 12);
            UiKit.Label(a, Loc.T($"{G.Price(h.Price)} Preis − {G.Price(h.Cost)} Kosten", $"{G.Price(h.Price)} price − {G.Price(h.Cost)} cost"), 13);
            UiKit.Label(a, "= <b>" + PriceC(h.Unit) + "</b> " + Loc.T("Gewinn je Stück", "profit each"), 13);
            UiKit.Label(b, Tbl.Gray(Loc.T("Tempo gegen den besten am Markt", "Speed against the market's best")), 12);
            UiKit.Label(b, "<b>" + G.Pct(h.Rel, 0) + "</b>" + Tbl.Gray(Loc.T($", in einem Jahr noch {G.Pct(Chips.RelNextYear(d), 0)}", $", {G.Pct(Chips.RelNextYear(d), 0)} in a year")), 13);
            UiKit.Label(b, h.UntilYear < 0 ? Tbl.Red(Loc.T("verdient am PC-Markt nichts mehr", "earns nothing on the PC market anymore")) : Tbl.Gray(Loc.T($"lohnt sich am PC-Markt bis etwa {When(h.UntilYear)}", $"worthwhile on the PC market until about {When(h.UntilYear)}")), 12);
            UiKit.Label(c, Tbl.Gray(Loc.T("Bisher unterm Strich", "All in all so far")), 12);
            UiKit.Label(c, "<b>" + Plus(h.Life) + "</b>", 14);
            UiKit.Label(c, Tbl.Gray(Loc.T($"Entwicklung {G.MoneyShort(d.Spent)}", $"development {G.MoneyShort(d.Spent)}") + (h.Life > 0 ? Loc.T(", längst bezahlt", ", long paid off") : "")), 12);
            if (h.Uses.Count > 0) UiKit.Para(p, "• " + string.Join("\n• ", h.Uses), 12);
            if (d.Lineup) UiKit.Para(p, Tbl.Gray(Loc.T("Modelle: ", "Models: ") + string.Join(", ", Chips.Models(d).Select(m => m.Key + " " + G.Price(m.Value)))), 12);

            var act = UiKit.HBox(p, 28, 6); var dd = d;
            UiKit.Dropdown(act, new[] { 0, 1, 2 }.Select(i => Loc.T("Preis: ", "Price: ") + ChipTech.TierName(i)).ToList(), d.PriceTier, v => { dd.PriceTier = v; Chips.Touch(); Rebuild(); }, 170, 26);
            UiKit.Button(act, d.PcMarket ? Loc.T("Vom PC-Markt nehmen", "Take off PC market") : Loc.T("Am PC-Markt verkaufen", "Sell on PC market"), () => { dd.PcMarket = !dd.PcMarket; Chips.Touch(); Rebuild(); }, 168, 26);
            UiKit.Button(act, Loc.T("Nachfolger planen", "Plan successor"), () => PlanSuccessor(dd.Id), 142, 26, Loc.T("20 % billiger und 15 % schneller zu entwickeln als ein ganz neuer Chip, dazu sicherer.", "20% cheaper and 15% faster to develop than an all-new chip, and safer."));
            Confirm2(act, "retire" + d.Id, Loc.T("Einstellen", "Discontinue"), () => { Chips.Retire(dd); Chips.Touch(); Rebuild(); }, 100, Loc.T("Der Chip wird nicht mehr verkauft und aus deinen Konsolen ausgebaut.", "The chip is no longer sold and is removed from your consoles."));
            var sh = Chips.PlanShrink(d); var fabs = C.Fabs.Where(f => (f.Status == 1 || f.Status == 2) && Math.Abs(f.Node - d.Node) < 1e-6).ToList();
            if (sh == null && !Chips.CanLineup(d, out _) && fabs.Count == 0) return;
            act = UiKit.HBox(p, 28, 6);
            if (sh != null) UiKit.Button(act, Loc.T($"Verkleinern ({G.MoneyShort(sh.Budget)})", $"Shrink ({G.MoneyShort(sh.Budget)})"), () => { string e = Chips.StartShrink(dd); Chips.Touch(); Result(e, Loc.T("Die verkleinerte Fassung ist in Arbeit.", "The shrunk version is in the works.")); }, 162, 26,
                Loc.T($"Gleiche Leistung in {ChipTech.NodeName(sh.Node)}: {G.Price(sh.CostNew)} statt {G.Price(sh.CostNow)} je Stück, fertig in {G.Weeks(sh.Weeks)}. Über zwei Jahre {(sh.Gain >= 0 ? "+" : "−")}{G.MoneyShort(Math.Abs(sh.Gain))}. Ersetzt den alten Chip überall.", $"Same performance in {ChipTech.NodeName(sh.Node)}: {G.Price(sh.CostNew)} instead of {G.Price(sh.CostNow)} each, done in {G.Weeks(sh.Weeks)}. {(sh.Gain >= 0 ? "+" : "−")}{G.MoneyShort(Math.Abs(sh.Gain))} over two years. Replaces the old chip everywhere."));
            if (Chips.CanLineup(d, out _)) UiKit.Button(act, Loc.T($"3 Modelle ({G.MoneyShort(Chips.LineupCost(d))})", $"3 models ({G.MoneyShort(Chips.LineupCost(d))})"), () => { string e = Chips.StartLineup(dd); Chips.Touch(); Result(e, Loc.T("Die Modellreihe ist im Handel.", "The model range is on sale.")); }, 140, 26,
                Loc.T("Aus einem Chip werden drei Modelle: Die besten verkaufst du teurer, teilweise defekte billiger statt sie wegzuwerfen. Bringt mehr Käufer und weniger Abfall.", "One chip becomes three models: you sell the best at a premium and partly defective ones cheaply instead of scrapping them. More buyers, less waste."));
            if (fabs.Count > 0) UiKit.Dropdown(act, new[] { Loc.T("Auftragsfertiger", "Foundry") }.Concat(fabs.Select(f => f.Name)).ToList(), fabs.FindIndex(f => f.Id == d.FabId) + 1, v => Result(Chips.SetSource(dd, v == 0 ? -1 : fabs[v - 1].Id), Loc.T("Fertigung umgestellt.", "Source switched.")), 150, 26);
        }
    }
}
