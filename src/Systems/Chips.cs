using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Halbleitersparte: Chips entwerfen, beim Auftragsfertiger oder in eigenen Fabriken fertigen, am PC-Markt verkaufen,
    /// in eigene Konsolen einbauen, an NPC-Konsolenhersteller liefern, Designs lizenzieren, Fabriken ausgliedern.
    /// </summary>
    public static partial class Chips
    {
        static ModState S => State.S;
        static ChipState C => State.S.X.Chip;
        public static bool On => S != null && Cfg.Chips.Value;
        public static bool Founded => On && C.Founded;
        /// <summary>Öffnet das Halbleiterfenster (gesetzt von der Oberfläche).</summary>
        public static Action OpenWindow;

        public static void RegisterHandlers()
        {
            Decisions.Register("chip_tender", OnTender);
            Decisions.Register("chip_patent", OnPatent);
            Decisions.Register("chip_node", (d, o) => { if (o == 0) OpenWindow?.Invoke(); });
        }

        // ================================================================== Buchungen mit Spartenergebnis
        static void Pay(double a, Book b, string k) { if (a <= 0) return; G.Pay(a, b, k); C.ProfitMonth -= a; C.ProfitYear -= a; }
        static void Earn(double a, Book b, string k) { if (a <= 0) return; G.Earn(a, b, k); C.RevenueMonth += a; C.RevenueYear += a; C.ProfitMonth += a; C.ProfitYear += a; }
        static void NonCashCost(double a, Book b, string k) { if (a <= 0) return; G.BookNonCash(a, b, k); C.ProfitMonth -= a; C.ProfitYear -= a; }
        static void NonCashGain(double a, string k) { if (a <= 0) return; G.BookNonCash(a, Book.ChipDeals, k); C.ProfitMonth += a; C.ProfitYear += a; }

        // ================================================================== Sparte
        public static double FoundCost() => 2e6 * Econ.Cpi() + 0.05 * ChipTech.RefDesignCost(0, ChipTech.Leading(G.YearF), 1);
        public static double StaffMonthly() => 12 * Econ.AvgWage(G.YearF) * 1.4 / 12.0;

        public static string Found(string name)
        {
            if (!On) return Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.");
            if (C.Founded) return Loc.T("Die Sparte gibt es bereits.", "The division already exists.");
            double cost = FoundCost();
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld für die Gründung.", "Not enough money to found the division.");
            Pay(cost, Book.ChipRnD, "chip.found");
            C.Founded = true; C.FoundedWeek = G.Now; C.Name = string.IsNullOrWhiteSpace(name) ? G.CompanyName + " Semiconductor" : name.Trim();
            News.Add(Loc.T($"{G.CompanyName} gründet die Halbleitersparte „{C.Name}“.", $"{G.CompanyName} founds its semiconductor division \"{C.Name}\"."), News.Company, G.PlayerId, true);
            return null;
        }

        // ================================================================== Entwürfe
        public class Forecast
        {
            public double RelLow, RelHigh, Rel, Area, UnitCost, Price, Margin, Respin, ReleaseYear, Yield, BudgetRatio, TimeRatio;
            public List<string> Notes = new List<string>();
        }

        /// <summary>Richtwerte für Kosten und Zeit. Ein Nachfolger nutzt Technik des Vorgängers weiter: 20 % billiger, 15 % schneller.</summary>
        public static double RefCost(int type, double node, double target, int parent = -1) => ChipTech.RefDesignCost(type, node, target) * (parent >= 0 ? 0.8 : 1);
        public static int RefTime(int type, double year, int parent = -1) => Math.Max(10, (int)Math.Round(ChipTech.RefWeeks(type, year) * (parent >= 0 ? 0.85 : 1)));

        static readonly double[] FocusPerf = { 1, 1.06, 0.98, 0.96 }, FocusArea = { 1, 1.12, 0.97, 0.84 };
        public static string FocusName(int f) => f == 1 ? Loc.T("Höchstleistung", "Top performance") : f == 2 ? Loc.T("Stromsparend", "Low power") : f == 3 ? Loc.T("Günstig herzustellen", "Cheap to make") : Loc.T("Ausgewogen", "Balanced");
        public static string FocusInfo(int f) => f == 1 ? Loc.T("+6 % Leistung, aber ein größerer und teurerer Chip.", "+6% performance, but a bigger, pricier chip.")
            : f == 2 ? Loc.T("In Handhelds 10 % schneller, ab 1992 zahlen PC-Käufer 4 % mehr (Laptops). 2 % weniger Leistung.", "10% faster in handhelds, from 1992 PC buyers pay 4% more (laptops). 2% less performance.")
            : f == 3 ? Loc.T("16 % kleinerer Chip, also billiger. 4 % weniger Leistung.", "16% smaller chip, so cheaper. 4% less performance.") : Loc.T("Keine besonderen Stärken oder Schwächen.", "No particular strengths or weaknesses.");

        static double Quality(int type, double node, double target, double budget, int weeks, double year, out double b, out double t, int focus = 0, int parent = -1)
        {
            b = budget / Math.Max(1, RefCost(type, node, target, parent));
            t = weeks / (double)Math.Max(1, RefTime(type, year, parent));
            double be = G.Clamp(0.7 + 0.3 * Math.Sqrt(b), 0.7, 1.12);
            double te = G.Clamp(0.75 + 0.25 * Math.Pow(t, 0.7), 0.7, 1.06);
            double se = 0.85 + C.Skill / 100.0 * 0.25;
            return ChipTech.NodeFactor(node, year) * be * te * se * FocusPerf[G.Clamp(focus, 0, 3)] * ChiefPerf(type);
        }

        static double RespinChance(double node, double target, double t, double year, int type = -1, int parent = -1, bool shrink = false)
        {
            if (shrink) return 0.08;
            double p = 0.12 + Math.Max(0, target - 1) * 0.6 - (C.Skill - 50) / 400.0;
            if (ChipTech.Age(node, year) < 1) p += 0.1;
            if (t < 0.8) p += 0.15;
            p -= ChiefSafety(type);
            if (parent >= 0) p *= 0.6;
            return G.Clamp(p, 0.03, 0.6);
        }

        public static Forecast Predict(int type, double node, double target, double budget, int weeks, int focus = 0, int parent = -1)
        {
            var f = new Forecast();
            double y = G.YearF;
            f.ReleaseYear = y + weeks / 48.0;
            double q = Quality(type, node, target, budget, weeks, y, out f.BudgetRatio, out f.TimeRatio, focus, parent);
            f.Rel = target * q;
            f.RelLow = f.Rel * 0.92; f.RelHigh = f.Rel * 1.08;
            f.Area = Math.Max(4, ChipTech.Area(type, target, node, y) * FocusArea[G.Clamp(focus, 0, 3)]);
            f.Yield = ChipTech.Yield(node, f.ReleaseYear, f.Area);
            f.UnitCost = ChipTech.WaferPrice(node, f.ReleaseYear) / ChipTech.GoodDies(node, f.ReleaseYear, f.Area) + ChipTech.PackTest(type, f.ReleaseYear) + ChipTech.Overhead(type, f.ReleaseYear);
            var tmp = new ChipDesign { Type = type, Score = ChipTech.MarketBest(type, f.ReleaseYear) * f.Rel, PriceTier = 1, Focus = focus };
            f.Price = PcPrice(tmp, f.ReleaseYear);
            f.Margin = f.Price > 0 ? 1 - f.UnitCost / f.Price : 0;
            f.Respin = RespinChance(node, target, f.TimeRatio, y, type, parent);
            if (f.BudgetRatio < 0.7) f.Notes.Add(Loc.T("Budget knapp: das Team muss Abstriche machen.", "Tight budget: the team will cut corners."));
            if (f.BudgetRatio > 1.6) f.Notes.Add(Loc.T("Viel Geld bringt hier kaum noch Leistung.", "More money barely adds performance here."));
            if (f.TimeRatio < 0.8) f.Notes.Add(Loc.T("Sehr kurze Entwicklung: hohes Risiko, dass der erste Testchip nicht läuft.", "Very short schedule: high risk of design bugs."));
            if (node > ChipTech.Leading(y)) f.Notes.Add(Loc.T("Ältere Fertigung: günstiger und sicherer, aber langsamer und größer.", "Older node: cheaper and safer, but slower and bigger."));
            if (ChipTech.Age(node, y) < 1) f.Notes.Add(Loc.T("Neueste Fertigung: anfangs viel Ausschuss und mehr Risiko.", "Newest node: poor initial yield, respin risk."));
            if (f.Margin < 0.3) f.Notes.Add(Loc.T("Wenig Gewinn je Chip: Er ist für seinen Preis zu groß.", "Low margin: the chip is too big for its price."));
            if (type == 0 && y >= 1982) f.Notes.Add(Loc.T("PC-Prozessoren zahlen 5 % x86-Lizenzgebühr.", "PC processors pay a 5% x86 royalty."));
            return f;
        }

        public static string StartDesign(string name, int type, double node, double target, double budget, int weeks, int focus = 0, int parent = -1)
        {
            if (!Founded) return Loc.T("Zuerst die Halbleitersparte gründen.", "Found the semiconductor division first.");
            if (!ChipTech.TypeAvailable(type, G.YearF, out string why)) return why;
            if (!ChipTech.Available(G.YearF, false).Concat(OwnFabNodes()).Contains(node)) return Loc.T("Diese Fertigung ist nicht verfügbar.", "This process node is not available.");
            if (C.Designs.Count(d => d.Status <= 1) >= 3 + C.Completed / 4) return Loc.T("Das Team arbeitet schon an zu vielen Entwürfen.", "The team is already working on too many designs.");
            if (!G.CanPay(budget / Math.Max(1, weeks) * 8)) return Loc.T("Nicht genug Geld für die ersten Wochen.", "Not enough money for the first weeks.");
            double y = G.YearF;
            var par = C.Designs.FirstOrDefault(x => x.Id == parent && x.Type == type && x.Status >= 2 && x.Status != 3); if (par == null) parent = -1;
            double q = Quality(type, node, target, budget, weeks, y, out _, out _, focus, parent) * Math.Exp(G.Gauss() * 0.05);
            var d = new ChipDesign
            {
                Id = C.NextDesignId++, Name = string.IsNullOrWhiteSpace(name) ? DefaultName(type) : name.Trim(), Type = type, Node = node, Target = target,
                Budget = budget, Weeks = weeks, StartWeek = G.Now, Quality = q, Area = Math.Max(4, ChipTech.Area(type, target, node, y) * FocusArea[G.Clamp(focus, 0, 3)]),
                Focus = focus, ParentId = parent, Gen = par != null ? par.Gen + 1 : 1,
                Score = ChipTech.MarketBest(type, y + weeks / 48.0) * target * q,
            };
            var fab = C.Fabs.FirstOrDefault(f => f.Status <= 2 && Math.Abs(f.Node - node) < 1e-6);
            if (fab != null) d.FabId = fab.Id;
            C.Designs.Add(d);
            News.Add(Loc.T($"Chip-Entwurf „{d.Name}“ ({ChipTech.TypeShort(type)}, {ChipTech.NodeName(node)}) gestartet.", $"Chip design \"{d.Name}\" ({ChipTech.TypeShort(type)}, {ChipTech.NodeName(node)}) started."), News.Company, G.PlayerId);
            return null;
        }

        /// <summary>Name für den Nachfolger: Zahl am Ende hochzählen („GX 110“ → „GX 120“, „Core 2“ → „Core 3“).</summary>
        public static string NextName(ChipDesign d)
        {
            string n = d.Name.Trim(); int i = n.Length; while (i > 0 && char.IsDigit(n[i - 1])) i--;
            if (i == n.Length || !long.TryParse(n.Substring(i), out long v)) return n + " II";
            long step = v >= 1000 ? 100 : v >= 100 ? 10 : 1; string res;
            do { v += step; res = n.Substring(0, i) + v; } while (C.Designs.Any(x => x.Name == res));
            return res;
        }

        public static string DefaultName(int type)
        {
            string b = C.Name.Split(' ')[0];
            int n = C.Designs.Count(d => d.Type == type) + 1;
            return b + " " + (type == 0 ? "Core" : type == 1 ? "Vision" : type == 2 ? "Sonic" : "Fusion") + " " + n;
        }

        public static void Cancel(ChipDesign d)
        {
            if (d == null || d.Status > 1) return;
            d.Status = 3;
            News.Add(Loc.T($"Chip-Entwurf „{d.Name}“ eingestellt ({G.MoneyShort(d.Spent)} ausgegeben).", $"Chip design \"{d.Name}\" cancelled ({G.MoneyShort(d.Spent)} spent)."), News.Company, G.PlayerId);
        }

        public static void Retire(ChipDesign d)
        {
            if (d == null || d.Status != 2) return;
            d.Status = 4; d.Share = 0;
            foreach (var oc in C.OwnConsoles.Where(o => o.DesignId == d.Id).ToList()) C.OwnConsoles.Remove(oc);
        }

        public static double Progress(ChipDesign d) => d.Status >= 2 ? 1 : G.Clamp((G.Now - d.StartWeek) / (double)Math.Max(1, d.Weeks + d.ExtraWeeks), 0, 1);

        static void WeeklyDesigns()
        {
            foreach (var d in C.Designs.Where(x => x.Status <= 1).ToList())
            {
                double burn = d.Budget / Math.Max(1, d.Weeks) * (d.Status == 1 ? 0.6 : 1);
                Pay(burn, Book.ChipRnD, "chip.design"); d.Spent += burn;
                int age = G.Now - d.StartWeek;
                if (!d.TapedOut && age >= d.Weeks * 0.85)
                {
                    d.TapedOut = true;
                    double t = d.Weeks / (double)Math.Max(1, RefTime(d.Type, G.YearF, d.ParentId));
                    if (G.Chance(RespinChance(d.Node, d.Target, t, G.YearF, d.Type, d.ParentId, d.Shrink)))
                    {
                        d.Status = 1; d.Respins++;
                        int extra = UnityEngine.Random.Range(8, 17);
                        d.ExtraWeeks += extra;
                        News.Add(Loc.T($"Der erste Testchip von „{d.Name}“ läuft nicht. Die Nachbesserung dauert etwa {extra} Wochen und kostet extra.", $"Tape-out of \"{d.Name}\": bug in first silicon. A respin costs about {extra} weeks and new masks."), News.Company, G.PlayerId, true);
                    }
                    else News.Add(Loc.T($"Der erste Testchip von „{d.Name}“ läuft einwandfrei.", $"Tape-out of \"{d.Name}\" succeeded – first silicon works."), News.Company, G.PlayerId);
                }
                if (age >= d.Weeks + d.ExtraWeeks) Complete(d);
            }
        }

        static void Complete(ChipDesign d)
        {
            d.Status = 2; d.ReleaseWeek = G.Now;
            C.Completed++;
            if (!d.Shrink) C.Skill = Math.Min(95, C.Skill + (C.Chief.Name != "" ? 7.5 : 6) * (1 - C.Skill / 100.0) + (d.Target > 1.05 ? 1 : 0));
            if (d.Shrink) TakeOver(d);
            double rel = ChipTech.Rel(d, G.YearF);
            d.UnitCostLast = UnitCost(d);
            string best = ChipTech.BestRival(d.Type);
            News.Add(Loc.T($"„{d.Name}“ ist fertig: Leistung {G.Pct(rel, 0)} der Marktspitze{(best != "" ? " (" + best + ")" : "")}, Stückkosten etwa {G.Price(d.UnitCostLast)}.",
                           $"\"{d.Name}\" is done: {G.Pct(rel, 0)} of the market leader{(best != "" ? " (" + best + ")" : "")}, unit cost about {G.Price(d.UnitCostLast)}."), News.Company, G.PlayerId, true);
            if (rel >= 1.1) Reputation.Change(1, Loc.T("Leistungsstarker Chip", "High-performance chip"));
        }

        // ================================================================== Fertigung
        public static Fab FabOf(ChipDesign d) => d.FabId < 0 ? null : C.Fabs.FirstOrDefault(f => f.Id == d.FabId && f.Status <= 2 && f.Status != 0);
        public static IEnumerable<double> OwnFabNodes() => S == null ? Enumerable.Empty<double>() : C.Fabs.Where(f => f.Status <= 2).Select(f => f.Node);

        /// <summary>Waferkosten für eigene Chips je nach Quelle (eigene Fabrik nur variable Kosten).</summary>
        public static double WaferCost(ChipDesign d, double year)
        {
            var f = FabOf(d);
            double p = ChipTech.WaferPrice(d.Node, year);
            if (f == null) return p;
            return f.Status == 2 ? p * 0.95 : p * 0.3;
        }

        public static double UnitCost(ChipDesign d) => UnitCost(d, G.YearF);
        public static double UnitCost(ChipDesign d, double year) => WaferCost(d, year) / ChipTech.GoodDies(d.Node, year, d.Area) + ChipTech.PackTest(d.Type, year) + ChipTech.Overhead(d.Type, year);

        /// <summary>Zugeteilte Kapazität beim Auftragsfertiger (Wafer pro Woche). Große Kunden bekommen mehr.</summary>
        public static double FoundryAllocWeek()
        {
            return FoundryAllocAt(G.YearF, Math.Max(C.FoundrySpendLastYear, C.FoundrySpendYear));
        }
        static double FoundryAllocAt(double y, double spend)
        {
            double wp = Math.Max(500, ChipTech.WaferPrice(ChipTech.Leading(y), y));
            double monthly = y < 1987 ? 800 + spend / wp / 12 * 0.5 : 3000 + spend / wp / 12 * 1.3;
            return G.Clamp(monthly, 800, 160000) * ChipTech.AllocFactor(y) / 4.0;
        }

        public static double FabNbv(Fab f) => Math.Max(0, f.Cost - f.Depreciated);

        public static string BuildFab(double node, int size, string name)
        {
            if (!Founded) return Loc.T("Zuerst die Halbleitersparte gründen.", "Found the semiconductor division first.");
            if (!ChipTech.Available(G.YearF, true).Contains(node)) return Loc.T("Dieser Knoten ist für eigene Fabriken nicht verfügbar.", "This node is not available for own fabs.");
            if (C.Completed < 1) return Loc.T("Eine eigene Fabrik lohnt sich erst nach dem ersten fertigen Chip.", "An own fab only makes sense after your first finished chip.");
            double cost = ChipTech.FabCost(G.YearF, size, node);
            int weeks = ChipTech.FabBuildWeeks(node, G.YearF);
            if (!G.CanPay(cost * 0.1)) return Loc.T($"Für den Baustart werden etwa {G.MoneyShort(cost * 0.1)} benötigt.", $"Starting construction needs about {G.MoneyShort(cost * 0.1)}.");
            var f = new Fab
            {
                Id = C.NextFabId++, Name = string.IsNullOrWhiteSpace(name) ? C.Name.Split(' ')[0] + " Fab " + C.NextFabId : name.Trim(), Node = node, Size = size,
                Capacity = ChipTech.FabCapacity(size), BuildStart = G.Now, ReadyWeek = G.Now + weeks, CostPlanned = cost, Status = 0
            };
            C.Fabs.Add(f);
            News.Add(Loc.T($"{G.CompanyName} baut die Chipfabrik „{f.Name}“ ({ChipTech.NodeName(node)}, {G.MoneyShort(cost)}). Fertigstellung in etwa {weeks / 48.0:0.0} Jahren.", $"{G.CompanyName} is building the fab \"{f.Name}\" ({ChipTech.NodeName(node)}, {G.MoneyShort(cost)}). Completion in about {weeks / 48.0:0.0} years."), News.Company, G.PlayerId, true);
            return null;
        }

        public static double SpinValue(Fab f)
        {
            double util = f.Capacity > 0 ? G.Clamp((f.UsedWeek + f.ExternalWeek) * 4 / f.Capacity, 0, 1) : 0;
            return FabNbv(f) * G.Clamp(0.8 + util * 0.5 + S.Market.Mood * 0.15, 0.6, 1.5);
        }

        /// <summary>Fabrik als eigene Firma abspalten (wie AMD → GlobalFoundries 2009): Anteil verkaufen, weiter dort fertigen.</summary>
        public static string SpinOff(Fab f, double sell)
        {
            if (f == null || f.Status != 1) return Loc.T("Nur laufende Fabriken lassen sich ausgliedern.", "Only operating fabs can be spun off.");
            sell = G.Clamp(sell, 0.25, 0.95);
            double value = SpinValue(f);
            double proceeds = value * sell;
            double book = FabNbv(f) * sell;
            G.CapitalFlow(proceeds, "Ausgliederung " + f.Name);
            if (proceeds >= book) NonCashGain(proceeds - book, "fab.spin"); else NonCashCost(book - proceeds, Book.FabDepreciation, "fab.spinloss");
            f.Status = 2; f.Stake = 1 - sell; f.SpinWeek = G.Now;
            f.SpinName = f.Name.Replace("Fab", "Foundries");
            News.Add(Loc.T($"„{f.Name}“ wird als {f.SpinName} ausgegliedert: Investoren zahlen {G.MoneyShort(proceeds)} für {G.Pct(sell, 0)}. Deine Chips werden dort weiter gefertigt (Waferpreis −5 %).",
                           $"\"{f.Name}\" is spun off as {f.SpinName}: investors pay {G.MoneyShort(proceeds)} for {G.Pct(sell, 0)}. Your chips are still made there (wafer price −5%)."), News.Company, G.PlayerId, true);
            return null;
        }

        public static string CloseFab(Fab f)
        {
            if (f == null || (f.Status != 1 && f.Status != 0)) return Loc.T("Diese Fabrik lässt sich nicht stilllegen.", "This fab can't be closed.");
            Pay(Math.Max(f.Cost, f.CostPlanned * 0.2) * 0.03, Book.FabOps, "fab.close");
            NonCashCost(FabNbv(f), Book.FabDepreciation, "fab.depr");
            f.Depreciated = f.Cost; f.Status = 3;
            foreach (var d in C.Designs.Where(x => x.FabId == f.Id)) d.FabId = -1;
            News.Add(Loc.T($"Die Chipfabrik „{f.Name}“ wird stillgelegt.", $"The fab \"{f.Name}\" is being closed."), News.Company, G.PlayerId, true);
            return null;
        }

        public static string SetSource(ChipDesign d, int fabId)
        {
            if (fabId < 0) { d.FabId = -1; return null; }
            var f = C.Fabs.FirstOrDefault(x => x.Id == fabId);
            if (f == null || f.Status == 3) return Loc.T("Fabrik nicht verfügbar.", "Fab not available.");
            if (Math.Abs(f.Node - d.Node) > 1e-6) return Loc.T("Die Fabrik fertigt einen anderen Knoten.", "The fab runs a different node.");
            d.FabId = f.Id; return null;
        }

        // ================================================================== Absatz: eigene Konsolen
        public static int SlotOf(int type) => type;   // 0 CPU, 1 GPU, 2 Sound, 3 SoC
        static double SlotShare(int slot) => slot == 0 ? 0.12 : slot == 1 ? 0.16 : slot == 2 ? 0.03 : 0.26;
        public static string SlotName(int s) => ChipTech.TypeShort(s);
        static readonly Dictionary<int, double> _consoleSaving = new Dictionary<int, double>(), _consoleBase = new Dictionary<int, double>();

        public static IEnumerable<platformScript> OwnConsoles() => G.Platforms.Where(p => p.ownerID == G.PlayerId && !p.vomMarktGenommen && (p.typ == 1 || p.typ == 2));

        /// <param name="perfDelta">Aus der Konsolenentwicklung: Leistungsänderung, die schon in der Konsole steckt.
        /// Ohne Angabe (Chip-Fenster) wird sie bei Konsolen in Entwicklung hier eingerechnet.</param>
        public static string AssignOwnConsole(platformScript p, ChipDesign d, int perfDelta = int.MinValue)
        {
            if (!Founded) return Loc.T("Zuerst die Halbleitersparte gründen.", "Found the semiconductor division first.");
            if (!p || p.ownerID != G.PlayerId) return Loc.T("Nur für eigene Konsolen.", "Only for your own consoles.");
            if (d == null || d.Status != 2) return Loc.T("Nur fertige Chips lassen sich verbauen.", "Only finished chips can be used.");
            int slot = SlotOf(d.Type);
            foreach (var old in C.OwnConsoles.Where(o => o.PlatformId == p.myID && (o.Slot == slot || (slot == 3 && o.Slot <= 1) || (slot <= 1 && o.Slot == 3))).ToList())
            {
                if (!p.isUnlocked && old.PerfDelta != 0) p.performancePoints = Math.Max(0, p.performancePoints - old.PerfDelta);
                C.OwnConsoles.Remove(old);
            }
            int delta = 0;
            if (!p.isUnlocked)
            {
                if (perfDelta != int.MinValue) delta = perfDelta;
                else
                {
                    var hw = G.Main ? G.Main.GetComponent<hardware>() : null;
                    foreach (int t in ConsoleChips.HwTypes(d.Type))
                    {
                        int comp = t == 0 ? p.component_cpu : t == 1 ? p.component_gfx : p.component_sfx;
                        if (hw && comp >= 0) delta += ConsoleChips.OwnPerf(d, t, p.typ) - hw.GetPerformance(comp);
                    }
                    p.performancePoints = Math.Max(0, p.performancePoints + delta);
                }
            }
            C.OwnConsoles.Add(new OwnConsoleChip { PlatformId = p.myID, DesignId = d.Id, Slot = slot, AssignedWeek = G.Now, LastUnits = p.units, BeforeLaunch = !p.isUnlocked, PerfDelta = delta });
            double rel = ChipTech.Rel(d, G.YearF);
            if (!p.isUnlocked) { float bonus = (float)G.Clamp((rel - 1) * 20, -5, 10); p.hype = Math.Max(0, Math.Min(100, p.hype + bonus)); }
            UpdateConsoleSavings();
            News.Add(Loc.T($"„{p.GetName()}“ bekommt den eigenen Chip „{d.Name}“ ({SlotName(slot)}).", $"\"{p.GetName()}\" gets the in-house chip \"{d.Name}\" ({SlotName(slot)})."), News.Company, G.PlayerId);
            return null;
        }

        public static void Unassign(OwnConsoleChip oc)
        {
            if (oc == null) return;
            var p = G.Platforms.FirstOrDefault(x => x.myID == oc.PlatformId);
            if (p && !p.isUnlocked && oc.PerfDelta != 0) p.performancePoints = Math.Max(0, p.performancePoints - oc.PerfDelta);
            C.OwnConsoles.Remove(oc);
            UpdateConsoleSavings();
        }

        /// <summary>Ersparnis je Konsole: Anteil des Chips an den Stückkosten minus eigene Herstellkosten.</summary>
        static void UpdateConsoleSavings()
        {
            _consoleSaving.Clear(); _consoleBase.Clear();
            if (S == null || !Cfg.Chips.Value) return;
            foreach (var oc in C.OwnConsoles)
            {
                var p = G.Platforms.FirstOrDefault(x => x.myID == oc.PlatformId);
                var d = C.Designs.FirstOrDefault(x => x.Id == oc.DesignId);
                if (!p || d == null || d.Status != 2) { oc.SavingPerUnit = 0; continue; }
                double baseCost = 0;
                _inBase = true;
                try { baseCost = p.GetAktuellProductionsCosts(); } catch { } finally { _inBase = false; }
                oc.SavingPerUnit = baseCost * SlotShare(oc.Slot) - UnitCost(d) * 1.03;
                _consoleSaving[p.myID] = (_consoleSaving.TryGetValue(p.myID, out var v) ? v : 0) + oc.SavingPerUnit;
                _consoleBase[p.myID] = baseCost;
            }
            // Billiger als 59 $ wird keine Konsole: nur die Ersparnis zählen, die wirklich ankommt
            foreach (var kv in _consoleSaving.ToList())
            {
                double max = Math.Max(0, _consoleBase[kv.Key] - 59);
                if (kv.Value <= max || kv.Value <= 0) continue;
                foreach (var oc in C.OwnConsoles) if (oc.PlatformId == kv.Key && oc.SavingPerUnit > 0) oc.SavingPerUnit *= max / kv.Value;
                _consoleSaving[kv.Key] = max;
            }
        }

        static bool _inBase;
        /// <summary>Postfix auf <c>platformScript.GetAktuellProductionsCosts</c>.</summary>
        public static int AdjustProductionCost(platformScript p, int cost)
        {
            if (_inBase || S == null || !Cfg.Chips.Value || !p || p.ownerID != G.PlayerId) return cost;
            if (!_consoleSaving.TryGetValue(p.myID, out var s) || Math.Abs(s) < 0.5) return cost;
            return Math.Max(59, (int)Math.Round(cost - s));
        }

        // ================================================================== Wöchentliche Produktion
        class Demand { public ChipDesign D; public int Kind; public double Units; public ChipContract K; public OwnConsoleChip O; }

        static int PlatformUnitsDelta(int platformId, ref int last)
        {
            var p = G.Platforms.FirstOrDefault(x => x.myID == platformId);
            if (!p) return 0;
            if (last < 0) { last = p.units; return 0; }
            int delta = Math.Max(0, p.units - last);
            last = p.units;
            return delta;
        }

        static void WeeklyProduction()
        {
            double y = G.YearF;
            var demands = new List<Demand>();
            // 1) Lieferverträge
            foreach (var k in C.Contracts.Where(x => x.Active))
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == k.DesignId);
                if (k.Kind == 1)
                {
                    if (d == null || G.Now >= k.UntilWeek)
                    {
                        k.Active = false;
                        News.Add(Loc.T($"Der Liefervertrag mit {k.Partner} ist ausgelaufen ({G.MoneyShort(k.Revenue)} Umsatz). Unter „Kunden“ kannst du neu anbieten.", $"The supply contract with {k.Partner} has ended ({G.MoneyShort(k.Revenue)} revenue). You can make a new offer under \"Customers\"."), News.Company, G.PlayerId, true);
                        continue;
                    }
                    demands.Add(new Demand { D = d, Kind = 0, Units = k.UnitsPerWeek * Macro.Current * G.Rand(0.9, 1.1), K = k });
                    continue;
                }
                var p = G.Platforms.FirstOrDefault(x => x.myID == k.PlatformId);
                if (d == null || !p || (p.vomMarktGenommen && G.Now - k.StartWeek > 48)) { k.Active = false; continue; }
                int last = k.LastUnits; int u = PlatformUnitsDelta(k.PlatformId, ref last); k.LastUnits = last;
                if (u > 0) demands.Add(new Demand { D = d, Kind = 0, Units = u, K = k });
            }
            // 2) eigene Konsolen
            foreach (var oc in C.OwnConsoles)
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == oc.DesignId);
                if (d == null || d.Status != 2) continue;
                int last = oc.LastUnits; int u = PlatformUnitsDelta(oc.PlatformId, ref last); oc.LastUnits = last;
                oc.UnitsAvg += (u - oc.UnitsAvg) * (oc.UnitsAvg <= 0 ? 1 : 0.15);
                if (u > 0) demands.Add(new Demand { D = d, Kind = 1, Units = u, O = oc });
            }
            // 3) PC- und Mobilmarkt
            foreach (int type in new[] { 0, 1, 2, 3 })
            {
                var list = C.Designs.Where(x => x.Status == 2 && x.Type == type && x.PcMarket).Select(x => new { D = x, T = ChipTech.TargetShare(x, y, C.Brand) }).OrderByDescending(x => x.T).ToList();
                for (int i = 0; i < list.Count; i++)
                {
                    double target = list[i].T * (i == 0 ? 1 : 0.3);
                    var d = list[i].D;
                    d.Share += (target - d.Share) * 0.06;
                    if (d.Share < 0.0002 && target < 0.0002) d.Share = 0;
                    double units = ChipTech.MarketUnits(type, y) / 48.0 * d.Share * Macro.Current * (ChipTech.Shortage(y) && y < 2022 ? 1.1 : 1);
                    if (units >= 1) demands.Add(new Demand { D = d, Kind = 2, Units = units });
                }
                foreach (var d in C.Designs.Where(x => x.Type == type && (x.Status != 2 || !x.PcMarket))) d.Share *= 0.85;
            }
            foreach (var d in C.Designs) { d.UnitsWeek = 0; d.RevenueWeek = 0; }
            foreach (var f in C.Fabs) f.UsedWeek = 0;
            C.WafersWeek = 0; C.ShortageWeek = 0;

            // Kapazität je Quelle verteilen: Verträge vor eigenen Konsolen vor freiem Markt
            double foundryCap = FoundryAllocWeek();
            C.WafersAllocWeek = foundryCap;
            foreach (var grp in demands.GroupBy(x => FabOf(x.D)?.Id ?? -1))
            {
                var fab = grp.Key >= 0 ? C.Fabs.First(f => f.Id == grp.Key) : null;
                double cap = fab == null ? foundryCap : fab.Status == 2 ? fab.Capacity / 4.0 * 0.6 : fab.Capacity / 4.0;
                double left = cap;
                foreach (int kind in new[] { 0, 1, 2 })
                {
                    var part = grp.Where(x => x.Kind == kind).ToList();
                    double need = part.Sum(x => x.Units / Dies(x.D, y, x.Kind == 2));
                    double factor = need <= 0 ? 1 : Math.Min(1, left / need);
                    left = Math.Max(0, left - need * factor);
                    foreach (var dm in part) Deliver(dm, factor, fab, y);
                }
                if (fab != null) fab.UsedWeek = cap - left;
                else C.WafersWeek = cap - left;
            }
            UpdateConsoleSavings();
        }

        static void Deliver(Demand dm, double factor, Fab fab, double y)
        {
            var d = dm.D;
            double u = dm.Units * factor;
            double wafers = u / Dies(d, y, dm.Kind == 2);
            double wp = ChipTech.WaferPrice(d.Node, y);
            double lost = dm.Units - u;
            if (lost > 0.5) C.ShortageWeek += lost;
            if (dm.Kind == 1)
            {
                // Die Herstellkosten stecken schon in den Konsolen-Stückkosten. Engpass: Zukauf am Spotmarkt.
                if (lost > 0.5) Pay(lost * UnitCost(d) * 0.5, Book.ChipCosts, "chip.spot");
                double sv = dm.O.SavingPerUnit * dm.Units;
                dm.O.Units += dm.Units; dm.O.Saving += sv; d.Save += sv; d.SaveUnits += dm.Units;
                C.SaveYear[G.Year] = (C.SaveYear.TryGetValue(G.Year, out double sy) ? sy : 0) + sv;
                if (fab == null) C.FoundrySpendYear += wafers * wp;
                d.UnitsTotal += dm.Units; d.UnitsWeek += dm.Units;
                return;
            }
            if (u <= 0) { if (dm.Kind == 0 && lost > 0) Pay(lost * dm.K.Price * 0.25, Book.ChipPenalty, "chip.penalty"); return; }
            if (fab == null) { Pay(wafers * wp, Book.ChipCosts, "chip.wafers"); C.FoundrySpendYear += wafers * wp; }
            else if (fab.Status == 2) Pay(wafers * wp * 0.95, Book.ChipCosts, "chip.wafers");
            else Pay(wafers * wp * 0.3, Book.ChipCosts, "chip.fabvar");
            double pack = u * (ChipTech.PackTest(d.Type, y) + ChipTech.Overhead(d.Type, y));
            Pay(pack, Book.ChipCosts, "chip.pack");
            double cost = (fab == null ? wafers * wp : fab.Status == 2 ? wafers * wp * 0.95 : wafers * wp * 0.3) + pack;
            double rev;
            if (dm.Kind == 0)
            {
                double price = dm.K.Price * (dm.K.Kind == 1 && G.Now - dm.K.StartWeek >= 48 ? 0.9 : 1);
                rev = u * price;
                Earn(rev, Book.ChipSales, dm.K.Kind == 1 ? "chip.oem" : "chip.console");
                if (dm.K.Kind == 1 && d.Type == 0 && y >= 1982) { Pay(rev * 0.05, Book.ChipRoyalty, "chip.x86"); d.Royalty += rev * 0.05; }
                dm.K.Units += u; dm.K.Revenue += rev;
                if (lost > 0.5) { double pen = lost * dm.K.Price * 0.25; Pay(pen, Book.ChipPenalty, "chip.penalty"); dm.K.Shortfall += lost; }
            }
            else
            {
                rev = u * PcPrice(d, y);
                Earn(rev, Book.ChipSales, d.Type == 3 ? "chip.mobile" : "chip.pc");
                if (d.Type == 0 && y >= 1982) { Pay(rev * 0.05, Book.ChipRoyalty, "chip.x86"); d.Royalty += rev * 0.05; }
            }
            d.UnitsTotal += u; d.UnitsWeek += u; d.Revenue += rev; d.RevenueWeek += rev; d.Cost += cost;
            d.UnitCostLast = UnitCost(d, y);
        }

        // ================================================================== Ausschreibungen für NPC-Konsolen
        public static int ReleaseWeek(platformScript p) => p.date_year * 48 + (Math.Max(1, p.date_month) - 1) * 4;

        static void MonthlyTenders()
        {
            var finished = C.Designs.Where(x => x.Status == 2 && x.Type != 2).ToList();
            if (finished.Count == 0) return;
            foreach (var p in G.Platforms)
            {
                if (p.ownerID == G.PlayerId || p.isUnlocked || (p.typ != 1 && p.typ != 2)) continue;
                bool npc = false; try { npc = p.OwnerIsNPC(); } catch { }
                if (!npc) continue;
                int rw = ReleaseWeek(p);
                if (rw - G.Now < 24 || rw - G.Now > 72 || C.TenderWeek.ContainsKey(p.myID) || C.Contracts.Any(k => k.Kind == 0 && k.PlatformId == p.myID)) continue;
                C.TenderWeek[p.myID] = G.Now;
                if (!G.Chance(0.6)) continue;
                double ry = rw / 48.0;
                int slot = G.YearF >= 2012 ? 3 : 1;
                var d = finished.Where(x => x.Type == slot || (slot == 3 && x.Type == 1)).OrderByDescending(x => ChipTech.Rel(x, ry)).FirstOrDefault()
                        ?? finished.Where(x => x.Type == 0).OrderByDescending(x => ChipTech.Rel(x, ry)).FirstOrDefault();
                if (d == null || ChipTech.Rel(d, ry) < 0.7) continue;
                double cost = UnitCost(d, ry);
                double rel = ChipTech.Rel(d, ry);
                double baseWin = G.Clamp(0.12 + (rel - 0.9) * 1.0 + C.Brand * 0.15 + C.Completed * 0.01, 0.03, 0.6);
                string hist = ChipTech.HistoricSupplier(p.GetName(), d.Type);
                string maker = p.GetManufacturer();
                var dec = Decisions.Push("chip_tender", Loc.T($"Ausschreibung: {p.GetName()}", $"Tender: {p.GetName()}"),
                    Loc.T($"{maker} sucht für die kommende Konsole <b>{p.GetName()}</b> (Start etwa {G.MonthName(p.date_month)} {p.date_year}) einen Chip. Dein bester Kandidat ist „{d.Name}“ ({ChipTech.TypeShort(d.Type)}, {G.Pct(rel, 0)} der Marktspitze zum Start). Bisheriger Favorit: {hist}.\n\nHerstellkosten etwa {G.Price(cost)} je Konsole. Bezahlt wird je verkaufter Konsole.\n\nKampfpreis ({G.Price(cost * 1.2)}): Zuschlag etwa {G.Pct(Math.Min(0.85, baseWin + 0.2), 0)}\nMarktpreis ({G.Price(cost * 1.5)}): Zuschlag etwa {G.Pct(baseWin, 0)}",
                          $"{maker} is looking for a chip for the upcoming console <b>{p.GetName()}</b> (launch about {G.MonthName(p.date_month)} {p.date_year}). Your best candidate is \"{d.Name}\" ({ChipTech.TypeShort(d.Type)}, {G.Pct(rel, 0)} of the leader at launch). Current favourite: {hist}.\n\nUnit cost about {G.Price(cost)} per console. Paid per console sold.\n\nAggressive price ({G.Price(cost * 1.2)}): win chance about {G.Pct(Math.Min(0.85, baseWin + 0.2), 0)}\nMarket price ({G.Price(cost * 1.5)}): win chance about {G.Pct(baseWin, 0)}"),
                    Loc.T("Kampfpreis bieten", "Bid aggressively"), Loc.T("Marktpreis bieten", "Bid market price"), Loc.T("Nicht bieten", "Don't bid"));
                if (dec != null) { dec.A = p.myID; dec.B = d.Id; dec.X = cost; dec.Y = baseWin; dec.ExpireWeek = G.Now + 4; }
                return;
            }
        }

        static void OnTender(Decision dec, int opt)
        {
            if (S == null || opt >= 2) return;
            var p = G.Platforms.FirstOrDefault(x => x.myID == dec.A);
            var d = C.Designs.FirstOrDefault(x => x.Id == dec.B);
            if (!p || d == null) return;
            double win = opt == 0 ? Math.Min(0.85, dec.Y + 0.2) : dec.Y;
            double price = dec.X * (opt == 0 ? 1.2 : 1.5);
            string hist = ChipTech.HistoricSupplier(p.GetName(), d.Type);
            if (G.Chance(win))
            {
                C.Contracts.Add(new ChipContract { Id = C.NextContractId++, DesignId = d.Id, PlatformId = p.myID, Platform = p.GetName(), Partner = p.GetManufacturer(), Price = price, StartWeek = G.Now, LastUnits = p.units });
                C.Brand = Math.Min(1, C.Brand + 0.05);
                News.Add(Loc.T($"Zuschlag: „{d.Name}“ steckt in der {p.GetName()} von {p.GetManufacturer()} ({G.Price(price)} je Konsole).", $"Contract won: \"{d.Name}\" powers {p.GetManufacturer()}'s {p.GetName()} ({G.Price(price)} per console)."), News.Company, G.PlayerId, true);
            }
            else News.Add(Loc.T($"Ausschreibung verloren: {p.GetManufacturer()} setzt bei der {p.GetName()} auf {hist}.", $"Tender lost: {p.GetManufacturer()} picks {hist} for the {p.GetName()}."), News.Company, G.PlayerId);
        }

        // ================================================================== Lizenzen
        static readonly string[] Licensees = { "Texas Instruments", "Samsung", "STMicroelectronics", "NXP", "Broadcom", "Renesas", "Qualcomm", "MediaTek", "Infineon", "Marvell" };

        public static double LicenseUpfront(ChipDesign d) => ChipTech.RefDesignCost(d.Type, d.Node, 1) * 0.12;

        public static string License(ChipDesign d)
        {
            if (d == null || d.Status != 2) return Loc.T("Nur fertige Chips lassen sich lizenzieren.", "Only finished chips can be licensed.");
            if (G.YearF < 1990) return Loc.T("Ein Lizenzmarkt für Chipdesigns entsteht erst ab etwa 1990 (ARM).", "A market for licensing chip designs only appears around 1990 (ARM).");
            if (d.Type == 2) return Loc.T("Soundchips lassen sich kaum lizenzieren.", "Sound chips can hardly be licensed.");
            if (C.Licenses.Any(l => l.DesignId == d.Id && l.Active)) return Loc.T("Dieses Design ist bereits lizenziert.", "This design is already licensed.");
            double rel = ChipTech.Rel(d, G.YearF);
            if (rel < 0.6) return Loc.T("Das Design ist zu veraltet für Lizenznehmer.", "The design is too dated for licensees.");
            var l = new ChipLicense
            {
                DesignId = d.Id, Licensee = Licensees[UnityEngine.Random.Range(0, Licensees.Length)], Upfront = LicenseUpfront(d) * G.Clamp(rel, 0.6, 1.3),
                RoyaltyPerChip = 0.015 * 8 * Math.Max(0.5, Econ.Cpi()), StartWeek = G.Now
            };
            C.Licenses.Add(l);
            Earn(l.Upfront, Book.ChipLicenseIncome, "chip.upfront");
            l.Revenue += l.Upfront;
            News.Add(Loc.T($"{l.Licensee} lizenziert „{d.Name}“: {G.MoneyShort(l.Upfront)} vorab plus Gebühr je Chip.", $"{l.Licensee} licenses \"{d.Name}\": {G.MoneyShort(l.Upfront)} upfront plus a royalty per chip."), News.Company, G.PlayerId, true);
            return null;
        }

        static void MonthlyLicenses()
        {
            double y = G.YearF;
            foreach (var l in C.Licenses.Where(x => x.Active))
            {
                var d = C.Designs.FirstOrDefault(x => x.Id == l.DesignId);
                if (d == null) { l.Active = false; continue; }
                double age = (G.Now - l.StartWeek) / 48.0;
                double rel = ChipTech.Rel(d, y);
                double units = ChipTech.EmbeddedUnits(y) / 12.0 * 0.004 * rel * rel * Math.Exp(-age / 4.0);
                if (units < 1000 && age > 3) { l.Active = false; continue; }
                double rev = units * l.RoyaltyPerChip;
                Earn(rev, Book.ChipLicenseIncome, "chip.license");
                l.Units += units; l.Revenue += rev;
            }
        }

        // ================================================================== Fabriken im Monatstakt
        static void MonthlyFabs()
        {
            double y = G.YearF;
            foreach (var f in C.Fabs)
            {
                if (f.Status == 1)
                {
                    Pay(f.Cost * 0.011, Book.FabOps, "fab.ops");
                    double dep = Math.Min(f.Cost / 60.0, Math.Max(0, f.Cost * 0.9 - f.Depreciated));
                    if (dep > 0) { NonCashCost(dep, Book.FabDepreciation, "fab.depr"); f.Depreciated += dep; }
                    // freie Kapazität an Fremdkunden (Auftragsfertigung, ab 1987)
                    f.ExternalWeek = 0;
                    if (y >= 1987)
                    {
                        double free = Math.Max(0, f.Capacity - f.UsedWeek * 4);
                        double ext = ChipTech.ExternWafers(f.Capacity, f.Node, y, S.Market.Mood);
                        double sold = Math.Min(free, ext);
                        if (sold > 0)
                        {
                            double wp = ChipTech.WaferPrice(f.Node, y);
                            Earn(sold * wp * 0.85, Book.FoundryIncome, "fab.foundry");
                            Pay(sold * wp * 0.3, Book.ChipCosts, "chip.fabvar");
                            f.ExternalRevenue += sold * wp * 0.85; f.ExternalWeek = sold / 4.0;
                        }
                    }
                }
                else if (f.Status == 2)
                {
                    double rev = f.Capacity * ChipTech.WaferPrice(f.Node, y) * 0.85 * 0.8;
                    double div = f.Stake * rev * 0.15 * 0.4;
                    if (div > 0) { G.Earn(div, Book.ChipDeals, "fab.dividend"); C.ProfitMonth += div; C.ProfitYear += div; }
                }
            }
        }

        static void WeeklyFabBuild()
        {
            foreach (var f in C.Fabs.Where(x => x.Status == 0))
            {
                int weeks = Math.Max(1, f.ReadyWeek - f.BuildStart);
                double pay = Math.Min(f.CostPlanned / weeks, Math.Max(0, f.CostPlanned - f.Cost));
                if (pay > 0) { G.CapitalFlow(-pay, "Fabrikbau " + f.Name); f.Cost += pay; }
                if (G.Now >= f.ReadyWeek)
                {
                    f.Status = 1;
                    foreach (var d in C.Designs.Where(x => x.FabId < 0 && Math.Abs(x.Node - f.Node) < 1e-6)) d.FabId = f.Id;
                    News.Add(Loc.T($"Die Chipfabrik „{f.Name}“ ({ChipTech.NodeName(f.Node)}) nimmt die Produktion auf.", $"The fab \"{f.Name}\" ({ChipTech.NodeName(f.Node)}) starts production."), News.Company, G.PlayerId, true);
                }
            }
        }

        // ================================================================== Ereignisse
        static void Events()
        {
            double y = G.YearF;
            void Once(string key, bool cond, string de, string en)
            {
                if (!cond || C.EventsShown.Contains(key)) return;
                C.EventsShown.Add(key);
                News.Add(Loc.T(de, en), News.Market, -1, true);
            }
            Once("quake1999", y >= 1999.7 && y < 1999.8, "Erdbeben in Taiwan: Die Auftragsfertiger liefern einige Wochen weniger Wafer.", "Earthquake in Taiwan: foundries deliver fewer wafers for a few weeks.");
            Once("tohoku2011", y >= 2011.2 && y < 2011.45, "Erdbeben in Japan: Wafer und Chemikalien werden knapp und teurer.", "Earthquake in Japan: wafers and chemicals become scarce and pricier.");
            Once("shortage2020", ChipTech.Shortage(y), "Chipkrise: Die Auftragsfertiger sind ausgebucht. Zuteilungen sinken um 30 %, Waferpreise steigen um 15 %.", "Chip shortage: foundries are booked out. Allocations drop by 30%, wafer prices rise by 15%.");
            Once("shortageEnd", y >= 2022.75, "Die Chipkrise ist vorbei: Kapazitäten und Preise normalisieren sich.", "The chip shortage is over: capacity and prices normalise.");
            Once("export2020", G.CountryId == 3 && y >= 2020.7, "Exportkontrollen: Chinesische Firmen bekommen bei Auftragsfertigern keine Knoten unter 14 nm mehr.", "Export controls: Chinese companies can no longer get nodes below 14 nm at foundries.");
        }

        static void MaybePatent()
        {
            if (G.YearF < 1985 || G.Now - C.PatentWeek < 96) return;
            var big = C.Designs.Where(d => d.Status == 2).GroupBy(d => d.Type).Select(g => new { T = g.Key, S = g.Sum(d => d.Share) }).OrderByDescending(x => x.S).FirstOrDefault();
            if (big == null || big.S < 0.08 || !G.Chance(0.02)) return;
            C.PatentWeek = G.Now;
            double rev = Math.Max(C.RevenueYear, C.RevenueLastYear);
            double settle = Math.Max(1e6 * Econ.Cpi(), rev * 0.02);
            string who = ChipTech.Incumbents(big.T, G.YearF).Split(',')[0].Trim();
            var dec = Decisions.Push("chip_patent", Loc.T("Patentklage", "Patent suit"),
                Loc.T($"{who} verklagt {C.Name} wegen Patentverletzung bei {ChipTech.TypeName(big.T)}. Ein Vergleich kostet etwa {G.MoneyShort(settle)}. Vor Gericht ist die Chance etwa 55 %, verlieren kostet etwa {G.MoneyShort(rev * 0.05 + settle * 0.3)}.",
                      $"{who} sues {C.Name} for patent infringement in {ChipTech.TypeName(big.T)}. Settling costs about {G.MoneyShort(settle)}. In court the chance is about 55%, losing costs about {G.MoneyShort(rev * 0.05 + settle * 0.3)}."),
                Loc.T("Vor Gericht ziehen", "Go to court"), Loc.T("Vergleich (Kreuzlizenz)", "Settle (cross-licence)"));
            if (dec != null) { dec.X = settle; dec.Y = rev; dec.ExpireWeek = G.Now + 4; }
        }

        static void OnPatent(Decision d, int opt)
        {
            if (S == null) return;
            if (opt != 0) { Pay(d.X, Book.ChipPenalty, "chip.patent"); return; }   // Vergleich (auch bei Ablauf)
            double fees = d.X * 0.3;
            Pay(fees, Book.Legal, "legal.fees");
            if (G.Chance(0.55)) News.Add(Loc.T($"{C.Name} gewinnt den Patentstreit.", $"{C.Name} wins the patent dispute."), News.Company, G.PlayerId, true);
            else
            {
                double dmg = d.Y * 0.05;
                Pay(dmg, Book.ChipPenalty, "chip.patent");
                News.Add(Loc.T($"{C.Name} verliert den Patentstreit und zahlt {G.MoneyShort(dmg)}.", $"{C.Name} loses the patent dispute and pays {G.MoneyShort(dmg)}."), News.Company, G.PlayerId, true);
            }
        }

        // ================================================================== Takt
        public static void Weekly()
        {
            if (!Founded) return;
            EnsureBooks();
            NodeNews();
            WeeklyDesigns();
            WeeklyFabBuild();
            WeeklyProduction();
            foreach (var d in C.Designs.Where(x => x.Status == 2).ToList())
            {
                bool used = C.Contracts.Any(k => k.Active && k.DesignId == d.Id) || C.OwnConsoles.Any(o => o.DesignId == d.Id) || C.Licenses.Any(l => l.Active && l.DesignId == d.Id);
                if (!used && ChipTech.Rel(d, G.YearF) < 0.3 && d.Share < 0.002)
                {
                    d.Status = 4;
                    News.Add(Loc.T($"„{d.Name}“ ist veraltet und läuft aus.", $"\"{d.Name}\" is obsolete and is discontinued."), News.Company, G.PlayerId);
                }
            }
        }

        public static void Monthly()
        {
            if (!Founded) return;
            Pay(StaffMonthly(), Book.ChipStaff, "chip.staff");
            if (C.Chief.Name != "") Pay(C.Chief.Salary, Book.ChipStaff, "chip.chief");
            // Verworfene Konsolen aus der Liste nehmen
            if (G.Platforms.Any()) C.OwnConsoles.RemoveAll(o => !G.Platforms.Any(p => p.myID == o.PlatformId));
            MonthlyFabs();
            MonthlyLicenses();
            MonthlyTenders();
            Events();
            MaybePatent();
            bool selling = C.Designs.Any(d => d.Status == 2 && d.Share > 0.01);
            C.Brand = G.Clamp(C.Brand + (selling ? 0.02 * (1 - C.Brand) : -0.01), 0, 1);
            C.RevHist.Add((float)C.RevenueMonth); C.ProfitHist.Add((float)C.ProfitMonth);
            if (C.RevHist.Count > 120) { C.RevHist.RemoveAt(0); C.ProfitHist.RemoveAt(0); }
            C.RevenueMonth = 0; C.ProfitMonth = 0;
        }

        public static void YearStart()
        {
            if (!Founded) return;
            C.RevenueLastYear = C.RevenueYear; C.ProfitLastYear = C.ProfitYear; C.RevenueYear = 0; C.ProfitYear = 0;
            C.FoundrySpendLastYear = C.FoundrySpendYear; C.FoundrySpendYear = 0;
            ChiefYear();
        }

        /// <summary>Für die Unternehmensbewertung: Anlagen im Bau voll, laufende Fabriken anteilig (ihre Gewinne stecken schon im Ertragswert).</summary>
        public static double AssetValue()
        {
            if (!Founded) return 0;
            double v = 0;
            foreach (var f in C.Fabs)
            {
                if (f.Status == 0) v += f.Cost;
                else if (f.Status == 1) v += FabNbv(f) * 0.4;
                else if (f.Status == 2) v += f.Stake * FabNbv(f);
            }
            v += C.Designs.Where(d => d.Status <= 1).Sum(d => d.Spent) * 0.3;
            return v;
        }

        public static void AfterLoad() { UpdateConsoleSavings(); }
    }
}
