using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace Realwirtschaft
{
    /// <summary>
    /// Ergebnis je Firmenbereich (seit 1.18.4). Jede Buchung eines Jahres landet in genau einem Bereich, deshalb ergibt die Summe
    /// aller Bereiche immer das Jahresergebnis der Firma. Grundlage sind die archivierten Jahresbilanzen (<see cref="YearReport"/>),
    /// also funktioniert die Auswertung auch rückwirkend für alle Jahre seit Einführung des Archivs.
    /// Gehälter bucht das Spiel in einer Summe; sie werden nach den gemessenen Gehältern je Raumart aufgeteilt.
    /// </summary>
    public static class Divisions
    {
        public class Def { public string Key, De, En, Icon, InfoDe, InfoEn; public bool Service; public string Name => Loc.De ? De : En; public string Info => Loc.De ? InfoDe : InfoEn; }

        /// <summary>Erst die Bereiche, die Geld verdienen, dann die Abteilungen, die für alle arbeiten.</summary>
        public static readonly Def[] All =
        {
            D("games", "Spieleentwicklung & Verkauf", "Game development & sales", "iconGames", false, "Eigene Spiele: alle Verkäufe, Abos und In-App-Käufe gegen Entwicklung, Lizenzen, Store-Gebühren und die Gehälter von Entwicklung, Grafik, Sound, Motion Capture und Qualitätssicherung.", "Own games: all sales, subscriptions and in-app purchases against development, licences, store fees and the wages of development, graphics, sound, motion capture and QA."),
            D("hw", "Konsolen & Zubehör", "Consoles & accessories", "iconKonsolenEntwicklung", false, "Eigene Konsolen und Controller: Verkauf gegen Entwicklung, Herstellung, Garantie und die Gehälter der Hardwareabteilung.", "Own consoles and controllers: sales against development, manufacturing, warranty and hardware wages."),
            D("chips", "Halbleiter", "Semiconductors", "iconHardwareCPU", false, "Chipverkäufe, Lizenzen und Auftragsfertigung gegen Entwürfe, Wafer, Fabriken und das Team der Sparte.", "Chip sales, licences and foundry work against designs, wafers, fabs and the division's team."),
            D("film", "Film & Serien", "Film & TV", "iconMoCap1", false, "Filmstudio, Verfilmungen, Bibliothek, Sender und Streaming samt Merch zu Filmen.", "Film studio, adaptations, library, channel and streaming including film merch."),
            D("pub", "Publishing & Lizenzen", "Publishing & licensing", "iconPublisher", false, "Spiele fremder Studios und Aufträge an Fremdentwickler sowie Einnahmen aus vergebenen Marken.", "Other studios' games, jobs for external developers and income from licensed brands."),
            D("online", "Eigener Store & Abodienst", "Own store & subscription", "iconGamePass", false, "Dein PC-Store und dein Game Pass. Verkäufe eigener Spiele in fremden Stores zählen zur Spieleentwicklung.", "Your PC store and game pass. Sales of own games in other stores count as game development."),
            D("merch", "Merchandise & Fanshop", "Merchandise & fan shop", "iconFanshop", false, "Fanartikel zu deinen Spielen. Merch zu Filmen steht bei Film & Serien.", "Fan articles for your games. Film merch is under film & TV."),
            D("event", "E-Sport & Events", "Esports & events", "iconFanEvent_Meisterschaft", false, "Turniere, Ligen, eigenes Team und die Fan-Convention.", "Tournaments, leagues, own team and the fan convention."),
            D("subs", "Tochterfirmen & Studios", "Subsidiaries & studios", "iconTochterfirma", false, "Einnahmen, Aufträge, Verwaltung, Kauf und Verkauf deiner Tochterfirmen.", "Income, orders, administration, purchase and sale of your subsidiaries."),
            D("fin", "Kapital & Beteiligungen", "Capital & holdings", "iconBank", false, "Dividenden, Zinsen, Kredite, Anleihen und Aktienhandel.", "Dividends, interest, loans, bonds and share trading."),
            D("res", "Forschung", "Research", "iconMarktforschung", true, "Forschungskosten und Gehälter der Forscher.", "Research costs and researchers' wages."),
            D("prod", "Produktion & Lager", "Production & warehouse", "iconGrafikstudio", true, "Herstellung der Datenträger, Presswerk, Lager und die Gehälter dort. Einnahmen bringen nur Produktionsaufträge, denn die Spiele verkauft der Bereich Spieleentwicklung.", "Making the discs, pressing plant, warehouse and wages. Only production contracts bring income because the games are sold by game development."),
            D("mkt", "Marketing & PR", "Marketing & PR", "iconMarketing", true, "Kampagnen, Messen, Streamer, Agenturen und die Gehälter der Marketingleute.", "Campaigns, fairs, streamers, agencies and marketing wages."),
            D("sup", "Kundenservice", "Customer support", "iconSupport", true, "Support-Mitarbeiter und Callcenter.", "Support staff and call centres."),
            D("srv", "Server & Technik", "Servers & tech", "iconServerraum", true, "Serverkosten, gemietete Server und die Leute im Serverraum.", "Server costs, rented servers and server room staff."),
            D("adm", "Verwaltung & Gebäude", "Administration & buildings", "iconManagement", true, "Räume, Inventar, Immobilien, laufender Betrieb, Vorstand, Recht, Schulungen und alles, was keinem Bereich gehört.", "Rooms, furniture, property, running costs, board, legal, training and everything that belongs to no division."),
            D("tax", "Steuern", "Taxes", "iconFinanzJahr", true, "Steuern zahlt die ganze Firma. Sie stehen getrennt, damit die Bereiche vergleichbar bleiben.", "Taxes are paid by the whole company. They are separate so the divisions stay comparable."),
        };
        static Def D(string k, string de, string en, string icon, bool service, string ide, string ien) => new Def { Key = k, De = de, En = en, Icon = icon, Service = service, InfoDe = ide, InfoEn = ien };
        public static Def Get(string key) => All.FirstOrDefault(d => d.Key == key);

        // ================================================================== Zuordnung
        /// <summary>Genaue Schlüssel, die vom Rest ihrer Gruppe abweichen.</summary>
        static readonly Dictionary<string, string> Exact = new Dictionary<string, string>
        {
            ["film.gamelic"] = "games", ["film.tiein.star"] = "games",
            ["store.cut"] = "games", ["store.direct"] = "games", ["store.console"] = "games", ["store.mobile"] = "games", ["store.recoup"] = "games", ["store.guarantee"] = "games", ["store.breach"] = "games",
            ["out.support"] = "sup", ["out.support.fee"] = "sup", ["out.marketing"] = "mkt", ["out.merch"] = "merch", ["out.merch.margin"] = "merch", ["out.merch.royalty"] = "merch",
            ["corp.legal"] = "adm", ["corp.setup"] = "adm", ["corp.severance"] = "adm",
            ["pubx.press"] = "prod", ["auction.ip"] = "pub", ["auction.company"] = "subs", ["ipo.sub"] = "subs", ["tax.advisor"] = "adm",
            ["contract.prod"] = "prod", ["contract.hw"] = "hw", ["contract.dev"] = "games",
        };
        /// <summary>Gruppe vor dem ersten Punkt → Bereich.</summary>
        static readonly Dictionary<string, string> Prefix = new Dictionary<string, string>
        {
            ["chip"] = "chips", ["fab"] = "chips", ["ctrl"] = "hw", ["film"] = "film", ["adapt"] = "film", ["pubx"] = "pub", ["ip"] = "pub", ["store"] = "online", ["pass"] = "online",
            ["esport"] = "event", ["con"] = "event", ["order"] = "subs", ["sub"] = "subs", ["studio"] = "subs", ["corp"] = "mkt", ["fair"] = "mkt", ["stream"] = "mkt", ["host"] = "srv", ["tax"] = "tax",
            ["trade"] = "fin", ["ipo"] = "fin", ["dividends"] = "fin", ["bond"] = "fin", ["bank"] = "fin", ["round"] = "fin", ["loan"] = "fin", ["invest"] = "fin", ["short"] = "fin", ["buyback"] = "fin",
            ["board"] = "adm", ["layoff"] = "adm", ["remote"] = "adm", ["equity"] = "adm", ["staff"] = "adm", ["legal"] = "adm", ["auction"] = "adm",
            ["pub"] = "games", ["platform"] = "games", ["season"] = "games", ["catalog"] = "games", ["ea"] = "games", ["review"] = "games", ["shitstorm"] = "games", ["mod"] = "games", ["sale"] = "games", ["sport"] = "games", ["loc"] = "games",
            ["mmo"] = "games", ["f2p"] = "games", ["liveops"] = "games", ["ai"] = "games", ["crowd"] = "games", ["age"] = "games", ["grant"] = "games", ["out"] = "games", ["help"] = "games",
        };
        /// <summary>Alles rund ums Gehalt wird wie die Gehälter selbst auf die Bereiche verteilt.</summary>
        static readonly HashSet<string> Payroll = new HashSet<string> { "staff.payroll", "staff.bonus", "staff.profit", "staff.debt", "remote.stipend", "equity.payout" };

        /// <summary>Einmalige Ausgaben für etwas Bleibendes: Käufe, Gründungen, Ausbau.</summary>
        static readonly HashSet<string> Invest = new HashSet<string>
        {
            "film.studio.buy", "film.rights", "film.dept.build", "film.library.buy", "film.outlet", "chip.found", "store.setup", "esport.found", "corp.setup", "studio.found", "auction.ip", "auction.company", "pubx.studio", "pubx.brand", "pubx.label", "ctrl.tooling",
        };

        public static string Of(int idx, string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                if (Exact.TryGetValue(key, out var e)) return e;
                int dot = key.IndexOf('.'); if (Prefix.TryGetValue(dot > 0 ? key.Substring(0, dot) : key, out var p)) return p;
            }
            switch (idx)
            {
                // Zeilen des Spiels
                case 2: case 6: case 7: case 8: return "games";
                case 3: return "res";
                case 5: return "mkt";
                case 11: return "fin";
                case 12: return "prod";
                case 13: case 14: case 59: return "hw";
                case 15: case 60: return "merch";
                case 16: case 18: case 61: return "subs";
                case 17: return "srv";
                case 50: case 51: case 52: case 53: case 55: case 57: case 58: return "games";
                case 62: return "online";
                // Buchungen der Mod ohne Unterposten
                case (int)Book.OutsourceDev: case (int)Book.OutsourceRefund: case (int)Book.UpdateProjects: case (int)Book.Crowdfunding: case (int)Book.DealIncome: case (int)Book.LiveService: return "games";
                case (int)Book.Hosting: return "srv";
                case (int)Book.PartnerShare: case (int)Book.IpIncome: return "pub";
                case (int)Book.StoreIncome: case (int)Book.PassLicenses: return "online";
                case (int)Book.Esports: case (int)Book.Events: return "event";
                case (int)Book.Taxes: case (int)Book.TaxRefund: return "tax";
                case (int)Book.RevenueSharePaid: case (int)Book.FundingCosts: case (int)Book.Interest: case (int)Book.DividendIncome: case (int)Book.RevenueShareIncome: case (int)Book.InterestIncome: return "fin";
                case (int)Book.Subsidy: return "subs";
            }
            if (idx >= 30 && idx <= 36 || idx >= 80 && idx <= 83) return "chips";
            return "adm";      // Gebäude, Inventar, Sonstiges
        }

        // ================================================================== Gehälter je Raumart
        static string DeptOfRoom(int typ)
        {
            switch (typ)
            {
                case 1: case 3: case 4: case 5: case 10: return "games";
                case 2: return "res"; case 6: return "mkt"; case 7: return "sup"; case 8: case 17: return "hw"; case 9: case 14: return "prod"; case 15: return "srv";
                default: return "adm";
            }
        }
        /// <summary>Ohne Raum zählt der Beruf: Designer, Programmierer, Grafik, Sound, Büro, Tester, Techniker, Forscher.</summary>
        static readonly int[] ProfRoom = { 1, 1, 4, 5, 6, 3, 8, 2 };

        static string RoomLabel(int typ)
        {
            switch (typ)
            {
                case 1: return Loc.T("Gehälter Entwicklung", "Wages development"); case 2: return Loc.T("Gehälter Forschung", "Wages research"); case 3: return Loc.T("Gehälter Qualitätssicherung", "Wages QA");
                case 4: return Loc.T("Gehälter Grafikstudio", "Wages graphics studio"); case 5: return Loc.T("Gehälter Soundstudio", "Wages sound studio"); case 6: return Loc.T("Gehälter Marketing", "Wages marketing");
                case 7: return Loc.T("Gehälter Support", "Wages support"); case 8: return Loc.T("Gehälter Hardware", "Wages hardware"); case 9: return Loc.T("Gehälter Lager", "Wages warehouse"); case 10: return Loc.T("Gehälter Motion Capture", "Wages motion capture");
                case 14: return Loc.T("Gehälter Produktion", "Wages production"); case 15: return Loc.T("Gehälter Serverraum", "Wages server room"); case 17: return Loc.T("Gehälter Werkstatt", "Wages workshop");
                default: return Loc.T("Gehälter übrige Mitarbeiter", "Wages other staff");
            }
        }

        static void Scan(Dictionary<string, double> wages, Dictionary<string, double> heads)
        {
            foreach (var c in G.Employees)
            {
                int typ = c.roomS_ ? c.roomS_.typ : c.beruf >= 0 && c.beruf < ProfRoom.Length ? ProfRoom[c.beruf] : 0;
                if (DeptOfRoom(typ) == "adm") typ = c.beruf >= 0 && c.beruf < ProfRoom.Length ? ProfRoom[c.beruf] : 0;      // Pause, Schulung, Toilette: zählt weiter zu seiner Abteilung
                double g = 0; try { g = c.GetGehalt(); } catch { }
                string k = typ.ToString();
                wages[k] = (wages.TryGetValue(k, out var w) ? w : 0) + g; heads[k] = (heads.TryGetValue(k, out var h) ? h : 0) + 1;
            }
        }

        /// <summary>Einmal im Monat: Gehälter und Köpfe je Raumart festhalten.</summary>
        public static void Measure()
        {
            var l = State.S?.X?.Fin; if (l == null) return;
            if (l.Wages == null) l.Wages = new Dictionary<string, double>(); if (l.Heads == null) l.Heads = new Dictionary<string, double>();
            Scan(l.Wages, l.Heads); l.WageMonths++;
        }

        /// <summary>Verteilschlüssel des laufenden Jahres in einen Jahresbericht übernehmen.</summary>
        public static void Attach(YearReport r)
        {
            try
            {
                var l = State.S?.X?.Fin; if (l == null || l.Wages == null || l.WageMonths <= 0 || l.Wages.Count == 0) return;
                r.Wages = new Dictionary<string, double>(l.Wages);
                r.Heads = l.Heads.ToDictionary(k => k.Key, k => k.Value / l.WageMonths);
            }
            catch (Exception e) { Plugin.Err("Divisions.Attach", e); }
        }

        // ================================================================== Auswertung
        public class Item { public string Name; public double Income, Expense; public bool OneOff; }
        public class Line
        {
            public Def Def; public double Income, Expense, OneOff, Heads; public List<Item> Items = new List<Item>();
            public double Net => Income - Expense;
        }
        public class Year { public YearReport R; public int Y; public bool Live, Estimated; public List<Line> Lines = new List<Line>(); public double Income, Expense; public double Net => Income - Expense; public Line Get(string key) => Lines.First(l => l.Def.Key == key); }

        public static Year Build(YearReport r, bool live)
        {
            var y = new Year { R = r, Y = r.Year, Live = live };
            foreach (var d in All) y.Lines.Add(new Line { Def = d });
            void Put(string div, string name, double v, bool income, bool once = false)
            {
                if (Math.Abs(v) < 0.5) return;
                var l = y.Get(div);
                if (income) l.Income += v; else l.Expense += v;
                if (once && !income) l.OneOff += v;
                var it = l.Items.FirstOrDefault(x => x.Name == name); if (it == null) l.Items.Add(it = new Item { Name = name });
                if (income) it.Income += v; else it.Expense += v;
                it.OneOff |= once && !income;
            }

            // Verteilschlüssel: gemessen, sonst nach der heutigen Belegschaft geschätzt
            var keys = r.Wages; var heads = r.Heads;
            if (keys == null || keys.Values.Sum() <= 0) { keys = new Dictionary<string, double>(); Scan(keys, new Dictionary<string, double>()); heads = null; y.Estimated = true; }
            double all = keys.Values.Sum();
            void Wages(double v, string label)
            {
                if (all <= 0) { Put("adm", label ?? RoomLabel(0), v, false); return; }
                foreach (var k in keys) { int typ = int.Parse(k.Key); Put(DeptOfRoom(typ), label ?? RoomLabel(typ), v * k.Value / all, false); }
            }
            if (heads != null) foreach (var h in heads) y.Get(DeptOfRoom(int.Parse(h.Key))).Heads += h.Value;

            var items = FinDetail.Items(r.Log).ToList();
            for (int i = 0; i < 100 && i < r.Arr.Length; i++)
            {
                double total = r.Arr[i]; bool inc = i >= 50; if (inc) y.Income += total; else y.Expense += total;
                double rest = total;
                foreach (var it in items.Where(x => x.Idx == i))
                {
                    rest -= it.Value;
                    if (!inc && Payroll.Contains(it.Key)) Wages(it.Value, FinDetail.Name(i, it.Key));
                    else Put(Of(i, it.Key), FinDetail.Name(i, it.Key), it.Value, inc, Invest.Contains(it.Key));
                }
                if (Math.Abs(rest) < 0.5) continue;
                if (i == 4) Wages(rest, null);
                else Put(Of(i, null), FinDetail.IsModIndex(i) ? FinDetail.BookName(i) : RowLabel(i), rest, inc, i == 0 || i == 1 || i == 10);
            }
            foreach (var l in y.Lines) l.Items = l.Items.OrderByDescending(x => x.Income - x.Expense).ToList();
            return y;
        }

        static string RowLabel(int i)
        {
            switch (i)
            {
                case 2: return Loc.T("Entwicklungskosten", "Development costs");
                case 6: return Loc.T("Fremde Engines, Devkits, Kopierschutz", "Third-party engines, devkits, copy protection");
                case 7: return Loc.T("Lizenzen und Engine-Gebühren", "Licences and engine fees");
                case 9: return Loc.T("Laufender Betrieb, Schulungen, Sonstiges", "Running costs, training, other");
                case 54: return Loc.T("Verkauftes Inventar", "Furniture sold");
                case 56: return Loc.T("Erstattungen, Markenverkäufe, Sonstiges", "Refunds, brand sales, other");
                default: return FinDetail.RowName(i);
            }
        }

        static List<Year> _cache; static int _key = -1; static object _state;
        /// <summary>Alle Jahre, das laufende zuletzt. Fertige Jahre ändern sich nicht und werden nur einmal ausgewertet.</summary>
        public static List<Year> Years()
        {
            var a = Reports.Archive; if (a == null) return new List<Year>();
            int key = a.Years.Count * 100000 + G.Now;
            if (_cache == null || _key != key || !ReferenceEquals(_state, a))
            {
                var old = ReferenceEquals(_state, a) && _cache != null ? _cache : new List<Year>();
                _cache = a.Years.OrderBy(y => y.Year).Select(r => old.FirstOrDefault(o => !o.Live && !o.Estimated && ReferenceEquals(o.R, r)) ?? Build(r, false)).ToList();
                var cur = Reports.Current(); if (cur != null && !_cache.Any(y => y.Y == cur.Year)) _cache.Add(Build(cur, true));
                _key = key; _state = a;
            }
            return _cache;
        }

        // ================================================================== Urteile über alle Jahre (seit 1.19)
        /// <summary>Was die Halbleiter den Konsolen insgesamt erspart haben (0 für alle anderen Bereiche).</summary>
        public static double Savings(string key) { if (key != "chips") return 0; try { var c = State.S.X.Chip; return c != null && c.Founded ? c.SaveYear.Values.Sum() : 0; } catch { return 0; } }
        static double SavingsIn(string key, int y) { if (key != "chips") return 0; try { return State.S.X.Chip.SaveYear.TryGetValue(y, out double v) ? v : 0; } catch { return 0; } }

        /// <summary>Kurzes Urteil über einen Bereich. Ampel: 2 gut, 1 mittel, 0 schlecht.</summary>
        public static string Verdict(List<Year> years, Def d, out int light)
        {
            var done = years.Where(y => !y.Live).ToList(); if (done.Count == 0) done = years;
            var act = done.Where(y => { var l = y.Get(d.Key); return l.Income != 0 || l.Expense != 0; }).ToList(); light = 1;
            if (act.Count == 0) return Loc.T("gerade erst angefangen", "just getting started");
            var last = done.Last(); var prev = act.Where(y => y != last).ToList(); prev = prev.Skip(Math.Max(0, prev.Count - 3)).ToList();
            if (d.Service)
            {
                double Share(Year y) => y.Income > 0 ? -y.Get(d.Key).Net / y.Income : 0; double now = Share(last), old = prev.Count > 0 ? prev.Average(Share) : now;
                light = now <= old * 1.15 + 0.002 ? 2 : now <= old * 1.6 + 0.01 ? 1 : 0;
                if (now < 0) return d.Key == "tax" ? Loc.T("zuletzt mehr erstattet als gezahlt", "lately more refunded than paid") : Loc.T("bringt sogar etwas ein", "even earns a little");
                if (now < 0.001) return Loc.T("kostet fast nichts", "costs almost nothing");
                return Loc.T($"kostet {now * 100:0.0} $ von 100 $ Umsatz", $"costs ${now * 100:0.0} of every $100 revenue") + (light == 2 ? "" : Loc.T($", früher {old * 100:0.0} $", $", was ${old * 100:0.0}"));
            }
            double N(Year y) => y.Get(d.Key).Net + SavingsIn(d.Key, y.Y); double all = years.Sum(N), nowNet = N(last), run = nowNet + last.Get(d.Key).OneOff, before = prev.Count > 0 ? prev.Average(N) : nowNet;
            if (all > 0 && nowNet > 0) { light = 2; return nowNet > before * 1.2 && before > 0 ? Loc.T("läuft gut und wächst", "doing well and growing") : nowNet < before * 0.6 ? Loc.T("läuft gut, zuletzt aber schwächer", "doing well, but weaker lately") : Loc.T("läuft gut", "doing well"); }
            if (all > 0) return run > 0 ? Loc.T("im Plus, zuletzt viel investiert", "in the black, heavy investment lately") : Loc.T("insgesamt im Plus, zuletzt Verlust", "in the black overall, a loss lately");
            if (nowNet > 0) return Loc.T("holt die Anlaufkosten gerade wieder herein", "is recovering its start-up costs");
            if (run > 0) return Loc.T("verdient Geld, die Käufe sind aber noch nicht wieder drin", "earns money, but the purchases aren't recovered yet");
            // Kleine Vorläufer zählen nicht: Der Aufbau beginnt, wenn zum ersten Mal ernsthaft Geld fließt
            double big = act.Max(y => y.Get(d.Key).Expense) * 0.05; if (act.Count(y => y.Get(d.Key).Expense >= big) <= 3) return Loc.T("noch im Aufbau, die Einnahmen kommen erst", "still being built up, income is yet to come");
            light = 0; return Loc.T("macht Verlust", "makes a loss");
        }

        /// <summary>Läuft die ganze Firma gut? Über alle Jahre und zuletzt.</summary>
        public static string CompanyVerdict(List<Year> years, out int light)
        {
            var done = years.Where(y => !y.Live).ToList(); if (done.Count == 0) done = years; double all = years.Sum(y => y.Net), last = done.Last().Net, l3 = done.Skip(Math.Max(0, done.Count - 3)).Average(y => y.Net), one = done.Last().Lines.Sum(l => l.OneOff); int since = years[0].Y;
            string sum = Loc.T($"Seit {since} hat deine Firma {G.MoneyShort(Math.Abs(all))} {(all >= 0 ? "verdient" : "verloren")}, nach allen Kosten und Steuern.", $"Since {since} your company has {(all >= 0 ? "earned" : "lost")} {G.MoneyShort(Math.Abs(all))} after all costs and taxes.");
            if (all > 0 && last > 0) { light = 2; return Loc.T("Ja, es läuft gut. ", "Yes, it's going well. ") + sum; }
            if (all > 0 && last + one > 0) { light = 1; return Loc.T("Im Kern läuft es gut. ", "At its core it's going well. ") + sum + Loc.T($" {done.Last().Y} war nur wegen großer Käufe ({G.MoneyShort(one)}) im Minus.", $" {done.Last().Y} was only negative because of big purchases ({G.MoneyShort(one)})."); }
            if (all > 0) { light = l3 > 0 ? 1 : 0; return Loc.T("Insgesamt ja, zuletzt aber nicht. ", "Overall yes, but not lately. ") + sum + Loc.T($" {done.Last().Y} hast du {G.MoneyShort(-last)} verloren.", $" In {done.Last().Y} you lost {G.MoneyShort(-last)}."); }
            light = last > 0 ? 1 : 0; return (last > 0 ? Loc.T("Es geht aufwärts. ", "Things are looking up. ") : Loc.T("Nein, gerade nicht. ", "No, not right now. ")) + sum;
        }

        // ================================================================== Auftragsarbeiten der Abteilung zurechnen, die sie macht
        public static void Contract(taskContractWork t)
        {
            try
            {
                if (!State.Active || !t || !t.contract_) return;
                int art = t.contract_.art; long v = t.contract_.GetGehalt(); if (v <= 0) return;
                FinDetail.Record(52, art == 5 ? "contract.prod" : art == 6 || art == 7 ? "contract.hw" : "contract.dev", v);
            }
            catch (Exception e) { Plugin.Err("Divisions.Contract", e); }
        }
    }

    /// <summary>Fertige Auftragsarbeit: festhalten, welche Abteilung sie erledigt hat (das Spiel bucht nur eine Summe).</summary>
    [HarmonyPatch(typeof(taskContractWork), "Complete")]
    static class P_ContractDivision
    {
        static readonly System.Reflection.MethodInfo Find = AccessTools.Method(typeof(taskContractWork), "FindMyContractWork");
        // Vorher statt nachher: Beim Abschluss kann schon der nächste Auftrag eingetragen werden
        static void Prefix(taskContractWork __instance)
        {
            try { Find?.Invoke(__instance, null); } catch { }
            Divisions.Contract(__instance);
        }
    }
}
