using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Halbleiter zum Verstehen (seit 1.19): Abrechnung über alle Jahre samt Ersparnis in eigenen Konsolen, Zustand jedes Chips,
    /// Empfehlungen mit ausgerechneter Wirkung, Entwurfsvorschläge, Chip-Familien, Modellreihen, Chefentwickler, Kundenansprache
    /// und Fabrikrechner. Alle Vorhersagen benutzen dieselben Formeln wie der Wochentakt.
    /// </summary>
    public static partial class Chips
    {
        static double MonthsOf(int weeks) => weeks / 4.0;

        // ================================================================== Verkauf am PC-Markt
        /// <summary>Teildefekte Chips als kleineres Modell verkaufen: Bei der Modellreihe landet weniger im Müll.</summary>
        static double Salvage(ChipDesign d, double y) => d.Lineup ? 1 + Math.Min(0.2, 0.5 * (1 - ChipTech.Yield(d.Node, y, d.Area))) : 1;
        static double Dies(ChipDesign d, double y, bool pc) => ChipTech.GoodDies(d.Node, y, d.Area) * (pc ? Salvage(d, y) : 1);
        public static double PcPrice(ChipDesign d, double y) => ChipTech.Price(d, y) * (d.Focus == 2 && y >= 1992 ? 1.04 : 1);
        /// <summary>Alles, was ein am PC-Markt verkaufter Chip kostet: Herstellung, Gehäuse, Vertrieb und x86-Gebühr.</summary>
        public static double PcCost(ChipDesign d, double y) => WaferCost(d, y) / Dies(d, y, true) + ChipTech.PackTest(d.Type, y) + ChipTech.Overhead(d.Type, y) + (d.Type == 0 && y >= 1982 ? PcPrice(d, y) * 0.05 : 0);
        public static double PcUnit(ChipDesign d, double y) => PcPrice(d, y) - PcCost(d, y);
        public static double PcWeek(ChipDesign d) => d.Status == 2 && d.PcMarket ? ChipTech.MarketUnits(d.Type, G.YearF) / 48.0 * d.Share * Macro.Current : 0;

        /// <summary>Gewinn im Monat, der sich mit dieser Einstellung am PC-Markt einpendelt.</summary>
        static double PcMonth(ChipDesign d, int tier, bool lineup)
        {
            double y = G.YearF; var t = d.Copy(); t.PriceTier = tier; t.Lineup = lineup;
            double s = ChipTech.TargetShare(t, y, C.Brand);
            if (C.Designs.Any(x => x != d && x.Status == 2 && x.Type == d.Type && x.PcMarket && ChipTech.TargetShare(x, y, C.Brand) > s)) s *= 0.3;
            return ChipTech.MarketUnits(d.Type, y) / 12.0 * s * Macro.Current * PcUnit(t, y);
        }

        // ================================================================== Eigene Konsolen
        static double ConsoleWeek(platformScript p)
        {
            double a = C.OwnConsoles.Where(o => o.PlatformId == p.myID).Select(o => o.UnitsAvg).DefaultIfEmpty(0).Max();
            if (a <= 0 && p.isUnlocked && p.sellsPerWeek != null && p.sellsPerWeek.Length > 0) a = p.sellsPerWeek.Take(4).Average(v => (double)v);
            return a;
        }
        static double ConsoleBase(platformScript p) { _inBase = true; try { return p.GetAktuellProductionsCosts(); } catch { return 0; } finally { _inBase = false; } }

        public class Outlook { public double Units, Base, Margin; public bool Any, Handheld; public string Names = ""; }
        /// <summary>Womit eine neue Konsole rechnen kann: Jahresverkauf, Herstellkosten und Gewinn je Stück deiner Konsolen.</summary>
        public static Outlook Consoles()
        {
            var o = new Outlook(); double w = 0; var names = new List<string>();
            foreach (var p in OwnConsoles())
            {
                double u = p.isUnlocked ? ConsoleWeek(p) * 48 : 0, weight = Math.Max(1, u), b = ConsoleBase(p);
                if (p.isUnlocked) { o.Units += u; double cost = b; try { cost = p.GetAktuellProductionsCosts(); } catch { } o.Margin += Math.Max(0, p.verkaufspreis - cost) * weight; }
                o.Base += b * weight; w += weight; o.Any = true; o.Handheld |= p.typ == 2; names.Add(p.GetName());
            }
            // Jede verkaufte Konsole bringt später Spiele- und Lizenzumsatz: mindestens 10 % ihres Werts zählen als Gewinn
            if (w > 0) { o.Base /= w; o.Margin = Math.Max(o.Margin / w, o.Base * 0.1); }
            o.Names = string.Join(", ", names.Take(3));
            return o;
        }

        // ================================================================== Abrechnung über alle Jahre
        public class BookYear
        {
            public int Y; public bool Live, Est; public double Rev, Cost, Dev, Save, Sum, SumOut;
            /// <summary>Ergebnis in der Bilanz und einschließlich der Ersparnis in deinen Konsolen.</summary>
            public double Out => Rev - Cost; public double Net => Rev - Cost + Save;
        }

        /// <summary>Ältere Spielstände: bisherige Ersparnis nach den Konsolenumsätzen auf die Jahre verteilen.</summary>
        public static void EnsureBooks()
        {
            if (!Founded || C.BooksVer >= 1) return;
            C.BooksVer = 1;
            try
            {
                foreach (var d in C.Designs.Where(d => d.Type == 0)) d.Royalty = 0.05 * Math.Max(0, d.Revenue - C.Contracts.Where(k => k.DesignId == d.Id).Sum(k => k.Revenue));
                var inc = new Dictionary<int, double>();
                foreach (var r in (Reports.Archive?.Years ?? new List<YearReport>()).Concat(new[] { Reports.Current() }))
                    if (r != null) inc[r.Year] = Math.Max(0, r.Arr[59] - (r.Log.TryGetValue("59|ctrl.sales", out double c) ? c : 0));
                foreach (var oc in C.OwnConsoles.Where(o => Math.Abs(o.Saving) > 1))
                {
                    var d = C.Designs.FirstOrDefault(x => x.Id == oc.DesignId); if (d != null) { d.Save += oc.Saving; d.SaveUnits += oc.Units; }
                    var p = G.Platforms.FirstOrDefault(x => x.myID == oc.PlatformId);
                    double from = Math.Max(oc.AssignedWeek / 48.0, p && p.isUnlocked ? p.date_year + (Math.Max(1, p.date_month) - 1) / 12.0 : 0), now = G.YearF, sum = 0;
                    var w = new Dictionary<int, double>();
                    for (int y = (int)from; y <= (int)now; y++) { double part = Math.Min(now, y + 1) - Math.Max(from, y); double v = Math.Max(0.02, part) * Math.Max(1, inc.TryGetValue(y, out double i) ? i : 1); w[y] = v; sum += v; }
                    foreach (var kv in w) C.SaveYear[kv.Key] = (C.SaveYear.TryGetValue(kv.Key, out double o) ? o : 0) + oc.Saving * kv.Value / sum;
                }
                if (C.SaveYear.Count > 0) C.SaveEstYear = G.Year;
            }
            catch (Exception e) { Plugin.Err("Chips.EnsureBooks", e); }
        }

        static bool IsDev(string key) => key == "chip.design" || key == "chip.lineup";

        public static List<BookYear> Books()
        {
            var res = new List<BookYear>(); if (!Founded) return res;
            EnsureBooks();
            double sum = 0, so = 0; int from = C.FoundedWeek / 48;
            foreach (var y in Divisions.Years().Where(y => y.Y >= from))
            {
                var l = y.Get("chips");
                var b = new BookYear { Y = y.Y, Live = y.Live, Est = y.Y <= C.SaveEstYear, Rev = l.Income, Cost = l.Expense, Save = C.SaveYear.TryGetValue(y.Y, out double s) ? s : 0 };
                b.Dev = FinDetail.Items(y.R.Log).Where(i => IsDev(i.Key)).Sum(i => i.Value);
                sum += b.Net; so += b.Out; b.Sum = sum; b.SumOut = so; res.Add(b);
            }
            return res;
        }

        public class Flow { public string Key, Name; public double Now, Last, All; }
        static readonly string[][] FlowDef =
        {
            new[] { "sale", "Verkauf am PC-Markt", "Sales on the PC market", "chip.pc", "chip.mobile" }, new[] { "supply", "Lieferungen an andere Hersteller", "Supplies to other makers", "chip.console", "chip.oem" },
            new[] { "lic", "Lizenzen", "Licences", "chip.license", "chip.upfront" }, new[] { "foundry", "Eigene Fabriken: Fremdaufträge", "Own fabs: outside orders", "fab.foundry", "fab.spin", "fab.dividend" },
            new[] { "make", "Herstellung der Chips", "Making the chips", "chip.wafers", "chip.fabvar", "chip.pack", "chip.spot" }, new[] { "dev", "Entwicklung neuer Chips", "Designing new chips", "chip.design", "chip.lineup" },
            new[] { "team", "Team, Gründung, Vertrieb", "Team, founding, sales force", "chip.staff", "chip.chief", "chip.found", "chip.pitch" }, new[] { "fee", "Gebühren, Strafen, Patente", "Fees, penalties, patents", "chip.x86", "chip.penalty", "chip.patent" },
            new[] { "fab", "Eigene Fabriken: Betrieb und Wertverlust", "Own fabs: running and wear", "fab.ops", "fab.depr", "fab.close", "fab.spinloss" },
        };

        /// <summary>Einnahmen und Ausgaben nach Art: dieses Jahr, letztes Jahr, seit der Gründung. Dazu die Ersparnis der Konsolen.</summary>
        public static List<Flow> Flows()
        {
            var res = FlowDef.Select(f => new Flow { Key = f[0], Name = Loc.T(f[1], f[2]) }).ToList();
            var rest = new Flow { Key = "rest", Name = Loc.T("Sonstiges", "Other") }; var save = new Flow { Key = "save", Name = Loc.T("Ersparnis in deinen Konsolen", "Savings in your consoles") };
            void Put(Flow f, int y, double v) { f.All += v; if (y == G.Year) f.Now += v; else if (y == G.Year - 1) f.Last += v; }
            foreach (var y in Divisions.Years().Where(y => y.Y >= C.FoundedWeek / 48))
            {
                double left = y.Get("chips").Net;
                foreach (var it in FinDetail.Items(y.R.Log))
                {
                    if (Divisions.Of(it.Idx, it.Key) != "chips") continue;
                    double v = it.Idx >= 50 ? it.Value : -it.Value; left -= v;
                    int i = Array.FindIndex(FlowDef, f => f.Skip(3).Contains(it.Key)); Put(i >= 0 ? res[i] : rest, y.Y, v);
                }
                if (Math.Abs(left) >= 1) Put(rest, y.Y, left);
            }
            res.Add(rest); foreach (var kv in C.SaveYear) Put(save, kv.Key, kv.Value); res.Add(save);
            return res.Where(f => Math.Abs(f.All) >= 1).ToList();
        }

        /// <summary>Gesamturteil in einem Satz. Ampel: 2 gut, 1 mittel, 0 schlecht.</summary>
        public static string Verdict(out int light)
        {
            var b = Books(); light = 1; if (b.Count == 0) return Loc.T("Noch keine Zahlen.", "No figures yet.");
            var done = b.Where(x => !x.Live).ToList(); double all = b.Last().Sum, lastNet = done.Count > 0 ? done.Last().Net : b.Last().Net; double y = Math.Max(0.1, G.YearF - C.FoundedWeek / 48.0);
            int back = -1; for (int i = b.Count - 1; i >= 0 && b[i].Sum > 0; i--) back = b[i].Y;
            string s;
            if (all > 0 && lastNet >= 0) { light = 2; s = Loc.T($"Ja, die Sparte lohnt sich. Seit {b[0].Y} hat sie dir {G.MoneyShort(all)} gebracht, im Schnitt {G.MoneyShort(all / y)} im Jahr.", $"Yes, the division pays off. Since {b[0].Y} it has brought you {G.MoneyShort(all)}, {G.MoneyShort(all / y)} a year on average."); }
            else if (all > 0) s = Loc.T($"Insgesamt ja: {G.MoneyShort(all)} seit {b[0].Y}. Zuletzt lief es aber schlecht ({G.MoneyShort(lastNet)} im letzten vollen Jahr).", $"Overall yes: {G.MoneyShort(all)} since {b[0].Y}. But lately it went badly ({G.MoneyShort(lastNet)} in the last full year).");
            else if (lastNet > 0) s = Loc.T($"Noch nicht ganz: Es fehlen {G.MoneyShort(-all)}, bis die Anlaufkosten wieder drin sind. Bei {G.MoneyShort(lastNet)} im Jahr dauert das noch etwa {Math.Max(1, Math.Ceiling(-all / lastNet)):0} Jahr(e).", $"Not quite yet: {G.MoneyShort(-all)} are missing until the start-up costs are recovered. At {G.MoneyShort(lastNet)} a year that takes about {Math.Max(1, Math.Ceiling(-all / lastNet)):0} more year(s).");
            else { light = y < 3 ? 1 : 0; s = y < 3 ? Loc.T($"Noch im Aufbau: bisher {G.MoneyShort(all)}. Die ersten Jahre kosten immer Geld.", $"Still being built up: {G.MoneyShort(all)} so far. The first years always cost money.") : Loc.T($"Nein, bisher nicht: {G.MoneyShort(all)} seit {b[0].Y}, und auch zuletzt kein Gewinn.", $"No, not so far: {G.MoneyShort(all)} since {b[0].Y}, and no profit lately either."); }
            if (all > 0 && back >= 0) s += Loc.T($" Die Anlaufkosten sind seit {back} wieder drin.", $" The start-up costs have been recovered since {back}.");
            return s;
        }

        // ================================================================== Zustand eines Chips
        public class Health
        {
            public ChipDesign D; public double Price, Cost, Unit, PcMonth, SaveMonth, SupplyMonth, Rel, Life; public int Light; public string Text = ""; public double UntilYear;
            public List<string> Uses = new List<string>(); public double Month => PcMonth + SaveMonth + SupplyMonth;
        }

        /// <summary>Was ein Chip bisher unterm Strich gebracht hat: Verkäufe und Ersparnis minus Herstellung, Gebühren und Entwicklung.</summary>
        public static double Life(ChipDesign d) => d.Revenue - d.Cost - d.Royalty + d.Save - d.Spent + C.Licenses.Where(l => l.DesignId == d.Id).Sum(l => l.Revenue);

        public static Health Check(ChipDesign d)
        {
            double y = G.YearF; EnsureBooks();
            var h = new Health { D = d, Rel = ChipTech.Rel(d, y), Price = PcPrice(d, y), Cost = PcCost(d, y), Life = Life(d) };
            h.Unit = h.Price - h.Cost;
            double pw = PcWeek(d);
            if (d.PcMarket && d.Status == 2) { h.PcMonth = pw * 4 * h.Unit; h.Uses.Add(Loc.T($"PC-Markt: {G.Num(pw * 4)} Stück im Monat, Marktanteil {G.Pct(d.Share, 1)}", $"PC market: {G.Num(pw * 4)} units a month, market share {G.Pct(d.Share, 1)}")); }
            foreach (var o in C.OwnConsoles.Where(o => o.DesignId == d.Id))
            {
                var p = G.Platforms.FirstOrDefault(x => x.myID == o.PlatformId); if (!p) continue;
                double w = p.isUnlocked ? ConsoleWeek(p) : 0; h.SaveMonth += w * 4 * o.SavingPerUnit;
                h.Uses.Add(p.isUnlocked ? Loc.T($"{p.GetName()}: spart {G.Price(o.SavingPerUnit)} je Konsole", $"{p.GetName()}: saves {G.Price(o.SavingPerUnit)} per console") : Loc.T($"{p.GetName()}: noch in Entwicklung", $"{p.GetName()}: still in development"));
            }
            foreach (var k in C.Contracts.Where(k => k.Active && k.DesignId == d.Id))
            {
                double roy = k.Kind == 1 && d.Type == 0 && y >= 1982 ? 0.05 : 0, per = k.Price * (1 - roy) - UnitCost(d);
                if (k.Kind == 1) h.SupplyMonth += k.UnitsPerWeek * 4 * per;
                h.Uses.Add(Loc.T($"{(k.Kind == 1 ? k.Partner : k.Platform)}: {G.Price(per)} Gewinn je Stück", $"{(k.Kind == 1 ? k.Partner : k.Platform)}: {G.Price(per)} profit per unit"));
            }
            if (C.Licenses.Any(l => l.Active && l.DesignId == d.Id)) h.Uses.Add(Loc.T("an andere Firmen lizenziert", "licensed to other companies"));
            // Wann verdient er am PC-Markt nichts mehr?
            h.UntilYear = -1; if (h.Unit > 0) { h.UntilYear = y + 12; for (double t = 0.25; t <= 12; t += 0.25) if (PcUnit(d, y + t) <= 0 || ChipTech.Rel(d, y + t) < 0.35) { h.UntilYear = y + t; break; } }
            if (d.Status != 2) { h.Light = 1; return h; }
            bool pcLoss = d.PcMarket && h.Unit <= 0 && pw * 4 > 50;
            if (h.Uses.Count == 0) { h.Light = 0; h.Text = Loc.T("Wird nirgends verkauft oder eingebaut.", "Isn't sold or used anywhere."); }
            else if (pcLoss && h.SaveMonth + h.SupplyMonth > 0) { h.Light = 1; h.Text = Loc.T("Lohnt sich in deinen Konsolen. Am PC-Markt zahlst du aber drauf.", "Worthwhile in your consoles. But you lose money on the PC market."); }
            else if (pcLoss) { h.Light = 0; h.Text = Loc.T("Kostet mehr, als er einbringt.", "Costs more than it earns."); }
            else if (h.Month > 0 && d.PcMarket && h.Unit < h.Price * 0.15 && h.PcMonth >= h.Month * 0.5) { h.Light = 1; h.Text = Loc.T("Verdient noch, aber wenig je Stück.", "Still earning, but little per unit."); }
            else if (h.Month > 0) { h.Light = 2; h.Text = h.SaveMonth > h.PcMonth + h.SupplyMonth ? Loc.T("Läuft gut, vor allem weil er deine Konsolen billiger macht.", "Doing well, mainly because it makes your consoles cheaper.") : Loc.T("Läuft gut.", "Doing well."); }
            else { h.Light = 1; h.Text = Loc.T("Bringt gerade noch nichts ein.", "Isn't bringing in anything right now."); }
            return h;
        }

        // ================================================================== Konkurrenz
        public class Rival { public string Name; public double Rel; public bool Mine; public int Year; public ChipDesign D; }
        /// <summary>Rangliste gegen die Chips aus der Hardwareliste des Spiels. Bezug ist wie überall der stärkste Chip am Markt = 100 %.</summary>
        public static List<Rival> Rivals(int type, int max = 9)
        {
            var res = new List<Rival>();
            try
            {
                var h = G.M.hardware_; int gt = type == 0 ? 0 : type == 1 ? 1 : type == 2 ? 4 : 0; int now = G.Year * 12 + G.Month;
                var l = new List<(string n, double y, int tech)>();
                if (h != null && h.hardware_TYP != null)
                    for (int i = 0; i < h.hardware_TYP.Length; i++) if (h.hardware_TYP[i] == gt && h.hardware_DATE_YEAR[i] * 12 + h.hardware_DATE_MONTH[i] <= now) l.Add((h.GetName(i), h.hardware_DATE_YEAR[i] + (h.hardware_DATE_MONTH[i] - 1) / 12.0, h.hardware_TECH[i]));
                if (l.Count > 0)
                {
                    double top = l.Max(x => x.y);
                    foreach (var x in l) res.Add(new Rival { Name = x.n, Year = (int)x.y, Rel = ChipTech.MarketBest(type, x.y) / ChipTech.MarketBest(type, top) });
                }
            }
            catch { }
            res = res.OrderByDescending(r => r.Rel).Take(max - 2).ToList();
            foreach (var d in C.Designs.Where(d => d.Type == type && d.Status == 2)) res.Add(new Rival { Name = d.Name, Rel = ChipTech.Rel(d, G.YearF), Mine = true, Year = Math.Max(0, d.ReleaseWeek) / 48, D = d });
            return res.OrderByDescending(r => r.Rel).ToList();
        }
        /// <summary>So stark ist ein Chip in einem Jahr noch, gemessen am dann besten.</summary>
        public static double RelNextYear(ChipDesign d) => ChipTech.Rel(d, G.YearF + 1);

        // ================================================================== Entwurfsplaner
        public class Plan
        {
            public string Title = "", Info = ""; public int Type, Focus, Parent = -1, Weeks; public double Node, Target, Budget; public Forecast F;
            public double Dev, PcLife, SaveUnit, SaveLife, PerfSales, PerfLife; public double Total => PcLife + SaveLife + PerfLife - Dev;
        }

        /// <summary>
        /// Gewinn am PC-Markt über fünf Jahre: Marktanteil wächst wie im Wochentakt, Preis und Kosten folgen den Marktkurven, und mehr als die
        /// zugeteilten Wafer lässt sich nicht verkaufen. Nach drei Jahren steht meist schon der eigene Nachfolger im Laden (nur noch 30 %).
        /// </summary>
        static double LifePc(ChipDesign d, double from)
        {
            double s = 0, sum = 0, b = C.Brand, spend = Math.Max(C.FoundrySpendLastYear, C.FoundrySpendYear), other = C.WafersWeek * 12 * 0.5;
            var fab = C.Fabs.Where(f => f.Status <= 1 && Math.Abs(f.Node - d.Node) < 1e-6).OrderByDescending(f => f.Capacity).FirstOrDefault();
            if (fab != null) { d = d.Copy(); d.FabId = fab.Id; }
            for (int q = 0; q < 20; q++)
            {
                double y = from + q * 0.25, u = PcUnit(d, y); if (u <= 0 && q > 0) break;
                s += (ChipTech.TargetShare(d, y, b) * (q < 12 ? 1 : 0.3) - s) * 0.52; if (s > 0.01) b = Math.Min(1, b + 0.06 * (1 - b));
                double units = ChipTech.MarketUnits(d.Type, y) / 4.0 * s, dies = Math.Max(1, Dies(d, y, true)), cap = fab != null ? fab.Capacity * 3 : Math.Max(0, FoundryAllocAt(y, spend) * 12 - other);
                units = Math.Min(units, cap * dies);
                if (fab == null) { double rate = (units / dies + other) * 4 * ChipTech.WaferPrice(d.Node, y); if (rate > spend) spend += (rate - spend) * 0.35; }
                sum += units * u;
            }
            return sum;
        }

        /// <param name="purpose">0 PC-Markt, 1 eigene Konsolen, 2 beides</param>
        public static Plan Evaluate(int type, int purpose, double node, double target, double bf, double tf, int focus, int parent, Outlook con)
        {
            double y = G.YearF;
            var p = new Plan { Type = type, Node = node, Target = target, Focus = focus, Parent = parent, Budget = RefCost(type, node, target, parent) * bf, Weeks = Math.Max(8, (int)Math.Round(RefTime(type, y, parent) * tf)) };
            p.F = Predict(type, node, target, p.Budget, p.Weeks, focus, parent);
            p.Dev = p.Budget * (1 + p.F.Respin * 0.6 * 12 / p.Weeks);
            var d = new ChipDesign { Type = type, Node = node, Area = p.F.Area, Focus = focus, Score = ChipTech.MarketBest(type, p.F.ReleaseYear) * p.F.Rel };
            if (purpose != 1) p.PcLife = LifePc(d, p.F.ReleaseYear);
            if (purpose != 0 && con.Any)
            {
                // drei Jahre in einer neuen Konsole, die sich wie deine bisherigen verkauft (100 %, 80 %, 60 %)
                double units = con.Units * 2.4;      // zählt gegenüber gekauften Chips
                p.SaveUnit = con.Base * SlotShare(SlotOf(type)) - UnitCost(d, p.F.ReleaseYear) * 1.03;
                p.PerfSales = (type == 0 ? 0.35 : type == 1 ? 0.45 : type == 2 ? 0.10 : 0.80) * G.Clamp(p.F.Rel * (con.Handheld && focus == 2 ? 1.1 : 1) - 1, -0.5, 1) * 0.5;
                p.SaveLife = units * p.SaveUnit; p.PerfLife = units * p.PerfSales * con.Margin;
            }
            return p;
        }

        static string _planKey = ""; static List<Plan> _plans;
        /// <summary>Drei Vorschläge aus allen sinnvollen Kombinationen: günstig, ausgewogen, Spitzenmodell.</summary>
        public static List<Plan> Proposals(int type, int purpose, int parent)
        {
            string key = $"{type}|{purpose}|{parent}|{G.Now}|{C.Name}|{C.Chief.Name}|{C.Completed}|{C.Fabs.Count}";
            if (_planKey == key && _plans != null) return _plans;
            double y = G.YearF; var con = Consoles(); var all = new List<Plan>();
            var nodes = ChipTech.Available(y, false).Union(OwnFabNodes()).Distinct().OrderBy(n => n).Take(3).ToList();
            var foci = new List<int> { 0, 1, 3 }; if (type != 2 && (con.Handheld && purpose != 0 || y >= 1992)) foci.Add(2);
            foreach (double n in nodes) for (double t = 0.7; t < 1.41; t += 0.1) foreach (double b in new[] { 0.7, 1.0, 1.4 }) foreach (double w in new[] { 0.8, 1.0, 1.25 }) foreach (int f in foci) all.Add(Evaluate(type, purpose, n, t, b, w, f, parent, con));
            // In Konsolen nur Chips, die mindestens fast so stark sind wie die besten am Markt: Schwächere bremsen die ganze Konsole
            if (purpose != 0 && con.Any) { var strong = all.Where(p => p.F.Rel >= 0.95).ToList(); if (strong.Count > 0) all = strong; }
            var res = new List<Plan>();
            var best = all.OrderByDescending(p => p.Total).First();
            void Add(Plan p, string title, string info) { if (p == null || res.Any(r => r.Node == p.Node && Math.Abs(r.Target - p.Target) < 0.01 && r.Budget == p.Budget && r.Weeks == p.Weeks && r.Focus == p.Focus)) return; p.Title = title; p.Info = info; res.Add(p); }
            var cheap = all.Where(p => p.Dev <= best.Dev * 0.65 && p.F.Respin <= best.F.Respin + 0.02 && p.Total > Math.Min(0, best.Total)).OrderByDescending(p => p.Total - p.Dev * 0.5).FirstOrDefault();
            var top = all.Where(p => p.F.Rel > best.F.Rel * 1.04 && p.F.Respin <= 0.45 && p.Total >= (best.Total > 0 ? best.Total * 0.4 : best.Total - Math.Abs(best.Total) * 0.5)).OrderByDescending(p => p.F.Rel + p.Total / Math.Max(1, Math.Abs(best.Total)) * 0.2).FirstOrDefault();
            Add(cheap, Loc.T("Günstig & sicher", "Cheap & safe"), Loc.T("Wenig Geld, wenig Risiko.", "Little money, little risk."));
            Add(best, Loc.T("Bester Gewinn", "Best profit"), Loc.T("Bringt nach der Vorhersage am meisten.", "Brings the most according to the forecast."));
            Add(top, Loc.T("Spitzenmodell", "Flagship"), Loc.T("So schnell wie vertretbar.", "As fast as reasonable."));
            _planKey = key; _plans = res; return res;
        }

        // ================================================================== Chip-Familien: verkleinerte Fassung
        /// <summary>Gleiche Leistung in neuerer Fertigung: kleiner, billiger und fast ohne Risiko (null = nichts Neueres verfügbar).</summary>
        public class ShrinkPlan { public double Node, Area, Budget, CostNow, CostNew, Gain; public int Weeks; }
        public static ShrinkPlan PlanShrink(ChipDesign d)
        {
            if (d == null || d.Status != 2 || C.Designs.Any(x => x.ParentId == d.Id && x.Shrink && x.Status <= 1)) return null;
            double y = G.YearF; ShrinkPlan best = null;
            double units = PcWeek(d) * 48 + C.OwnConsoles.Where(o => o.DesignId == d.Id).Sum(o => { var p = G.Platforms.FirstOrDefault(x => x.myID == o.PlatformId); return p && p.isUnlocked ? ConsoleWeek(p) * 48 : 0; }) + C.Contracts.Where(k => k.Active && k.Kind == 1 && k.DesignId == d.Id).Sum(k => k.UnitsPerWeek * 48);
            foreach (double n in ChipTech.Available(y, false).Union(OwnFabNodes()).Where(n => n < d.Node - 1e-9))
            {
                int w = Math.Max(8, (int)Math.Round(ChipTech.RefWeeks(d.Type, y) * 0.45)); double ry = y + w / 48.0;
                var t = d.Copy(); t.Node = n; t.Area = Math.Max(4, d.Area * Math.Pow(n / d.Node, 1.4)); t.FabId = C.Fabs.Where(f => f.Status == 1 && Math.Abs(f.Node - n) < 1e-6).Select(f => f.Id).DefaultIfEmpty(-1).First();
                var s = new ShrinkPlan { Node = n, Area = t.Area, Budget = 0.3 * ChipTech.RefDesignCost(d.Type, n, 1), Weeks = w, CostNow = UnitCost(d, ry), CostNew = UnitCost(t, ry) };
                s.Gain = (s.CostNow - s.CostNew) * units * 2 - s.Budget;      // zwei volle Jahre Verkäufe
                if (best == null || s.Gain > best.Gain) best = s;
            }
            return best;
        }

        public static string StartShrink(ChipDesign d)
        {
            var s = PlanShrink(d); if (s == null) return Loc.T("Es gibt keine neuere Fertigung für diesen Chip.", "There is no newer process for this chip.");
            if (C.Designs.Count(x => x.Status <= 1) >= 3 + C.Completed / 4) return Loc.T("Das Team arbeitet schon an zu vielen Entwürfen.", "The team is already working on too many designs.");
            if (!G.CanPay(s.Budget / s.Weeks * 8)) return Loc.T("Nicht genug Geld für die ersten Wochen.", "Not enough money for the first weeks.");
            var n = new ChipDesign
            {
                Id = C.NextDesignId++, Name = d.Name + "+", Type = d.Type, Node = s.Node, Target = d.Target, Budget = s.Budget, Weeks = s.Weeks, StartWeek = G.Now, Quality = d.Quality, Area = s.Area, Score = d.Score * 1.03,
                Focus = d.Focus, ParentId = d.Id, Gen = d.Gen, Shrink = true, Lineup = d.Lineup, PriceTier = d.PriceTier, PcMarket = d.PcMarket,
            };
            var fab = C.Fabs.FirstOrDefault(f => f.Status <= 2 && Math.Abs(f.Node - s.Node) < 1e-6); if (fab != null) n.FabId = fab.Id;
            C.Designs.Add(n);
            News.Add(Loc.T($"„{d.Name}“ bekommt eine verkleinerte Fassung in {ChipTech.NodeName(s.Node)}.", $"\"{d.Name}\" gets a shrunk version in {ChipTech.NodeName(s.Node)}."), News.Company, G.PlayerId);
            return null;
        }

        /// <summary>Die verkleinerte Fassung ersetzt ihren Vorgänger überall: Konsolen, Verträge, Lizenzen und PC-Markt.</summary>
        static void TakeOver(ChipDesign d)
        {
            var p = C.Designs.FirstOrDefault(x => x.Id == d.ParentId); if (p == null || p.Status != 2) return;
            foreach (var o in C.OwnConsoles.Where(o => o.DesignId == p.Id)) o.DesignId = d.Id;
            foreach (var k in C.Contracts.Where(k => k.Active && k.DesignId == p.Id)) k.DesignId = d.Id;
            foreach (var l in C.Licenses.Where(l => l.Active && l.DesignId == p.Id)) l.DesignId = d.Id;
            d.Share = p.Share; d.PriceTier = p.PriceTier; d.PcMarket = p.PcMarket; d.Lineup = p.Lineup;
            p.Status = 4; p.Share = 0; p.UnitsWeek = 0; p.RevenueWeek = 0;
        }

        // ================================================================== Modellreihe: drei Modelle aus einem Chip
        public static double LineupCost(ChipDesign d) => 60e3 * Econ.Cpi() / Econ.Cpi(1985) + 0.03 * ChipTech.RefDesignCost(d.Type, d.Node, 1);
        public static bool CanLineup(ChipDesign d, out string why)
        {
            why = null;
            if (d.Type == 2) why = Loc.T("Für Soundchips lohnt sich das nicht.", "Not worthwhile for sound chips.");
            else if (d.Status != 2) why = Loc.T("Erst wenn der Chip fertig ist.", "Only once the chip is finished.");
            else if (d.Lineup) why = Loc.T("Gibt es schon in drei Modellen.", "Already available in three models.");
            return why == null;
        }
        public static string StartLineup(ChipDesign d)
        {
            if (!CanLineup(d, out string why)) return why;
            double c = LineupCost(d); if (!G.CanPay(c)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(c)}).", $"Not enough money ({G.MoneyShort(c)}).");
            Pay(c, Book.ChipRnD, "chip.lineup"); d.Lineup = true;
            News.Add(Loc.T($"„{d.Name}“ gibt es jetzt in drei Modellen: {string.Join(", ", Models(d).Select(m => m.Key))}.", $"\"{d.Name}\" now comes in three models: {string.Join(", ", Models(d).Select(m => m.Key))}."), News.Company, G.PlayerId, true);
            return null;
        }
        /// <summary>Name und Preis der drei Modelle (im Schnitt der normale Preis).</summary>
        public static IEnumerable<KeyValuePair<string, double>> Models(ChipDesign d)
        {
            double p = PcPrice(d, G.YearF);
            yield return new KeyValuePair<string, double>(d.Name + " Pro", p * 1.35); yield return new KeyValuePair<string, double>(d.Name, p); yield return new KeyValuePair<string, double>(d.Name + " SE", p * 0.72);
        }

        // ================================================================== Chefentwickler
        public class ChiefDef { public string Name; public int From, To, Type; public double Skill; }
        static ChiefDef CD(string n, int f, int t, int ty, double s) => new ChiefDef { Name = n, From = f, To = t, Type = ty, Skill = s };
        /// <summary>Bekannte Chip-Entwickler mit grober Schaffenszeit und Fachgebiet (−1 = alles). Die Werte sind Spielwerte, keine Urteile.</summary>
        static readonly ChiefDef[] Chiefs =
        {
            CD("Chuck Peddle", 1974, 1992, 0, 84), CD("Federico Faggin", 1971, 1998, 0, 90), CD("Masatoshi Shima", 1972, 2000, 0, 86), CD("Lynn Conway", 1970, 1998, -1, 85), CD("Jay Miner", 1975, 1993, 1, 88), CD("Bob Yannes", 1979, 2002, 2, 86),
            CD("Steve Furber", 1981, 1999, 0, 87), CD("Sophie Wilson", 1981, 9999, 0, 91), CD("John Crawford", 1977, 2013, 0, 88), CD("Ken Kutaragi", 1978, 2007, 2, 85), CD("Curtis Priem", 1984, 2003, 1, 86), CD("Gary Tarolli", 1986, 2012, 1, 85),
            CD("Dirk Meyer", 1986, 2011, 0, 88), CD("Jim Keller", 1986, 9999, 0, 96), CD("Chris Malachowsky", 1984, 9999, 1, 86), CD("Raja Koduri", 1998, 9999, 1, 86), CD("Johny Srouji", 1995, 9999, 3, 93), CD("Mike Clark", 1996, 9999, 0, 90), CD("Gerard Williams III", 1999, 9999, 3, 90),
        };
        static readonly string[] First = { "Anna", "Ben", "Clara", "David", "Elena", "Felix", "Grace", "Hiro", "Ines", "Jonas", "Kim", "Lars", "Mei", "Noah", "Olga", "Paul" }, Last = { "Berger", "Chen", "Dahl", "Evans", "Fischer", "Garcia", "Hoshino", "Iversen", "Jansen", "Keller", "Lang", "Moreau", "Novak", "Okada", "Petersen", "Rossi" };

        /// <summary>Wer dieses Jahr zu haben ist: einige bekannte Namen und zwei Nachwuchsleute.</summary>
        public static List<ChiefDef> ChiefCandidates()
        {
            int y = G.Year, seed = y * 31 + C.FoundedWeek; var r = new System.Random(seed);
            var l = Chiefs.Where(c => y >= c.From && y <= c.To && c.Name != C.Chief.Name).OrderBy(_ => r.Next()).Take(4).ToList();
            for (int i = 0; i < 2; i++) l.Add(new ChiefDef { Name = First[r.Next(First.Length)] + " " + Last[r.Next(Last.Length)], From = y, To = 9999, Type = r.Next(-1, y >= 2005 ? 4 : 3), Skill = 58 + r.Next(16) });
            return l.Where(c => c.Name != C.Chief.Name).OrderByDescending(c => c.Skill).ToList();
        }
        public static double ChiefSalary(double skill) => Econ.AvgWage(G.YearF) * (3 + Math.Max(0, skill - 55) / 40.0 * 9) / 12.0;
        static double ChiefFit(int type) => C.Chief.Name == "" ? 0 : (C.Chief.Type == -1 || C.Chief.Type == type || C.Chief.Type == 0 && type == 3 ? 1 : 0.5);
        /// <summary>Bis zu +7 % Leistung im eigenen Fachgebiet, die Hälfte bei anderen Chips.</summary>
        public static double ChiefPerf(int type) => ChiefPerfOf(C.Chief.Skill, ChiefFit(type));
        static double ChiefPerfOf(double skill, double fit) => 1 + G.Clamp((skill - 50) / 50.0 * 0.075, 0, 0.075) * fit;
        static double ChiefSafety(int type) => G.Clamp((C.Chief.Skill - 50) / 50.0 * 0.07, 0, 0.07) * ChiefFit(type);
        public static double ChiefPreview(ChiefDef c) => ChiefPerfOf(c.Skill, 1) - 1;
        public static string SpecName(int t) => t < 0 ? Loc.T("alle Chips", "all chips") : ChipTech.TypeName(t);

        public static string HireChief(ChiefDef c)
        {
            if (!Founded || c == null) return Loc.T("Zuerst die Halbleitersparte gründen.", "Found the semiconductor division first.");
            double sal = ChiefSalary(c.Skill); if (!G.CanPay(sal * 3)) return Loc.T($"Nicht genug Geld für die Antrittsprämie ({G.MoneyShort(sal * 3)}).", $"Not enough money for the signing bonus ({G.MoneyShort(sal * 3)}).");
            Pay(sal * 3, Book.ChipStaff, "chip.chief");
            C.Chief = new ChipChief { Name = c.Name, Skill = c.Skill, Type = c.Type, Salary = sal, Since = G.Now };
            News.Add(Loc.T($"{c.Name} leitet jetzt die Chipentwicklung bei {C.Name}.", $"{c.Name} now heads chip development at {C.Name}."), News.Company, G.PlayerId, true);
            return null;
        }
        public static string FireChief()
        {
            if (C.Chief.Name == "") return null;
            Pay(C.Chief.Salary * 2, Book.ChipStaff, "chip.chief");
            News.Add(Loc.T($"{C.Chief.Name} verlässt {C.Name}.", $"{C.Chief.Name} leaves {C.Name}."), News.Company, G.PlayerId); C.Chief = new ChipChief(); return null;
        }
        static void ChiefYear()
        {
            if (C.Chief.Name == "") return;
            var d = Chiefs.FirstOrDefault(c => c.Name == C.Chief.Name);
            if (d != null && G.Year > d.To) { News.Add(Loc.T($"{C.Chief.Name} geht in den Ruhestand. Die Chipentwicklung braucht eine neue Leitung.", $"{C.Chief.Name} retires. Chip development needs a new head."), News.Company, G.PlayerId, true); C.Chief = new ChipChief(); return; }
            C.Chief.Skill = Math.Min(97, C.Chief.Skill + (C.Chief.Skill < 75 ? 1.5 : 0.3)); C.Chief.Salary = Math.Max(C.Chief.Salary, ChiefSalary(C.Chief.Skill));
        }

        // ================================================================== Kunden selbst ansprechen
        public class Customer { public string Key = "", Name = "", What = ""; public int Kind, PlatformId = -1; public double UnitsWeek, Size, When; public bool Wait; public int WaitWeeks; }
        /// <summary>PC-Hersteller: Name, von, bis, Anteil am Weltmarkt in Prozent (grobe Spielwerte).</summary>
        static readonly (string n, int f, int t, double s)[] PcMakers =
        {
            ("Commodore", 1977, 1993, 3), ("Atari", 1979, 1993, 1.5), ("Tandy", 1977, 1993, 2), ("Olivetti", 1982, 1996, 1.5), ("Compaq", 1983, 2001, 4), ("Amstrad", 1984, 1996, 1.5), ("Acer", 1984, 9999, 3), ("Packard Bell", 1987, 1999, 3), ("Dell", 1986, 9999, 4), ("Escom", 1991, 1995, 1), ("Gateway", 1988, 2006, 2), ("Vobis", 1985, 1999, 0.8),
            ("Hewlett-Packard", 1981, 9999, 3), ("Toshiba", 1985, 2015, 2), ("ASUS", 2000, 9999, 3), ("Lenovo", 2005, 9999, 5), ("Medion", 1998, 2018, 1), ("MSI", 2004, 9999, 1.5), ("Samsung", 1995, 9999, 2),
        };

        public static List<Customer> Customers()
        {
            var res = new List<Customer>(); double y = G.YearF;
            foreach (var p in G.Platforms)
            {
                if (p.ownerID == G.PlayerId || p.isUnlocked || p.typ != 1 && p.typ != 2) continue;
                bool npc = false; try { npc = p.OwnerIsNPC(); } catch { } if (!npc) continue;
                int rw = ReleaseWeek(p), left = rw - G.Now; if (left < 12 || left > 144 || C.Contracts.Any(k => k.Kind == 0 && k.PlatformId == p.myID)) continue;
                res.Add(new Customer { Key = "p" + p.myID, Name = p.GetManufacturer(), What = Loc.T($"{p.GetName()} (Konsole, Start {G.MonthYear(rw)})", $"{p.GetName()} (console, launch {G.MonthYear(rw)})"), Kind = 0, PlatformId = p.myID, When = rw / 48.0 });
            }
            foreach (var m in PcMakers.Where(m => G.Year >= m.f && G.Year <= m.t && !C.Contracts.Any(k => k.Active && k.Kind == 1 && k.Partner == m.n)))
                res.Add(new Customer { Key = "m" + m.n, Name = m.n, What = Loc.T("PCs, zwei Jahre feste Mengen", "PCs, fixed volumes for two years"), Kind = 1, Size = m.s, When = y });
            foreach (var c in res) if (C.Pitch.TryGetValue(c.Key, out int w) && G.Now - w < 24) { c.Wait = true; c.WaitWeeks = 24 - (G.Now - w); }
            return res.OrderBy(c => c.Kind).ThenByDescending(c => c.Size).ToList();
        }

        public class Offer { public double Chance, Price, Cost, UnitsWeek, Year; public string Block; }
        public static double PitchCost() => 45e3 * Econ.Cpi() / Econ.Cpi(1985);
        public const int MaxOem = 4;

        /// <summary>Angebot durchrechnen. Preis: 0 Kampfpreis, 1 fair, 2 selbstbewusst.</summary>
        public static Offer MakeOffer(Customer c, ChipDesign d, int tier)
        {
            var o = new Offer(); double y = Math.Max(G.YearF, c.When), rel = ChipTech.Rel(d, y); tier = G.Clamp(tier, 0, 2);
            o.Cost = UnitCost(d, y);
            if (c.Kind == 0)
            {
                o.Price = o.Cost * (tier == 0 ? 1.2 : tier == 1 ? 1.5 : 1.8);
                o.Chance = G.Clamp(0.15 + (rel - 0.9) + C.Brand * 0.15 + C.Completed * 0.01 + (tier == 0 ? 0.2 : tier == 2 ? -0.15 : 0), 0.02, 0.8);
                var rel0 = G.Platforms.Where(p => p.isUnlocked && p.ownerID != G.PlayerId && (p.typ == 1 || p.typ == 2) && p.units > 0).ToList(); o.UnitsWeek = rel0.Count > 0 ? rel0.Average(p => (double)p.units) / 240.0 : 0;
                if (rel < 0.6) o.Block = Loc.T("Zum Konsolenstart wäre der Chip zu langsam.", "By the console's launch the chip would be too slow.");
            }
            else
            {
                o.Price = PcPrice(d, y) * (tier == 0 ? 0.74 : tier == 1 ? 0.85 : 0.95); double roy = d.Type == 0 && y >= 1982 ? o.Price * 0.05 : 0; o.Cost += roy;
                o.Chance = G.Clamp(0.12 + (rel - 0.7) * 0.8 + C.Brand * 0.2 + (tier == 0 ? 0.18 : tier == 2 ? -0.15 : 0), 0.02, 0.8);
                o.UnitsWeek = ChipTech.MarketUnits(d.Type, y) / 48.0 * c.Size / 100.0 * G.Clamp(0.4 + rel * 0.5, 0.4, 1.1);
                if (rel < 0.5) o.Block = Loc.T("Der Chip ist zu langsam für neue PCs.", "The chip is too slow for new PCs.");
                else if (C.Contracts.Count(k => k.Active && k.Kind == 1) >= MaxOem) o.Block = Loc.T($"Mehr als {MaxOem} PC-Hersteller kann dein Team nicht betreuen.", $"Your team can't look after more than {MaxOem} PC makers.");
            }
            o.Year = o.UnitsWeek * 48 * (o.Price - o.Cost);
            if (o.Block == null && c.Wait) o.Block = Loc.T($"Hat gerade abgelehnt. Neuer Versuch in {c.WaitWeeks} Wochen.", $"Has just declined. Next try in {c.WaitWeeks} weeks.");
            if (o.Block == null && d.Status != 2) o.Block = Loc.T("Nur fertige Chips.", "Finished chips only.");
            return o;
        }

        public static string PitchTo(Customer c, ChipDesign d, int tier, out bool won)
        {
            won = false; var o = MakeOffer(c, d, tier); if (o.Block != null) return o.Block;
            double pc = PitchCost(); if (!G.CanPay(pc)) return Loc.T($"Nicht genug Geld für Muster und Reise ({G.MoneyShort(pc)}).", $"Not enough money for samples and travel ({G.MoneyShort(pc)}).");
            Pay(pc, Book.ChipStaff, "chip.pitch");
            if (!G.Chance(o.Chance)) { C.Pitch[c.Key] = G.Now; News.Add(Loc.T($"{c.Name} lehnt „{d.Name}“ ab.", $"{c.Name} turns down \"{d.Name}\"."), News.Company, G.PlayerId); return null; }
            won = true; var k = new ChipContract { Id = C.NextContractId++, DesignId = d.Id, Partner = c.Name, Price = o.Price, StartWeek = G.Now, Kind = c.Kind };
            if (c.Kind == 0) { var p = G.Platforms.First(x => x.myID == c.PlatformId); k.PlatformId = p.myID; k.Platform = p.GetName(); k.LastUnits = p.units; C.TenderWeek[p.myID] = G.Now; }
            else { k.PlatformId = -1; k.Platform = c.Name; k.UnitsPerWeek = o.UnitsWeek; k.UntilWeek = G.Now + 96; }
            C.Contracts.Add(k); C.Brand = Math.Min(1, C.Brand + (c.Kind == 0 ? 0.05 : 0.02));
            News.Add(Loc.T($"{c.Name} baut künftig „{d.Name}“ ein ({G.Price(o.Price)} je Stück).", $"{c.Name} will use \"{d.Name}\" ({G.Price(o.Price)} each)."), News.Company, G.PlayerId, true);
            return null;
        }

        // ================================================================== Neue Fertigung
        static readonly string[][] NodeUse =
        {
            new[] { "Intel 8086" }, new[] { "Intel 286 und 386", "Intel 286 and 386" }, new[] { "Intel 486" }, new[] { "erster Intel Pentium", "first Intel Pentium" }, new[] { "Pentium 100" }, new[] { "Pentium Pro" }, new[] { "Pentium II" }, new[] { "Pentium III" }, new[] { "Pentium 4" }, new[] { "Athlon 64" },
            new[] { "Core 2 Duo" }, new[] { "späte Core-2-Modelle", "late Core 2 models" }, new[] { "Intel Sandy Bridge" }, new[] { "GeForce 600" }, new[] { "Intel Ivy Bridge" }, new[] { "Intel Skylake" }, new[] { "Apple A11" }, new[] { "AMD Zen 2, PlayStation 5" }, new[] { "Apple M1" }, new[] { "Apple A17 Pro" }, new[] { "neueste Generation", "latest generation" },
        };
        public class NodeInfo { public double Node; public int Year; public bool Here, Newest, Next, Blocked; public int WeeksLeft; public double Wafer; public string Use = ""; public int Mine; }
        /// <summary>Fahrplan der Fertigungstechnik: was es schon gibt, was als Nächstes kommt und wann.</summary>
        public static List<NodeInfo> Roadmap()
        {
            double y = G.YearF; var ok = ChipTech.Available(y, false); var res = new List<NodeInfo>(); bool next = false;
            for (int i = 0; i < ChipTech.Nodes.Length; i++)
            {
                var n = new NodeInfo { Node = ChipTech.Nodes[i], Year = (int)ChipTech.NodeYear[i], Here = ChipTech.NodeYear[i] <= y };
                n.WeeksLeft = Math.Max(0, n.Year * 48 - G.Now); n.Newest = n.Here && Math.Abs(n.Node - ChipTech.Leading(y)) < 1e-9; n.Next = !n.Here && !next; if (n.Next) next = true; n.Blocked = n.Here && !ok.Contains(n.Node);
                n.Wafer = ChipTech.WaferPrice(n.Node, Math.Max(y, n.Year)); n.Mine = C.Designs.Count(d => d.Status == 2 && Math.Abs(d.Node - n.Node) < 1e-6);
                if (i < NodeUse.Length) n.Use = Loc.De || NodeUse[i].Length < 2 ? NodeUse[i][0] : NodeUse[i][1];
                res.Add(n);
            }
            return res;
        }

        static string NodeKey(double n) => "node" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>Meldet neue Fertigung am Tag ihrer Einführung und kündigt sie ein Jahr vorher an. Alte Techniken gelten als bekannt.</summary>
        static void NodeNews()
        {
            for (int i = 0; i < ChipTech.Nodes.Length; i++)
            {
                double n = ChipTech.Nodes[i]; int at = (int)ChipTech.NodeYear[i] * 48; string key = NodeKey(n), soon = key + "soon", name = ChipTech.NodeName(n);
                if (G.Now >= at && !C.EventsShown.Contains(key))
                {
                    C.EventsShown.Add(key);
                    if (G.Now - at > 48 || !ChipTech.Available(G.YearF, false).Contains(n)) continue;
                    var act = C.Designs.Where(d => d.Status == 2).Select(d => (d, s: PlanShrink(d))).Where(x => x.s != null && Math.Abs(x.s.Node - n) < 1e-6 && x.s.Gain > 0).OrderByDescending(x => x.s.Gain).ToList();
                    string what = act.Count > 0 ? Loc.T($" „{act[0].d.Name}“ ließe sich damit verkleinern und würde {G.Price(act[0].s.CostNew)} statt {G.Price(act[0].s.CostNow)} kosten.", $" \"{act[0].d.Name}\" could be shrunk with it and would cost {G.Price(act[0].s.CostNew)} instead of {G.Price(act[0].s.CostNow)}.") : "";
                    News.Add(Loc.T($"Neue Chip-Fertigung verfügbar: {name}.", $"New chip process available: {name}."), News.Market, -1, true);
                    var d0 = Decisions.Push("chip_node", Loc.T($"Neue Fertigung: {name}", $"New process: {name}"),
                        Loc.T($"Ab sofort kannst du Chips in <b>{name}</b> fertigen lassen. Neue Entwürfe werden damit schneller und kleiner. Im ersten Jahr gibt es noch etwas mehr Ausschuss.{what}", $"From now on you can have chips made in <b>{name}</b>. New designs become faster and smaller with it. In the first year there is still a little more waste.{what}"),
                        Loc.T("Zur Halbleitersparte", "To the chip division"), Loc.T("Alles klar", "Got it"));
                    if (d0 != null) d0.ExpireWeek = G.Now + 8;
                }
                else if (G.Now < at && at - G.Now <= 48 && !C.EventsShown.Contains(soon))
                {
                    C.EventsShown.Add(soon);
                    News.Add(Loc.T($"Ausblick: In etwa {Math.Max(1, (at - G.Now) / 4)} Monaten kommt die Chip-Fertigung {name}.", $"Outlook: the {name} chip process arrives in about {Math.Max(1, (at - G.Now) / 4)} months."), News.Market, -1, true);
                }
            }
        }

        // ================================================================== Fabrikrechner
        public class FabCase { public double Node, Cost, Fixed, Need, Capacity, SavedMonth, ExternMonth, Net, Payback, NeedForTen; public int Size, Weeks; }
        /// <summary>So viele Wafer im Monat brauchen deine Chips in dieser Fertigung gerade.</summary>
        public static double WafersMonth(double node) => C.Designs.Where(d => d.Status == 2 && Math.Abs(d.Node - node) < 1e-6).Sum(d => d.UnitsWeek / Math.Max(1, ChipTech.GoodDies(d.Node, G.YearF, d.Area))) * 4;
        public static FabCase CheckFab(double node, int size)
        {
            double y = G.YearF; var f = new FabCase { Node = node, Size = size, Cost = ChipTech.FabCost(y, size, node), Capacity = ChipTech.FabCapacity(size), Weeks = ChipTech.FabBuildWeeks(node, y), Need = WafersMonth(node) };
            double ry = y + f.Weeks / 48.0, wp = ChipTech.WaferPrice(node, ry), used = Math.Min(f.Need, f.Capacity);
            f.Fixed = f.Cost * 0.011; f.SavedMonth = used * wp * 0.7;
            double ext0 = ChipTech.ExternWafers(f.Capacity, node, ry, S.Market.Mood), ext = Math.Min(f.Capacity - used, ext0);
            f.ExternMonth = ext * wp * 0.55; f.Net = f.SavedMonth + f.ExternMonth - f.Fixed;
            // Jahr für Jahr: Deine Chips wandern mit den Nachfolgern in neuere Fertigung, der eigene Bedarf sinkt um etwa 15 % im Jahr
            f.Payback = -1; double left = f.Cost;
            for (int k = 0; k < 20; k++)
            {
                double yy = ry + k, own = used * Math.Pow(0.85, k), w = ChipTech.WaferPrice(node, yy), n = (own * w * 0.7 + Math.Min(f.Capacity - own, ChipTech.ExternWafers(f.Capacity, node, yy, S.Market.Mood)) * w * 0.55 - f.Fixed) * 12;
                if (n >= left) { f.Payback = k + left / n; break; }
                left -= n;
            }
            f.NeedForTen = Math.Max(0, (f.Cost / 120.0 + f.Fixed - ext0 * wp * 0.55) / (wp * 0.7));
            return f;
        }

        /// <summary>Was eine laufende Fabrik im Monat bringt: gesparte Waferkosten und Fremdaufträge minus Fixkosten (ohne Abschreibung).</summary>
        public static double FabMonth(Fab f) { double y = G.YearF, wp = ChipTech.WaferPrice(f.Node, y); return f.UsedWeek * 4 * wp * 0.7 + f.ExternalWeek * 4 * wp * 0.55 - f.Cost * 0.011; }

        // ================================================================== Empfehlungen
        public class Tip { public string Text = "", Why = "", Button = "", Goto = ""; public double Month; public Func<string> Do; public int DesignId = -1; public bool Rough; }
        static List<Tip> _tips; static string _tipKey = "";
        public static void Touch() { _tipKey = ""; _planKey = ""; }

        public static List<Tip> Tips()
        {
            string key = G.Now + "|" + C.Name + "|" + string.Join(",", C.Designs.Select(d => d.Status + "" + d.PriceTier + (d.PcMarket ? 1 : 0) + (d.Lineup ? 1 : 0))) + "|" + C.OwnConsoles.Count + string.Join(",", C.OwnConsoles.Select(o => o.DesignId)) + "|" + C.Contracts.Count + "|" + C.Chief.Name + "|" + string.Join(",", C.Fabs.Select(f => f.Status));
            if (key == _tipKey && _tips != null) return _tips;
            var l = new List<Tip>(); double y = G.YearF, min = 800 * Econ.Cpi() / Econ.Cpi(1985); EnsureBooks();
            var act = C.Designs.Where(d => d.Status == 2).ToList();
            foreach (var d in act)
            {
                var dd = d; double cur = d.PcMarket ? PcMonth(d, d.PriceTier, d.Lineup) : 0; int best = 0; double bv = double.MinValue;
                for (int t = 0; t < 3; t++) { double v = PcMonth(d, t, d.Lineup); if (v > bv) { bv = v; best = t; } }
                if (d.PcMarket && bv <= 0 && cur < -1) l.Add(new Tip { DesignId = d.Id, Month = -cur, Text = Loc.T($"„{d.Name}“ vom PC-Markt nehmen", $"Take \"{d.Name}\" off the PC market"), Why = Loc.T("Dort kostet er mehr, als er einbringt. In deinen Konsolen bleibt er.", "It costs more than it earns there. It stays in your consoles."), Button = Loc.T("Vom Markt nehmen", "Take off"), Do = () => { dd.PcMarket = false; return null; } });
                else if (d.PcMarket && best != d.PriceTier && bv - cur > Math.Max(min, Math.Abs(cur) * 0.06)) { int bt = best; l.Add(new Tip { DesignId = d.Id, Month = bv - cur, Text = Loc.T($"„{d.Name}“: Preis auf „{ChipTech.TierName(best)}“ stellen", $"\"{d.Name}\": switch price to \"{ChipTech.TierName(best)}\""), Why = best < d.PriceTier ? Loc.T("Billiger verkaufst du so viele mehr, dass am Ende mehr übrig bleibt.", "Cheaper, you sell so many more that more is left in the end.") : Loc.T("Teurer verkaufst du weniger, verdienst aber an jedem Chip mehr.", "Pricier, you sell fewer but earn more on each chip."), Button = Loc.T("Preis ändern", "Change price"), Do = () => { dd.PriceTier = bt; return null; } }); }
                else if (!d.PcMarket && bv > min) { int bt = best; l.Add(new Tip { DesignId = d.Id, Month = bv, Text = Loc.T($"„{d.Name}“ am PC-Markt verkaufen", $"Sell \"{d.Name}\" on the PC market"), Why = Loc.T($"Mit „{ChipTech.TierName(best)}“ verdient er dort Geld.", $"With \"{ChipTech.TierName(best)}\" it earns money there."), Button = Loc.T("Verkaufen", "Sell"), Do = () => { dd.PcMarket = true; dd.PriceTier = bt; return null; } }); }
                if (d.PcMarket && CanLineup(d, out _))
                {
                    double g = PcMonth(d, best, true) - Math.Max(0, bv), c = LineupCost(d);
                    if (g > min && g * 18 > c) l.Add(new Tip { DesignId = d.Id, Month = g, Text = Loc.T($"„{d.Name}“ in drei Modellen anbieten", $"Offer \"{d.Name}\" in three models"), Why = Loc.T($"Kostet einmal {G.MoneyShort(c)}. Die besten Chips verkaufst du teurer, schwächere billiger statt gar nicht.", $"One-off cost {G.MoneyShort(c)}. You sell the best chips at a premium and weaker ones cheaply instead of not at all."), Button = Loc.T("Einführen", "Introduce"), Do = () => StartLineup(dd) });
                }
                var sh = PlanShrink(d);
                if (sh != null && sh.Gain > sh.Budget * 0.5 && sh.Gain > min * 12) l.Add(new Tip { DesignId = d.Id, Month = (sh.Gain + sh.Budget) / 24, Text = Loc.T($"„{d.Name}“ verkleinern", $"Shrink \"{d.Name}\""), Why = Loc.T($"In {ChipTech.NodeName(sh.Node)} kostet er {G.Price(sh.CostNew)} statt {G.Price(sh.CostNow)}. Einmalig {G.MoneyShort(sh.Budget)}, fertig in {G.Weeks(sh.Weeks)}.", $"In {ChipTech.NodeName(sh.Node)} it costs {G.Price(sh.CostNew)} instead of {G.Price(sh.CostNow)}. {G.MoneyShort(sh.Budget)} once, done in {G.Weeks(sh.Weeks)}."), Button = Loc.T("Verkleinern", "Shrink"), Do = () => StartShrink(dd), Rough = true });
            }
            // Eigene Konsolen: billigster passender Chip je Platz
            foreach (var p in OwnConsoles().Where(p => p.isUnlocked))
            {
                double b = ConsoleBase(p), w = ConsoleWeek(p); if (b <= 0 || w <= 0) continue; var pp = p;
                foreach (int slot in new[] { 0, 1, 2 })
                {
                    if (C.OwnConsoles.Any(o => o.PlatformId == p.myID && o.Slot == 3) && slot <= 1) continue;
                    var cur = C.OwnConsoles.FirstOrDefault(o => o.PlatformId == p.myID && o.Slot == slot); double now = cur?.SavingPerUnit ?? 0;
                    var cand = act.Where(d => SlotOf(d.Type) == slot).OrderBy(UnitCost).FirstOrDefault(); if (cand == null || cur != null && cur.DesignId == cand.Id) continue;
                    double s = b * SlotShare(slot) - UnitCost(cand) * 1.03; if (s - now < 0.5 || (s - now) * w * 4 < min) continue;
                    l.Add(new Tip { DesignId = cand.Id, Month = (s - now) * w * 4, Text = Loc.T($"„{cand.Name}“ in {p.GetName()} einbauen", $"Fit \"{cand.Name}\" into {p.GetName()}"), Why = Loc.T($"Spart {G.Price(s - now)} je verkaufter Konsole.", $"Saves {G.Price(s - now)} per console sold."), Button = Loc.T("Einbauen", "Fit"), Do = () => AssignOwnConsole(pp, cand) });
                }
            }
            // Nachfolger
            foreach (var g in act.GroupBy(d => d.Type))
            {
                var top = g.OrderByDescending(d => d.Score).First(); double rel = ChipTech.Rel(top, y);
                if (rel >= 0.8 || C.Designs.Any(d => d.Status <= 1 && d.Type == g.Key && !d.Shrink) || !ChipTech.TypeAvailable(g.Key, y, out _)) continue;
                var pl = Proposals(g.Key, Consoles().Any ? 2 : 0, top.Id).OrderByDescending(p => p.Total).FirstOrDefault(); if (pl == null || pl.Total <= 0) continue;
                l.Add(new Tip { DesignId = top.Id, Month = pl.Total / 36, Rough = true, Goto = "design:" + top.Id, Text = Loc.T($"Nachfolger für „{top.Name}“ beginnen", $"Start a successor to \"{top.Name}\""), Why = Loc.T($"Er schafft nur noch {G.Pct(rel, 0)} des besten Chips am Markt. Ein Nachfolger könnte über seine Lebenszeit etwa {G.MoneyShort(pl.Total)} bringen.", $"It only reaches {G.Pct(rel, 0)} of the best chip on the market. A successor could bring about {G.MoneyShort(pl.Total)} over its life."), Button = Loc.T("Vorschläge zeigen", "Show proposals") });
            }
            if (act.Count == 0 && !C.Designs.Any(d => d.Status <= 1)) l.Add(new Tip { Goto = "design:-1", Text = Loc.T("Den ersten Chip entwerfen", "Design your first chip"), Why = Loc.T("Ohne Chip verdient die Sparte nichts, das Team kostet aber jeden Monat Geld.", "Without a chip the division earns nothing, but the team costs money every month."), Button = Loc.T("Vorschläge zeigen", "Show proposals") });
            // Kunden
            if (act.Count > 0)
            {
                Customer bc = null; Offer bo = null; ChipDesign bd = null;
                foreach (var c in Customers()) foreach (var d in act.Where(d => d.Type != 2 || c.Kind == 0)) { var o = MakeOffer(c, d, 1); if (o.Block == null && o.Year > 0 && (bo == null || o.Year * o.Chance > bo.Year * bo.Chance)) { bc = c; bo = o; bd = d; } }
                if (bo != null && bo.Chance >= 0.2 && bo.Year * bo.Chance / 12 > min) l.Add(new Tip { Goto = "customers", Rough = true, Month = bo.Year * bo.Chance / 12, Text = Loc.T($"{bc.Name} „{bd.Name}“ anbieten", $"Offer \"{bd.Name}\" to {bc.Name}"), Why = Loc.T($"Chance etwa {G.Pct(bo.Chance, 0)}, bei Erfolg rund {G.MoneyShort(bo.Year)} Gewinn im Jahr.", $"About {G.Pct(bo.Chance, 0)} chance, if it works around {G.MoneyShort(bo.Year)} profit a year."), Button = Loc.T("Zu den Kunden", "To customers") });
            }
            // Lizenzen
            if (y >= 1990) foreach (var d in act.Where(d => d.Type != 2 && ChipTech.Rel(d, y) >= 0.6 && !C.Licenses.Any(x => x.Active && x.DesignId == d.Id))) { var dd = d; l.Add(new Tip { DesignId = d.Id, Month = LicenseUpfront(d) / 24, Rough = true, Text = Loc.T($"„{d.Name}“ lizenzieren", $"License \"{d.Name}\""), Why = Loc.T($"Bringt sofort etwa {G.MoneyShort(LicenseUpfront(d))} und danach Gebühren.", $"Brings about {G.MoneyShort(LicenseUpfront(d))} at once and royalties afterwards."), Button = Loc.T("Lizenzieren", "License"), Do = () => License(dd) }); }
            // Fabrik
            foreach (double n in act.Select(d => d.Node).Distinct()) { if (C.Fabs.Any(f => f.Status <= 1 && Math.Abs(f.Node - n) < 1e-6) || !ChipTech.Available(y, true).Contains(n)) continue; var f = CheckFab(n, 0); if (f.Payback > 0 && f.Payback < 6 && f.SavedMonth > f.Fixed * 0.5) l.Add(new Tip { Goto = "fab:" + n.ToString(System.Globalization.CultureInfo.InvariantCulture), Rough = true, Month = f.Net, Text = Loc.T($"Eigene Fabrik für {ChipTech.NodeName(n)} prüfen", $"Consider an own fab for {ChipTech.NodeName(n)}"), Why = Loc.T($"Sie wäre nach etwa {f.Payback:0.0} Jahren bezahlt.", $"It would be paid off after about {f.Payback:0.0} years."), Button = Loc.T("Zum Rechner", "To the calculator") }); }
            foreach (var f in C.Fabs.Where(f => f.Status == 1 && G.Now - f.ReadyWeek > 48))
            {
                double net = FabMonth(f); if (net >= 0) continue; var ff = f;
                // Lohnt sich die Schließung gegenüber zwei weiteren Jahren Verlust?
                if (-net * 24 > f.Cost * 0.03) l.Add(new Tip { Month = -net, Text = Loc.T($"Fabrik „{f.Name}“ schließen", $"Close the fab \"{f.Name}\""), Why = Loc.T($"Sie kostet mehr, als sie spart und an Aufträgen einbringt. Schließen kostet einmal {G.MoneyShort(f.Cost * 0.03)}.", $"It costs more than it saves and earns from orders. Closing costs {G.MoneyShort(f.Cost * 0.03)} once."), Button = Loc.T("Schließen", "Close"), Do = () => CloseFab(ff) });
            }
            if (C.Chief.Name == "") l.Add(new Tip { Goto = "team", Text = Loc.T("Chefentwickler einstellen", "Hire a chief architect"), Why = Loc.T("Macht alle neuen Chips bis zu 7 % schneller und senkt das Risiko.", "Makes all new chips up to 7% faster and lowers the risk."), Button = Loc.T("Leute ansehen", "See people") });
            _tips = l.OrderByDescending(t => t.Month).ToList(); _tipKey = key; return _tips;
        }

        // ================================================================== Hinweise für Leiste und Cockpit
        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!Founded) yield break;
            foreach (var d in C.Designs.Where(d => d.Status == 2).ToList())
            {
                var h = Check(d);
                if (h.Uses.Count == 0 && G.Now - d.ReleaseWeek > 4) yield return new Reports.Alert { Level = 1, Bar = "chips", Link = "w:Semi:1", Entry = "w:Semi:1", Text = Loc.T($"„{d.Name}“ wird nirgends verkauft oder eingebaut", $"\"{d.Name}\" isn't sold or used anywhere") };
                else if (d.PcMarket && h.PcMonth < -2000 * Econ.Cpi() / Econ.Cpi(1985)) yield return new Reports.Alert { Level = 1, Bar = "chips", Link = "w:Semi:0", Entry = "w:Semi:0", Text = Loc.T($"„{d.Name}“ macht am PC-Markt {G.MoneyShort(-h.PcMonth)} Verlust im Monat", $"\"{d.Name}\" loses {G.MoneyShort(-h.PcMonth)} a month on the PC market") };
            }
        }
    }
}
