using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// E-Sport (seit 1.6). Ab 1980 (erste Turniere) wächst eine Wettkampfszene, deren Weltmarkt grob den echten
    /// Branchenzahlen folgt. Jedes Spiel bekommt eine E-Sport-Eignung aus Genre, Multiplayer-Features, Wertung, Spielerzahl
    /// und Alter. Für eigene Spiele kannst du Turniere (vom Online-Cup bis zur Weltmeisterschaft) und Ligen (offener Circuit,
    /// Pro-Liga, Franchise-Liga) ausrichten, Lizenzen an Veranstalter wie ESL, DreamHack oder BLAST vergeben und die Szene
    /// mit Balancing und Anti-Cheat pflegen. Mit einer eigenen E-Sport-Organisation trittst du mit Teams in den Turnieren
    /// beliebiger Spiele gegen echte Organisationen an. Alle Zahlungen laufen über die Bilanz (Marketing & Support,
    /// Mitarbeiter, Sonstiges) und sind damit steuerlich wirksam.
    /// </summary>
    public static class Esports
    {
        static ModState S => State.S;
        public static EsportState E => State.S?.X?.Es;
        public static bool Enabled => Cfg.Esports.Value;
        public static bool On => Enabled && E != null && G.Year >= 1980;

        // ===================================================================== Markt
        static readonly double[,] MarketT = { { 1980, 0.3e6 }, { 1990, 1.5e6 }, { 1997, 6e6 }, { 2000, 15e6 }, { 2005, 40e6 }, { 2010, 90e6 }, { 2012, 130e6 }, { 2015, 325e6 }, { 2016, 493e6 }, { 2018, 865e6 }, { 2020, 950e6 }, { 2022, 1380e6 }, { 2025, 1900e6 } };
        static readonly double[,] AudT = { { 1980, 1e6 }, { 1990, 4e6 }, { 1997, 12e6 }, { 2005, 45e6 }, { 2010, 85e6 }, { 2012, 134e6 }, { 2015, 226e6 }, { 2019, 443e6 }, { 2022, 532e6 }, { 2025, 640e6 } };

        static double Interp(double[,] t, double y, double growthAfter)
        {
            int n = t.GetLength(0);
            if (y <= t[0, 0]) return t[0, 1] * Math.Pow(0.6, t[0, 0] - y);
            for (int i = 1; i < n; i++)
            {
                if (y > t[i, 0]) continue;
                double f = (y - t[i - 1, 0]) / (t[i, 0] - t[i - 1, 0]);
                return Math.Exp(Math.Log(t[i - 1, 1]) + (Math.Log(t[i, 1]) - Math.Log(t[i - 1, 1])) * f);
            }
            double dy = y - t[n - 1, 0];
            // Wachstum flacht langsam ab
            double g = 0; for (int k = 0; k < (int)Math.Ceiling(dy); k++) g += Math.Log(1 + growthAfter * Math.Pow(0.93, k)) * Math.Min(1, dy - k);
            return t[n - 1, 1] * Math.Exp(g);
        }

        /// <summary>Weltumsatz des E-Sports im Jahr (nominal, $).</summary>
        public static double Market(double y) => Interp(MarketT, y, 0.05) * (y > 2025 ? Econ.Cpi(y) / Econ.Cpi(2025) : 1);
        /// <summary>Publikum weltweit (Menschen, die regelmäßig oder gelegentlich zuschauen).</summary>
        public static double Audience(double y) => Interp(AudT, y, 0.025);
        public static double MarketIdx => Market(G.YearF) / Market(2020);
        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);

        public static string EraName()
        {
            double y = G.YearF;
            if (y < 1997) return Loc.T("Arcade- und Konsolenwettbewerbe", "Arcade and console contests");
            if (y < 2011) return Loc.T("LAN-Ära", "LAN era");
            if (y < 2018) return Loc.T("Streaming-Ära", "Streaming era");
            return Loc.T("Ligen- und Franchise-Ära", "League and franchise era");
        }

        // ===================================================================== Eignung
        static readonly double[] GW = { 0.25, 0.2, 0.02, 0.1, 0.4, 0.3, 0.15, 0.08, 0.7, 0.05, 0.8, 0.03, 0, 0.9, 1.0, 0, 0.55, 0.55, 0.3, 1.0, 0.9 };
        static double Gw(int genre) => genre >= 0 && genre < GW.Length ? GW[genre] : 0.1;

        public static string GenreName(int genre)
        {
            try { return G.Genres.GetName(genre); } catch { }
            return "#" + genre;
        }

        /// <summary>E-Sport-Eignung 0–100 ohne die eigene Szene.</summary>
        public static double RawScore(gameScript g)
        {
            if (!g || g.inDevelopment) return 0;
            if (!g.isOnMarket && g.weeksOnMarket <= 0) return 0;
            if (g.arcade || g.typ_bundle || g.typ_budget || g.typ_addon || g.typ_mmoaddon || g.typ_bundleAddon) return 0;
            double gw = Math.Max(Gw(g.maingenre), 0.6 * Gw(g.subgenre));
            if (gw < 0.05) return 0;
            var f = g.gameGameplayFeatures;
            bool F(int i) => f != null && i < f.Length && f[i];
            double mp = 0.2;
            if (F(23)) mp += 0.3;
            if (F(21)) mp += 0.15;
            if (F(79)) mp += 0.15;
            if (F(84)) mp += 0.35;
            if (F(31)) mp += 0.05;
            if (F(27)) mp += 0.03;
            if (F(9)) mp += (g.maingenre == 10 || g.maingenre == 8 || g.maingenre == 17) ? 0.15 : 0.03;
            if (g.gameTyp > 0) mp += 0.15;
            mp = Math.Min(1.1, mp);
            if (G.YearF < 1995) mp = Math.Max(mp, 0.45);          // vor dem Online-Zeitalter genügen Highscores und Splitscreen
            double q = G.Clamp((g.reviewTotal - 45) / 40.0, 0.03, 1.15);
            double players = g.gameTyp > 0 ? Math.Max(g.abonnements, g.sellsTotal * 0.15) : g.sellsTotal;
            double baseP = G.Clamp(Math.Log10(1 + Math.Max(0, players)) / 7.0, 0, 1.15);
            double age;
            if (!g.isOnMarket) age = 0.08;
            else if (g.gameTyp > 0) age = 1;
            else { double yrs = g.weeksOnMarket / 48.0; age = yrs < 1.5 ? 1 : Math.Pow(0.82, yrs - 1.5); }
            if (F(84)) age = Math.Max(age, 0.5);                  // E-Sport-Modus hält die Szene länger
            return G.Clamp(100 * gw * mp * q * baseP * age, 0, 100);
        }

        static readonly Dictionary<int, double> _score = new Dictionary<int, double>();
        static int _scoreKey = -1;

        static void RefreshScores(bool force = false)
        {
            int key = G.Now / 4;
            if (!force && key == _scoreKey && _score.Count > 0) return;
            _scoreKey = key;
            _score.Clear();
            foreach (var g in G.AllGames)
            {
                if (!g || g.inDevelopment || (!g.isOnMarket && !Mine(g))) continue;
                double r = RawScore(g);
                if (r <= 0.5) continue;
                if (Mine(g) && E != null && E.Games.TryGetValue(g.myID, out var eg)) r = G.Clamp(r * (0.8 + 0.4 * eg.Scene / 100.0), 0, 100);
                _score[g.myID] = r;
            }
        }

        /// <summary>E-Sport-Eignung inkl. eigener Szene (0–100).</summary>
        public static double Score(gameScript g)
        {
            if (!g) return 0;
            RefreshScores();
            return _score.TryGetValue(g.myID, out var v) ? v : 0;
        }

        public static List<KeyValuePair<gameScript, double>> TopTitles(int n)
        {
            RefreshScores();
            return _score.OrderByDescending(kv => kv.Value).Take(n).Select(kv => new KeyValuePair<gameScript, double>(G.Game(kv.Key), kv.Value)).Where(kv => kv.Key).ToList();
        }

        static bool Mine(gameScript g) => g && (g.developerID == G.PlayerId || g.publisherID == G.PlayerId);

        public static IEnumerable<gameScript> OwnEligible() => G.AllGames.Where(g => Mine(g) && g.isOnMarket && !g.inDevelopment && Score(g) >= 3).OrderByDescending(Score);

        public static EsGame Info(gameScript g)
        {
            if (!g || E == null) return null;
            if (!E.Games.TryGetValue(g.myID, out var eg)) { eg = new EsGame { GameId = g.myID, Name = g.GetNameSimple() }; E.Games[g.myID] = eg; }
            return eg;
        }

        /// <summary>Möglicher Spitzenwert an Zuschauern bei einem großen Event zu diesem Spiel.</summary>
        public static double ViewerBase(gameScript g) => Audience(G.YearF) * 0.004 * Math.Pow(Score(g) / 100.0, 1.3);

        static double RateSponsor() => 0.06 * CpiIdx * (G.YearF < 2011 ? 0.6 : 1) * (1 + 0.04 * Departments.Mkt);
        static double RateMedia() => (G.YearF < 2015 ? 0.01 : 0.035) * CpiIdx;
        static double RateMerch() => 0.008 * CpiIdx;

        static void Income(double v, string key) { if (v <= 0) return; G.Earn(v, Book.Esports, key); E.IncomeYear += v; E.IncomeTotal += v; }
        static void CostMkt(double v, string key) { if (v <= 0) return; G.PayGame(v, 12, key); E.CostYear += v; E.CostTotal += v; }
        static void CostMisc(double v, string key) { if (v <= 0) return; G.Pay(v, Book.MiscExpense, key); E.CostYear += v; E.CostTotal += v; }

        static void AddHours(gameScript g, double hours, double peak)
        {
            var eg = Info(g); if (eg == null) return;
            eg.HoursYear += hours; eg.HoursTotal += hours; eg.PeakViewers = Math.Max(eg.PeakViewers, peak);
            E.HoursYear += hours; E.HoursMonth += hours;
            // Co-Streams: E-Sport erscheint auch in den Streamerzahlen des Spiels
            try
            {
                if (Streamers.On)
                {
                    var I = S.X.Ind;
                    if (!I.Streams.TryGetValue(g.myID, out var st)) { st = new StreamStat { GameId = g.myID }; I.Streams[g.myID] = st; }
                    st.HoursWeek += hours * 0.25; st.HoursTotal += hours * 0.25;
                }
            }
            catch { }
        }

        // ===================================================================== Organisationen
        public static double OrgStrength(EsportData.Org o)
        {
            double form = E != null && E.OrgForm.TryGetValue(o.Name, out var f) ? f : 0;
            // junge Organisationen brauchen ein paar Jahre
            double ramp = G.Clamp((G.YearF - o.From) / 3.0, 0.6, 1);
            return o.Strength * ramp + form;
        }

        // Fiktive Clans und kleine Teams füllen das Feld, vor allem in den frühen Jahren.
        static readonly string[] ClanNames = { "Clan Nordlicht", "Team Pixelwerk", "Rheinland Raiders", "Digital Wolves", "Polar Foxes", "Night Owls Gaming", "Kraken Esports", "Steel Hornets", "Bavarian Bytes", "Iron Lynx", "Crimson Phoenix", "Baltic Storm", "Alpine Eagles", "Neon Tigers", "Frost Giants", "Silver Ravens" };
        static double ClanStrength(int i) => 42 + (i * 37 % 25);

        /// <summary>Stärke eines Teams nach Name (echte Organisation, Clan oder eigenes Team).</summary>
        public static double StrengthOf(string name, int gameId = -1)
        {
            if (E?.Team != null && name == E.Team.Name)
            {
                var r = E.Team.Rosters.FirstOrDefault(x => x.GameId == gameId && x.Players.Count > 0) ?? E.Team.Rosters.FirstOrDefault(x => x.Players.Count > 0);
                return r != null ? RosterStrength(r) : 40;
            }
            var o = OrgByName(name);
            if (o != null) return OrgStrength(o);
            int ci = Array.IndexOf(ClanNames, name);
            return ci >= 0 ? ClanStrength(ci) : 45;
        }

        /// <summary>Teilnehmerfeld eines Turniers: Bei großen Titeln die stärksten Organisationen, bei kleinen ein gemischtes Feld.</summary>
        static List<KeyValuePair<string, double>> FieldFor(double titleScore, int n)
        {
            var cands = EsportData.ActiveOrgs(G.Year).Select(o => new KeyValuePair<string, double>(o.Name, OrgStrength(o))).ToList();
            for (int i = 0; i < ClanNames.Length; i++) cands.Add(new KeyValuePair<string, double>(ClanNames[i], ClanStrength(i)));
            double pick = G.Clamp(titleScore / 60.0, 0.2, 1);
            return cands.OrderByDescending(c => c.Value * pick + G.Rand(0, 60) * (1 - pick) + G.Rand(-6, 6)).Take(n).ToList();
        }

        static string SoloWinner() => EsportData.TagA[UnityEngine.Random.Range(0, EsportData.TagA.Length)] + EsportData.TagB[UnityEngine.Random.Range(0, EsportData.TagB.Length)]
            + " (" + new[] { "US", "US", "JP", "GB", "DE", "FR", "CA", "KR" }[UnityEngine.Random.Range(0, 8)] + ")";

        static string PickWinner(double titleScore, out string second, EsRoster mine = null, double mineStrength = 0)
        {
            if (G.Year < 1997) { second = SoloWinner(); return SoloWinner(); }
            var perf = FieldFor(titleScore, 12).Select(o => new KeyValuePair<string, double>(o.Key, o.Value + G.Gauss() * 6)).ToList();
            if (mine != null) perf.Add(new KeyValuePair<string, double>(E.Team.Name, mineStrength + G.Gauss() * 6));
            var ord = perf.OrderByDescending(x => x.Value).ToList();
            second = ord.Count > 1 ? ord[1].Key : "";
            return ord.Count > 0 ? ord[0].Key : SoloWinner();
        }

        static void CountTitle(string org)
        {
            if (string.IsNullOrEmpty(org)) return;
            E.OrgTitles[org] = (E.OrgTitles.TryGetValue(org, out var a) ? a : 0) + 1;
            E.OrgTitlesYear[org] = (E.OrgTitlesYear.TryGetValue(org, out var b) ? b : 0) + 1;
        }

        // ===================================================================== Turniere
        public static readonly int[] TierFrom = { 1980, 1980, 1997, 2005 };
        static readonly double[] TierProd = { 15000, 120000, 1.2e6, 5e6 };
        static readonly double[] TierMinPrize = { 2000, 25000, 250000, 1e6 };
        static readonly double[] TierF = { 0.04, 0.2, 0.6, 1.0 };
        static readonly double[] TierHours = { 6, 16, 36, 60 };
        static readonly int[] TierLead = { 2, 6, 12, 24 };
        static readonly double[] TierTickets = { 0, 1500 * 25, 10000 * 55, 35000 * 85 };
        static readonly double[] TierScene = { 1, 3, 6, 10 };
        static readonly double[] TierHype = { 1, 3, 7, 14 };
        static readonly double[] TierMinScore = { 0, 5, 15, 30 };

        public static string TierName(int t)
        {
            bool early = G.YearF < 1995;
            switch (t)
            {
                case 0: return early ? Loc.T("Highscore-Wettbewerb", "High-score contest") : Loc.T("Online-Cup", "Online cup");
                case 1: return early ? Loc.T("Meisterschaft", "Championship") : Loc.T("LAN-Turnier", "LAN tournament");
                case 2: return Loc.T("Major (Arena)", "Major (arena)");
                default: return Loc.T("Weltmeisterschaft (Stadion)", "World championship (stadium)");
            }
        }

        public static double ProductionCost(int tier) => TierProd[tier] * CpiIdx * (1 + 0.15 * Math.Min(3, Math.Max(0, (G.YearF - 2015) / 5.0)));
        public static double MinPrize(int tier) => TierMinPrize[tier] * CpiIdx;
        public static int LeadWeeks(int tier) => TierLead[tier];
        public static bool CanCrowdfund(gameScript g, int tier) => g && g.gameTyp > 0 && tier >= 2 && G.YearF >= 2013;
        public static double CrowdfundEstimate(gameScript g) => g ? Math.Min(40e6 * CpiIdx, Math.Max(0, g.abonnements) * 0.8 * CpiIdx * Score(g) / 100.0) : 0;

        static int RecentEvents(int gameId) => E.Events.Count(e => e.GameId == gameId && e.Status == 1 && G.Now - e.Week < 26);

        /// <summary>Prognose für ein Turnier: Spitzenzuschauer, Stunden, Einnahmen.</summary>
        public static void Forecast(gameScript g, int tier, double prize, bool crowd, out double peak, out double hours, out double revenue, out double cost)
        {
            var eg = Info(g);
            double prizeF = 1 + 0.22 * Math.Log10(Math.Max(1, prize / Math.Max(1, MinPrize(tier))));
            double sceneF = 0.5 + (eg != null ? eg.Scene : 0) / 100.0;
            double fatigue = 1.0 / (1 + 0.35 * (eg != null ? RecentEvents(g.myID) : 0));
            double excl = eg != null && eg.Policy == 2 ? 1.2 : 1;
            double cf = crowd && CanCrowdfund(g, tier) ? 1.15 : 1;
            double hypeF = 0.85 + g.hype / 300.0;
            peak = ViewerBase(g) * TierF[tier] * prizeF * sceneF * fatigue * excl * cf * hypeF;
            hours = peak * 0.45 * TierHours[tier];
            double tickets = TierTickets[tier] * CpiIdx * G.Clamp(Score(g) / 50.0, 0.2, 1);
            revenue = hours * (RateSponsor() + (tier >= 2 ? RateMedia() : RateMedia() * 0.3) + RateMerch()) + tickets;
            if (crowd && CanCrowdfund(g, tier)) revenue += CrowdfundEstimate(g) * 3;
            cost = ProductionCost(tier) + prize;
        }

        public static string PlanEvent(gameScript g, int tier, double prize, bool crowd)
        {
            if (!On) return Loc.T("E-Sport ist in diesem Spielstand aus oder es ist noch zu früh (ab 1980).", "Esports is off in this save or it is too early (from 1980).");
            if (!g || !Mine(g) || !g.isOnMarket) return Loc.T("Nur eigene Spiele im Handel.", "Only your own games on the market.");
            if (tier < 0 || tier > 3) return "?";
            if (G.Year < TierFrom[tier]) return Loc.T($"{TierName(tier)} gibt es erst ab {TierFrom[tier]}.", $"{TierName(tier)} only from {TierFrom[tier]}.");
            double sc = Score(g);
            if (sc < TierMinScore[tier]) return Loc.T($"Das Spiel eignet sich dafür zu wenig (E-Sport-Eignung {sc:0}, nötig {TierMinScore[tier]:0}).", $"The game is not suited enough (esports score {sc:0}, needs {TierMinScore[tier]:0}).");
            var eg = Info(g);
            if (tier == 3 && eg.Scene < 30) return Loc.T("Für eine Weltmeisterschaft braucht das Spiel eine Szene von mindestens 30.", "A world championship needs a scene of at least 30.");
            if (E.Events.Count(e => e.Status == 0) >= 6) return Loc.T("Höchstens 6 Turniere gleichzeitig in Planung.", "At most 6 tournaments planned at once.");
            if (E.Events.Any(e => e.Status == 0 && e.GameId == g.myID && e.Tier == tier)) return Loc.T("Für dieses Spiel ist schon ein Turnier dieser Stufe geplant.", "A tournament of this tier is already planned for this game.");
            prize = Math.Max(prize, MinPrize(tier));
            double prod = ProductionCost(tier);
            double dep = prod * 0.2;
            if (!G.CanPay(dep)) return Loc.T("Nicht genug Geld für die Anzahlung.", "Not enough money for the deposit.");
            CostMkt(dep, "esport.production");
            var ev = new EsEvent
            {
                Id = E.NextId++, GameId = g.myID, GameName = g.GetNameSimple(), Tier = tier, PlannedWeek = G.Now, Week = G.Now + LeadWeeks(tier),
                PrizePool = prize, Production = prod, Deposit = dep, Crowdfunded = crowd && CanCrowdfund(g, tier),
                City = tier >= 1 ? EsportData.Cities[UnityEngine.Random.Range(0, EsportData.Cities.Length)] : "Online",
            };
            ev.Name = EventName(g, tier);
            E.Events.Add(ev);
            g.AddHype((float)(TierHype[tier] * 0.3)); if (g.hype > 100) g.hype = 100;
            News.Add(Loc.T($"Angekündigt: {ev.Name} ({TierName(tier)}) am {G.DateOf(ev.Week)} – Preisgeld {G.MoneyShort(prize)}.", $"Announced: {ev.Name} ({TierName(tier)}) on {G.DateOf(ev.Week)} – prize pool {G.MoneyShort(prize)}."), News.Own, G.PlayerId, true);
            return null;
        }

        static string EventName(gameScript g, int tier)
        {
            string n = g.GetNameSimple();
            switch (tier)
            {
                case 0: return n + (G.YearF < 1995 ? Loc.T(" Highscore-Challenge", " High Score Challenge") : " Cup #" + (Info(g).Events + 1));
                case 1: return n + (G.YearF < 1995 ? Loc.T(" Meisterschaft ", " Championship ") : " LAN ") + G.Year;
                case 2: return n + " Major " + G.Year;
                default: return n + " World Championship " + G.Year;
            }
        }

        public static string CancelEvent(EsEvent ev)
        {
            if (ev == null || ev.Status != 0) return Loc.T("Nicht mehr möglich.", "Not possible anymore.");
            ev.Status = 2;
            Reputation.Change(ev.Tier >= 2 ? -2 : -1, Loc.T("Turnier abgesagt", "Tournament cancelled"));
            News.Add(Loc.T($"{ev.Name} wurde abgesagt. Die Anzahlung ist verloren.", $"{ev.Name} was cancelled. The deposit is lost."), News.Own, G.PlayerId, true);
            return null;
        }

        static void RunEvent(EsEvent ev)
        {
            var g = G.Game(ev.GameId);
            if (!g || !g.isOnMarket) { ev.Status = 2; News.Add(Loc.T($"{ev.Name} fällt aus – das Spiel ist nicht mehr im Handel.", $"{ev.Name} is off – the game is no longer on sale."), News.Own, G.PlayerId); return; }
            var eg = Info(g);
            Forecast(g, ev.Tier, ev.PrizePool, ev.Crowdfunded, out double peak, out double hours, out _, out _);
            peak *= G.Rand(0.8, 1.2); hours = peak * 0.45 * TierHours[ev.Tier];
            ev.Peak = peak; ev.Hours = hours;
            ev.Sponsor = hours * RateSponsor();
            ev.Media = hours * (ev.Tier >= 2 ? RateMedia() : RateMedia() * 0.3);
            ev.Merch = hours * RateMerch();
            ev.Tickets = TierTickets[ev.Tier] * CpiIdx * G.Clamp(Score(g) / 50.0, 0.2, 1) * G.Rand(0.8, 1.05);
            if (ev.Crowdfunded) { ev.Crowdfund = CrowdfundEstimate(g) * G.Rand(0.8, 1.2); ev.Compendium = ev.Crowdfund * 3; }
            // Kosten: Rest der Produktion und Preisgeld (Crowdfunding-Anteil zahlen die Spieler)
            double rest = Math.Max(0, ev.Production - ev.Deposit);
            CostMkt(rest, "esport.production");
            CostMkt(ev.PrizePool, "esport.prize");
            ev.Cost = ev.Production + ev.PrizePool;
            Income(ev.Sponsor, "esport.sponsor");
            Income(ev.Media, "esport.media");
            Income(ev.Tickets, "esport.tickets");
            Income(ev.Merch, "esport.merch");
            Income(ev.Compendium, "esport.compendium");
            // Gewinner
            EsRoster mine = E.Team?.Rosters.FirstOrDefault(r => r.GameId == g.myID && r.Players.Count >= RosterSize(r.Genre));
            ev.Winner = PickWinner(Score(g), out ev.Second, mine, mine != null ? RosterStrength(mine) : 0);
            if (G.Year >= 1997) CountTitle(ev.Winner);
            if (mine != null && ev.Winner == E.Team.Name)
            {
                double win = (ev.PrizePool + ev.Crowdfund) * 0.4;
                TeamPrize(mine, win, 1, ev.Name);
                if (G.Chance(0.35)) { Reputation.Change(-1, Loc.T("Eigenes Team gewinnt eigenes Turnier", "Own team wins own tournament")); News.Add(Loc.T($"Stirnrunzeln in der Szene: Dein eigenes Team gewinnt dein eigenes Turnier „{ev.Name}“.", $"Raised eyebrows: your own team wins your own tournament \"{ev.Name}\"."), News.Own, G.PlayerId); }
            }
            // Wirkung
            AddHours(g, hours, peak);
            eg.Events++;
            eg.Scene = G.Clamp(eg.Scene + TierScene[ev.Tier] * (0.6 + Score(g) / 100.0), 0, 100);
            g.AddHype((float)(TierHype[ev.Tier] * (0.5 + Score(g) / 100.0))); if (g.hype > 100) g.hype = 100;
            eg.BumpUntil = G.Now + 8;
            eg.BumpF = Math.Max(eg.BumpF > 1 && eg.BumpUntil > G.Now ? eg.BumpF : 1, 1 + 0.01 + TierF[ev.Tier] * 0.08 * (Score(g) / 100.0 + 0.2));
            int fans = (int)Math.Min(200000, hours / 400.0);
            if (fans > 0) { try { G.M.AddFans(fans, g.maingenre); } catch { } }
            if (g.gameTyp > 0 && g.abonnements > 0) g.abonnements += (long)(g.abonnements * 0.005 * (ev.Tier + 1));
            ev.Status = 1;
            double profit = ev.Sponsor + ev.Media + ev.Tickets + ev.Merch + ev.Compendium - ev.Cost;
            string res = Loc.T($"{ev.Name}: {ev.Winner} gewinnt vor {ev.Second}. {G.Num(peak)} Zuschauer in der Spitze, {G.Num(hours)} Stunden – Ergebnis {G.MoneyShort(profit)}.",
                               $"{ev.Name}: {ev.Winner} wins ahead of {ev.Second}. Peak {G.Num(peak)} viewers, {G.Num(hours)} hours – result {G.MoneyShort(profit)}.");
            News.Add(res, News.Own, G.PlayerId, ev.Tier >= 2);
            AddLog(res);
        }

        static void AddLog(string s) { E.Log.Add(G.MonthYear(G.Now) + ": " + s); if (E.Log.Count > 80) E.Log.RemoveAt(0); }

        // ===================================================================== Ligen
        public static readonly int[] FormatFrom = { 1997, 2005, 2015 };
        static readonly double[] FormatCost = { 8000, 60000, 250000 };
        static readonly double[] FormatView = { 0.08, 0.25, 0.45 };
        static readonly double[] FormatHours = { 4, 10, 14 };
        static readonly double[] FormatShare = { 0, 0.2, 0.4 };
        static readonly double[] FormatMinScore = { 10, 20, 40 };

        public static string FormatName(int f)
        {
            switch (f)
            {
                case 0: return Loc.T("Offener Circuit", "Open circuit");
                case 1: return Loc.T("Pro-Liga (Partnerteams)", "Pro league (partner teams)");
                default: return Loc.T("Franchise-Liga (feste Startplätze)", "Franchise league (fixed slots)");
            }
        }

        public static double LeagueWeeklyCost(int f) => FormatCost[f] * CpiIdx;
        public static double MinSeasonPrize(int f) => new[] { 50000.0, 400000, 1500000 }[f] * CpiIdx;
        public static double Stipend() => 150000 * Math.Max(0.15, MarketIdx) * Math.Min(1.5, CpiIdx);
        public static double FairFee(gameScript g)
        {
            var eg = Info(g);
            return 22e6 * Math.Pow(Score(g) / 100.0, 1.5) * (0.4 + (eg != null ? eg.Scene : 0) / 100.0 * 0.8) * MarketIdx;
        }

        /// <summary>Wie viele Organisationen bei dieser Gebühr einen Startplatz kaufen würden.</summary>
        public static int FranchiseBuyers(gameScript g, double fee)
        {
            double fair = FairFee(g);
            return EsportData.ActiveOrgs(G.Year).Count(o => fair * (0.6 + OrgStrength(o) / 100.0 * 0.8) >= fee);
        }

        public static string CreateLeague(gameScript g, int format, int slots, double prize, double fee)
        {
            if (!On) return Loc.T("E-Sport ist in diesem Spielstand aus.", "Esports is off in this save.");
            if (!g || !Mine(g) || !g.isOnMarket) return Loc.T("Nur eigene Spiele im Handel.", "Only your own games on the market.");
            if (G.Year < FormatFrom[format]) return Loc.T($"{FormatName(format)} gibt es erst ab {FormatFrom[format]}.", $"{FormatName(format)} only from {FormatFrom[format]}.");
            if (E.Leagues.Any(l => l.Active && l.GameId == g.myID)) return Loc.T("Für dieses Spiel läuft schon eine Liga.", "This game already has a league.");
            double sc = Score(g);
            if (sc < FormatMinScore[format]) return Loc.T($"E-Sport-Eignung {sc:0} reicht nicht (nötig {FormatMinScore[format]:0}).", $"Esports score {sc:0} is not enough (needs {FormatMinScore[format]:0}).");
            var eg = Info(g);
            if (format == 2 && eg.Scene < 40) return Loc.T("Eine Franchise-Liga braucht eine Szene von mindestens 40.", "A franchise league needs a scene of at least 40.");
            prize = Math.Max(prize, MinSeasonPrize(format));
            slots = format == 0 ? 16 : G.Clamp(slots, 8, format == 1 ? 12 : 20);
            var lg = new EsLeague { Id = E.NextId++, GameId = g.myID, GameName = g.GetNameSimple(), Format = format, Slots = slots, PrizePool = prize, StartYear = G.Year, FranchiseFee = format == 2 ? fee : 0 };
            lg.Name = g.GetNameSimple() + (format == 0 ? " Open Circuit" : format == 1 ? " Pro League" : " League");
            var orgs = EsportData.ActiveOrgs(G.Year).OrderByDescending(o => OrgStrength(o) + G.Rand(-10, 10)).ToList();
            if (format == 2)
            {
                double fair = FairFee(g);
                var buyers = orgs.Where(o => fair * (0.6 + OrgStrength(o) / 100.0 * 0.8) * G.Rand(0.9, 1.1) >= fee).Take(slots).ToList();
                if (buyers.Count < 6) return Loc.T($"Zu dieser Gebühr finden sich nur {buyers.Count} Käufer (mindestens 6 nötig). Gebühr senken oder Szene ausbauen.", $"Only {buyers.Count} buyers at this fee (at least 6 needed). Lower the fee or grow the scene.");
                lg.Slots = buyers.Count;
                double bonus = 1 + Departments.ContractBonus();
                foreach (var o in buyers) { lg.Teams.Add(new EsSlot { Org = o.Name, Paid = fee * bonus }); }
                lg.FeesCollected = fee * bonus * buyers.Count;
                Income(lg.FeesCollected, "esport.franchise");
            }
            else
            {
                foreach (var o in FieldFor(Score(g), slots)) lg.Teams.Add(new EsSlot { Org = o.Key });
                int fill = 1;
                while (lg.Teams.Count < slots) lg.Teams.Add(new EsSlot { Org = Loc.T("Amateurteam ", "Amateur team ") + fill++ });
                if (E.Team != null && E.Team.Rosters.Any(r => r.GameId == g.myID && r.Players.Count > 0))
                    lg.Teams[lg.Teams.Count - 1] = new EsSlot { Org = E.Team.Name, Mine = true };
            }
            E.Leagues.Add(lg);
            eg.Scene = G.Clamp(eg.Scene + 3 + format * 2, 0, 100);
            g.AddHype(3 + format * 3); if (g.hype > 100) g.hype = 100;
            string fees = format == 2 ? Loc.T($" {lg.Teams.Count} Organisationen zahlen zusammen {G.MoneyShort(lg.FeesCollected)} für ihre Startplätze.", $" {lg.Teams.Count} organisations pay {G.MoneyShort(lg.FeesCollected)} in total for their slots.") : "";
            News.Add(Loc.T($"Neue Liga: {lg.Name} ({FormatName(format)}) startet mit {lg.Teams.Count} Teams.{fees}", $"New league: {lg.Name} ({FormatName(format)}) launches with {lg.Teams.Count} teams.{fees}"), News.Own, G.PlayerId, true);
            AddLog(lg.Name + Loc.T(" gegründet", " founded"));
            return null;
        }

        public static double EndLeagueCost(EsLeague lg)
        {
            if (lg.Format == 2 && lg.Seasons < 5) return lg.FeesCollected * 0.5 * (1 - lg.Seasons / 5.0) * Departments.PenaltyFactor();
            if (lg.Format == 1) return Stipend() * lg.Teams.Count(t => !t.Mine) * 0.5;
            return 0;
        }

        public static string EndLeague(EsLeague lg)
        {
            if (lg == null || !lg.Active) return Loc.T("Liga läuft nicht.", "League not running.");
            double c = EndLeagueCost(lg);
            if (c > 0) { if (!G.CanPay(c)) return Loc.T("Nicht genug Geld für die Abfindung der Teams.", "Not enough money to compensate the teams."); CostMisc(c, "esport.refund"); }
            lg.Active = false; lg.EndWeek = G.Now;
            var eg = E.Games.TryGetValue(lg.GameId, out var x) ? x : null;
            if (eg != null) eg.Scene = G.Clamp(eg.Scene - 8 - lg.Format * 4, 0, 100);
            Reputation.Change(lg.Format == 2 ? -3 : -1, Loc.T("Liga eingestellt", "League shut down"));
            News.Add(Loc.T($"{lg.Name} wird eingestellt." + (c > 0 ? $" Die Teams erhalten {G.MoneyShort(c)} Entschädigung." : ""), $"{lg.Name} is shut down." + (c > 0 ? $" Teams receive {G.MoneyShort(c)} compensation." : "")), News.Own, G.PlayerId, true);
            return null;
        }

        static void LeagueWeekly(EsLeague lg)
        {
            var g = G.Game(lg.GameId);
            if (!g || !g.isOnMarket) { lg.Active = false; lg.EndWeek = G.Now; News.Add(Loc.T($"{lg.Name} endet – das Spiel ist nicht mehr im Handel.", $"{lg.Name} ends – the game is no longer on sale."), News.Own, G.PlayerId); return; }
            var eg = Info(g);
            double strength = lg.Teams.Count > 0 ? lg.Teams.Average(t => StrengthOf(t.Org, lg.GameId)) : 45;
            double peak = ViewerBase(g) * FormatView[lg.Format] * (lg.Rep / 50.0) * (0.5 + eg.Scene / 100.0) * (0.6 + strength / 160.0) * G.Rand(0.85, 1.15);
            double hours = peak * 0.5 * FormatHours[lg.Format];
            lg.PeakViewers = Math.Max(lg.PeakViewers, peak); lg.HoursYear += hours;
            AddHours(g, hours, peak);
            double rev = hours * (RateSponsor() + (lg.Format >= 1 ? RateMedia() : 0) + RateMerch());
            double cost = LeagueWeeklyCost(lg.Format);
            CostMkt(cost, "esport.league");
            Income(rev * 0.75, "esport.sponsor");
            Income(rev * 0.25, lg.Format >= 1 ? "esport.media" : "esport.merch");
            double share = rev * FormatShare[lg.Format];
            if (share > 0) CostMisc(share, "esport.teamshare");
            lg.IncomeYear += rev; lg.IncomeTotal += rev; lg.CostYear += cost + share; lg.CostTotal += cost + share;
            // Spieltag
            var t = lg.Teams.OrderBy(_ => UnityEngine.Random.value).ToList();
            for (int i = 0; i + 1 < t.Count; i += 2)
            {
                double a = StrengthOf(t[i].Org, lg.GameId) + G.Gauss() * 8, b = StrengthOf(t[i + 1].Org, lg.GameId) + G.Gauss() * 8;
                if (a >= b) { t[i].W++; t[i + 1].L++; } else { t[i + 1].W++; t[i].L++; }
            }
            if (G.Chance(0.3)) { g.AddHype(0.5f + lg.Format * 0.5f); if (g.hype > 100) g.hype = 100; }
        }

        static EsportData.Org OrgByName(string n) => EsportData.Orgs.FirstOrDefault(o => o.Name == n);

        static void LeagueMonthly(EsLeague lg)
        {
            var g = G.Game(lg.GameId); if (!g) return;
            var eg = Info(g);
            double target = 25 + Score(g) * 0.35 + eg.Scene * 0.25 + Math.Log10(Math.Max(1, lg.PrizePool / MinSeasonPrize(lg.Format))) * 6 + lg.Format * 5;
            lg.Rep = G.Clamp(lg.Rep + (target - lg.Rep) * 0.08, 0, 100);
            if (lg.Format == 1 && G.Month % 3 == 1)
            {
                double st = Stipend() / 4 * lg.Teams.Count(t => !t.Mine);
                CostMisc(st, "esport.teamshare"); lg.CostYear += st; lg.CostTotal += st;
            }
            lg.Hist.Add((float)lg.Rep); if (lg.Hist.Count > 60) lg.Hist.RemoveAt(0);
        }

        static void LeagueSeasonEnd(EsLeague lg)
        {
            if (lg.Teams.Count == 0) return;
            var champ = lg.Teams.OrderByDescending(t => t.W - t.L + G.Rand(-1, 1)).First();
            lg.Seasons++;
            lg.Champions.Add((G.Year - 1) + ": " + champ.Org);
            CostMkt(lg.PrizePool, "esport.prize");
            lg.CostYear += lg.PrizePool; lg.CostTotal += lg.PrizePool;
            CountTitle(champ.Org);
            if (champ.Mine && E.Team != null)
            {
                var r = E.Team.Rosters.FirstOrDefault(x => x.GameId == lg.GameId) ?? E.Team.Rosters.FirstOrDefault();
                if (r != null) TeamPrize(r, lg.PrizePool * 0.35, 1, lg.Name);
            }
            string msg = Loc.T($"{lg.Name}: {champ.Org} ist Meister der Saison {G.Year - 1} ({champ.W}:{champ.L}).", $"{lg.Name}: {champ.Org} wins the {G.Year - 1} season ({champ.W}:{champ.L}).");
            News.Add(msg, News.Own, G.PlayerId, true); AddLog(msg);
            // Franchise-Teams ohne Perspektive springen ab
            if (lg.Format == 2 && lg.Rep < 30)
            {
                var leave = lg.Teams.Where(t => !t.Mine).OrderBy(t => t.W - t.L).Take(UnityEngine.Random.Range(1, 3)).ToList();
                foreach (var t in leave)
                {
                    double refund = t.Paid * 0.3 * Departments.PenaltyFactor();
                    CostMisc(refund, "esport.refund"); lg.Teams.Remove(t);
                    News.Add(Loc.T($"{t.Org} verlässt {lg.Name} und erhält {G.MoneyShort(refund)} der Startplatzgebühr zurück.", $"{t.Org} leaves {lg.Name} and gets {G.MoneyShort(refund)} of its slot fee back."), News.Own, G.PlayerId);
                }
                if (lg.Teams.Count < 6) EndLeague(lg);
            }
            foreach (var t in lg.Teams) { t.W = 0; t.L = 0; }
            lg.IncomeYear = 0; lg.CostYear = 0; lg.HoursYear = 0;
        }

        // ===================================================================== Lizenzen und Szene
        public static string PolicyName(int p)
        {
            switch (p)
            {
                case 0: return Loc.T("Offen (Community frei)", "Open (community free)");
                case 1: return Loc.T("Lizenziert", "Licensed");
                default: return Loc.T("Exklusiv (nur eigene Events)", "Exclusive (own events only)");
            }
        }

        public static string BalanceName(int b)
        {
            switch (b)
            {
                case 0: return Loc.T("keins", "none");
                case 1: return Loc.T("kleines Team", "small team");
                default: return Loc.T("eigene Abteilung", "dedicated department");
            }
        }

        public static double BalanceMonthly(int b) => b <= 0 ? 0 : (b == 1 ? 40000 : 120000) * CpiIdx;

        static double LicenseFee(gameScript g, EsportData.Organizer o) => 2e6 * Math.Pow(Score(g) / 100.0, 1.5) * Math.Max(0.02, MarketIdx) * (o.MaxTier == 1 ? 0.3 : o.MaxTier == 2 ? 0.6 : 1.0) * (1 + Departments.ContractBonus());

        static void Offers()
        {
            foreach (var g in OwnEligible().ToList())
            {
                var eg = Info(g);
                double sc = Score(g);
                if (eg.Policy != 1 || sc < 15) continue;
                if (E.Deals.Count(d => d.Active && d.GameId == g.myID) >= 3) continue;
                if (S.Decisions.Any(d => d.Type == "es_license" && d.A == g.myID)) continue;
                if (!G.Chance(0.12 * sc / 50.0)) continue;
                bool fighting = g.maingenre == 10;
                var orgs = EsportData.ActiveOrganizers(G.Year).Where(o => (!o.FightingOnly || fighting) && !E.Deals.Any(d => d.Active && d.GameId == g.myID && d.Org == o.Name)).ToList();
                if (orgs.Count == 0) continue;
                var org = orgs[UnityEngine.Random.Range(0, orgs.Count)];
                double fee = LicenseFee(g, org) * G.Rand(0.8, 1.2);
                if (fee < 1000) continue;
                var d0 = Decisions.Push("es_license", Loc.T("Turnierlizenz: ", "Tournament licence: ") + org.Name,
                    Loc.T($"{org.Name} möchte zwei Jahre lang Turniere zu „{g.GetNameSimple()}“ veranstalten und bietet {G.MoneyShort(fee)} Lizenzgebühr im Jahr. Fremde Turniere vergrößern die Szene und bringen Zuschauer.",
                          $"{org.Name} wants to run tournaments of \"{g.GetNameSimple()}\" for two years and offers {G.MoneyShort(fee)} licence fee per year. Third-party events grow the scene and bring viewers."),
                    Loc.T("Annehmen", "Accept"), Loc.T("Nachverhandeln (+25 %, Risiko)", "Negotiate (+25%, risky)"), Loc.T("Ablehnen", "Decline"));
                if (d0 != null) { d0.A = g.myID; d0.B = EsportData.Organizers.IndexOf(org); d0.X = fee; d0.ExpireWeek = G.Now + 8; }
                break;                       // höchstens ein Angebot im Monat
            }
        }

        static void OnLicense(Decision d, int opt)
        {
            if (E == null) return;
            var g = G.Game(d.A);
            string org = d.B >= 0 && d.B < EsportData.Organizers.Count ? EsportData.Organizers[d.B].Name : "ESL";
            if (!g || opt == 2) return;
            double fee = d.X;
            if (opt == 1)
            {
                double chance = 0.55 + Departments.Law * 0.06;
                if (!G.Chance(chance)) { News.Add(Loc.T($"{org} zieht das Lizenzangebot für „{g.GetNameSimple()}“ zurück.", $"{org} withdraws its licence offer for \"{g.GetNameSimple()}\"."), News.Own, G.PlayerId); return; }
                fee *= 1.25;
            }
            E.Deals.Add(new EsDeal { Id = E.NextId++, GameId = g.myID, Org = org, FeeYear = fee, StartWeek = G.Now, EndWeek = G.Now + 96 });
            News.Add(Loc.T($"{org} veranstaltet künftig Turniere zu „{g.GetNameSimple()}“ ({G.MoneyShort(fee)} im Jahr).", $"{org} will run tournaments of \"{g.GetNameSimple()}\" ({G.MoneyShort(fee)} per year)."), News.Own, G.PlayerId, true);
        }

        static void SceneMonthly()
        {
            foreach (var kv in E.Games.ToList())
            {
                var eg = kv.Value;
                var g = G.Game(kv.Key);
                if (!g) { if (eg.Scene <= 0.5) E.Games.Remove(kv.Key); else eg.Scene *= 0.9; continue; }
                eg.Name = g.GetNameSimple();
                if (!g.isOnMarket) { eg.Scene *= 0.93; eg.Balance = 0; continue; }
                double raw = RawScore(g);
                int deals = E.Deals.Count(d => d.Active && d.GameId == g.myID);
                bool league = E.Leagues.Any(l => l.Active && l.GameId == g.myID);
                double target = raw * (eg.Policy == 0 ? 1.1 : eg.Policy == 2 ? 0.85 : 1.0) + 10 * eg.Balance + (league ? 8 : 0) + deals * 3;
                double speed = eg.Policy == 0 ? 0.06 : eg.Policy == 2 ? 0.025 : 0.04;
                eg.Scene = G.Clamp(eg.Scene + (Math.Min(100, target) - eg.Scene) * speed, 0, 100);
                // Pflege
                double bc = BalanceMonthly(eg.Balance);
                if (bc > 0) { if (G.CanPay(bc)) CostMisc(bc, "esport.balance"); else eg.Balance = 0; }
                eg.Integrity = G.Clamp(eg.Integrity + (55 + eg.Balance * 18 - eg.Integrity) * 0.05, 0, 100);
                // Community-Turniere bei offener Politik, Turniere der Lizenznehmer
                if (eg.Policy == 0 && raw >= 8)
                {
                    double h = ViewerBase(g) * 0.04 * 0.45 * 30 * G.Rand(0.6, 1.3);
                    AddHours(g, h, h / 15);
                }
                foreach (var d in E.Deals.Where(x => x.Active && x.GameId == g.myID))
                {
                    var o = EsportData.Organizers.FirstOrDefault(x => x.Name == d.Org);
                    double tf = o == null ? 0.5 : o.MaxTier == 1 ? 0.25 : o.MaxTier == 2 ? 0.5 : 0.8;
                    double h = ViewerBase(g) * 0.15 * tf * 0.45 * 20 * G.Rand(0.7, 1.3);
                    AddHours(g, h, h / 9);
                }
                // Skandale: Balance-Ärger, Cheater
                if (Score(g) >= 15 && G.Now - eg.LastScandalWeek > 48 && G.Chance(0.02 * (100 - eg.Integrity) / 50.0))
                {
                    eg.LastScandalWeek = G.Now;
                    bool cheat = G.Chance(0.5);
                    eg.Scene = G.Clamp(eg.Scene - (cheat ? 6 : 4), 0, 100);
                    if (cheat) Reputation.Change(-1, Loc.T("Cheating-Skandal", "Cheating scandal"));
                    News.Add(cheat ? Loc.T($"Cheating-Skandal bei einem Turnier zu „{g.GetNameSimple()}“ – die Szene fordert besseren Anti-Cheat.", $"Cheating scandal at a \"{g.GetNameSimple()}\" tournament – the scene demands better anti-cheat.")
                                   : Loc.T($"Profis klagen über das Balancing von „{g.GetNameSimple()}“ – mehrere Teams drohen mit Rückzug.", $"Pros complain about the balance of \"{g.GetNameSimple()}\" – several teams threaten to withdraw."), News.Own, G.PlayerId, true);
                }
            }
            // Lizenzzahlungen
            foreach (var d in E.Deals.Where(x => x.Active).ToList())
            {
                if (G.Now >= d.EndWeek || !G.Game(d.GameId) || !G.Game(d.GameId).isOnMarket) { d.Active = false; continue; }
                double m = d.FeeYear / 12; Income(m, "esport.license"); d.Paid += m;
            }
        }

        public static void SetPolicy(gameScript g, int p)
        {
            var eg = Info(g); if (eg == null) return;
            eg.Policy = G.Clamp(p, 0, 2);
        }

        public static void SetBalance(gameScript g, int b)
        {
            var eg = Info(g); if (eg == null) return;
            eg.Balance = G.Clamp(b, 0, 2);
        }

        // ===================================================================== Eigene Organisation
        public static double FoundCost() => 150000 * CpiIdx;
        public static int MaxRosters => 6;

        public static string FoundTeam(string name)
        {
            if (!On) return Loc.T("E-Sport ist in diesem Spielstand aus.", "Esports is off in this save.");
            if (G.Year < 1997) return Loc.T("Profi-Organisationen gibt es erst ab 1997.", "Pro organisations only from 1997.");
            if (E.Team != null) return Loc.T("Du hast schon eine Organisation.", "You already have an organisation.");
            name = (name ?? "").Trim();
            if (name.Length < 2) name = G.CompanyName + " Esports";
            double c = FoundCost();
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            CostMisc(c, "esport.found");
            E.Team = new EsTeam { Name = name, Founded = G.Year };
            News.Add(Loc.T($"Neu im E-Sport: {name} wird gegründet.", $"New in esports: {name} is founded."), News.Own, G.PlayerId, true);
            return null;
        }

        public static string DissolveTeam()
        {
            if (E.Team == null) return null;
            double c = E.Team.Rosters.Sum(r => r.Players.Sum(p => p.Salary)) * 0.5;
            if (c > 0) { if (!G.CanPay(c)) return Loc.T("Nicht genug Geld für die Abfindungen.", "Not enough money for severance."); G.Pay(c, Book.Severance, "esport.severance"); E.CostYear += c; E.CostTotal += c; }
            News.Add(Loc.T($"{E.Team.Name} zieht sich aus dem E-Sport zurück.", $"{E.Team.Name} withdraws from esports."), News.Own, G.PlayerId, true);
            foreach (var lg in E.Leagues) foreach (var s in lg.Teams.Where(x => x.Mine)) { s.Mine = false; s.Org = Loc.T("Amateurteam", "Amateur team"); }
            E.Team = null;
            return null;
        }

        public static int RosterSize(int genre)
        {
            switch (genre)
            {
                case 14: case 19: return 5;
                case 20: case 16: return 4;
                case 10: case 17: return 2;
                case 13: case 8: return 3;
                default: return 3;
            }
        }

        public static string AddRoster(gameScript g)
        {
            if (E.Team == null) return Loc.T("Erst eine Organisation gründen.", "Found an organisation first.");
            if (!g || Score(g) < 8) return Loc.T("Dieses Spiel hat keine nennenswerte Turnierszene.", "This game has no notable tournament scene.");
            if (E.Team.Rosters.Count >= MaxRosters) return Loc.T($"Höchstens {MaxRosters} Teams.", $"At most {MaxRosters} teams.");
            if (E.Team.Rosters.Any(r => r.GameId == g.myID)) return Loc.T("Für dieses Spiel gibt es schon ein Team.", "There already is a team for this game.");
            E.Team.Rosters.Add(new EsRoster { Id = E.NextId++, GameId = g.myID, GameName = g.GetNameSimple(), Genre = g.maingenre });
            EnsureAgents(g.maingenre);
            return null;
        }

        public static string RemoveRoster(EsRoster r)
        {
            if (E.Team == null || r == null) return null;
            double c = r.Players.Sum(p => p.Salary) * 0.5;
            if (c > 0) { if (!G.CanPay(c)) return Loc.T("Nicht genug Geld für die Abfindungen.", "Not enough money for severance."); G.Pay(c, Book.Severance, "esport.severance"); E.CostYear += c; E.CostTotal += c; }
            foreach (var p in r.Players) E.FreeAgents.Add(p);
            E.Team.Rosters.Remove(r);
            return null;
        }

        public static double SalaryFor(double skill)
        {
            double s = G.Clamp((skill - 40) / 55.0, 0, 1.1);
            return Math.Max(8000 * CpiIdx, (15000 + 600000 * s * s * s) * Math.Max(0.05, MarketIdx) * Math.Min(1.6, Math.Max(0.6, CpiIdx)));
        }

        static EsPlayer NewPlayer(int genre)
        {
            int age = UnityEngine.Random.Range(17, 28);
            double skill = G.Chance(0.06) ? G.Rand(84, 95) : G.Clamp(52 + G.Gauss() * 12, 35, 92);
            var p = new EsPlayer
            {
                Id = E.NextId++, Genre = genre, Age = age,
                Tag = EsportData.TagA[UnityEngine.Random.Range(0, EsportData.TagA.Length)] + EsportData.TagB[UnityEngine.Random.Range(0, EsportData.TagB.Length)] + (G.Chance(0.25) ? UnityEngine.Random.Range(1, 99).ToString() : ""),
                Country = EsportData.PlayerCountries[UnityEngine.Random.Range(0, EsportData.PlayerCountries.Length)],
                Skill = skill, Potential = G.Clamp(skill + (age < 21 ? G.Rand(3, 18) : age < 24 ? G.Rand(0, 8) : 0), 35, 98),
            };
            p.Salary = SalaryFor(p.Skill);
            return p;
        }

        static void EnsureAgents(int genre)
        {
            int have = E.FreeAgents.Count(p => p.Genre == genre);
            for (int i = have; i < 14; i++) E.FreeAgents.Add(NewPlayer(genre));
        }

        public static IEnumerable<EsPlayer> Agents(int genre) { EnsureAgents(genre); return E.FreeAgents.Where(p => p.Genre == genre).OrderByDescending(p => p.Skill); }

        public static double SigningFee(EsPlayer p) => p.Salary * 0.25;

        public static string Sign(EsRoster r, EsPlayer p, int years)
        {
            if (E.Team == null || r == null || p == null) return "?";
            if (r.Players.Count >= RosterSize(r.Genre) + 2) return Loc.T("Kader ist voll (Stammspieler plus zwei Ersatz).", "Roster is full (starters plus two subs).");
            double fee = SigningFee(p);
            if (!G.CanPay(fee)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            CostMisc(fee, "esport.transfer");
            E.FreeAgents.Remove(p);
            p.ContractEndYear = G.Year + Math.Max(1, years);
            p.Morale = 65;
            r.Players.Add(p);
            r.Synergy = Math.Max(0, r.Synergy - 20);
            return null;
        }

        public static string Release(EsRoster r, EsPlayer p)
        {
            if (r == null || p == null) return null;
            double c = p.Salary * Math.Max(0, p.ContractEndYear - G.Year + 1) * 0.4;
            if (c > 0) { if (!G.CanPay(c)) return Loc.T("Nicht genug Geld für die Abfindung.", "Not enough money for severance."); G.Pay(c, Book.Severance, "esport.severance"); E.CostYear += c; E.CostTotal += c; }
            r.Players.Remove(p);
            r.Synergy = Math.Max(0, r.Synergy - 15);
            p.Morale = 50;
            E.FreeAgents.Add(p);
            return null;
        }

        public static double RenewSalary(EsPlayer p) => SalaryFor(p.Skill) * (p.Morale >= 60 ? 1.0 : 1.15);

        public static string Renew(EsPlayer p, int years)
        {
            if (p == null) return null;
            double sal = RenewSalary(p);
            double fee = sal * 0.15;
            if (!G.CanPay(fee)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            CostMisc(fee, "esport.transfer");
            p.Salary = sal; p.ContractEndYear = Math.Max(p.ContractEndYear, G.Year) + Math.Max(1, years); p.Morale = Math.Min(100, p.Morale + 8);
            return null;
        }

        public static double TrainingMonthly(int lvl) => lvl <= 0 ? 0 : lvl * 8000 * Math.Max(0.25, MarketIdx) * Math.Min(1.6, Math.Max(0.6, CpiIdx));

        public static double RosterStrength(EsRoster r)
        {
            int n = RosterSize(r.Genre);
            var top = r.Players.OrderByDescending(p => p.Skill).Take(n).ToList();
            if (top.Count == 0) return 0;
            double avg = top.Average(p => p.Skill);
            if (top.Count < n) avg *= (double)top.Count / n * 0.8;
            double morale = (top.Average(p => p.Morale) - 55) / 12.0;
            return avg * (0.9 + 0.1 * r.Synergy / 100.0) + r.Training * 1.5 + morale + (E.Team != null ? E.Team.Brand / 50.0 : 0);
        }

        static readonly double[] PrizeShare = { 0.4, 0.2, 0.1, 0.1, 0.04, 0.04, 0.04, 0.04, 0.015, 0.015, 0.015, 0.015, 0.0, 0.0, 0.0, 0.0 };

        /// <summary>Monatliches Preisgeld der Turnierserie eines Titels (alle Veranstalter zusammen).</summary>
        public static double TitlePrizeMonth(gameScript g)
        {
            var top = TopTitles(20);
            double sum = top.Sum(kv => kv.Value * kv.Value);
            if (sum <= 0) return 0;
            double sc = Score(g);
            return Market(G.YearF) * 0.12 * (sc * sc / sum) / 12.0;
        }

        static void TeamPrize(EsRoster r, double amount, int rank, string ev)
        {
            if (E.Team == null || amount <= 0) return;
            Income(amount, "esport.prizewin");
            E.Team.PrizeYear += amount; E.Team.PrizeTotal += amount; r.PrizeTotal += amount;
            if (rank == 1)
            {
                r.Wins++; E.Team.TitlesYear++; CountTitle(E.Team.Name);
                E.Team.Trophies.Add(G.MonthYear(G.Now) + ": " + ev + " (" + G.MoneyShort(amount) + ")");
                if (E.Team.Trophies.Count > 60) E.Team.Trophies.RemoveAt(0);
                E.Team.Brand = G.Clamp(E.Team.Brand + 3, 0, 100);
            }
        }

        static void TeamMonthly()
        {
            var t = E.Team; if (t == null) return;
            double salaries = t.Rosters.Sum(r => r.Players.Sum(p => p.Salary)) / 12.0;
            double training = t.Rosters.Sum(r => TrainingMonthly(r.Training));
            if (salaries > 0) { G.Pay(salaries, Book.MiscExpense, "esport.salary"); E.CostYear += salaries; E.CostTotal += salaries; t.SalaryYear += salaries; t.CostTotal += salaries; }
            if (training > 0) { CostMisc(training, "esport.training"); t.CostTotal += training; }
            foreach (var r in t.Rosters)
            {
                var g = G.Game(r.GameId);
                if (g) r.GameName = g.GetNameSimple();
                r.Synergy = G.Clamp(r.Synergy + 4 + r.Training, 0, 100);
                foreach (var p in r.Players)
                {
                    if (p.Age < 24) p.Skill += (p.Potential - p.Skill) * (0.02 + 0.008 * r.Training);
                    else if (p.Age >= 27) p.Skill -= 0.15;
                    p.Skill = G.Clamp(p.Skill + G.Gauss() * 0.4, 30, 99);
                    p.Morale = G.Clamp(p.Morale + (55 - p.Morale) * 0.05, 0, 100);
                }
                if (!g || Score(g) < 5 || r.Players.Count < RosterSize(r.Genre)) { r.LastRank = -1; continue; }
                // Turniere des Monats
                double mine = RosterStrength(r) + G.Gauss() * 5;
                int rank = 1 + FieldFor(Score(g), 15).Count(o => o.Value + G.Gauss() * 5 > mine);
                r.Events++; r.LastRank = rank;
                r.RankHist.Add(rank); if (r.RankHist.Count > 36) r.RankHist.RemoveAt(0);
                if (rank <= 4) r.Top4++;
                double pool = TitlePrizeMonth(g);
                double win = rank <= PrizeShare.Length ? pool * PrizeShare[rank - 1] : 0;
                var org = EsportData.ActiveOrganizers(G.Year).Where(o => !o.FightingOnly || r.Genre == 10).OrderBy(_ => UnityEngine.Random.value).FirstOrDefault();
                string evName = (org != null ? org.Name + " – " : "") + r.GameName;
                if (win > 0) TeamPrize(r, win, rank, evName);
                foreach (var p in r.Players) p.Morale = G.Clamp(p.Morale + (rank == 1 ? 8 : rank <= 4 ? 3 : rank > 8 ? -3 : 0), 0, 100);
                if (rank == 1) { t.Fans = t.Fans * 1.06 + 3000 * Math.Max(0.1, MarketIdx); News.Add(Loc.T($"{t.Name} gewinnt bei {evName} ({G.MoneyShort(win)}).", $"{t.Name} wins at {evName} ({G.MoneyShort(win)})."), News.Own, G.PlayerId, true); }
                else if (rank <= 4) t.Fans *= 1.02;
                else if (rank > 8) t.Fans *= 0.995;
            }
            t.Fans = Math.Max(1000, t.Fans * 0.992);
            t.Brand = G.Clamp(t.Brand + (Departments.BrandStrength() * 30 - t.Brand) * 0.02, 0, 100);
            double spons = (t.Fans * 8 + t.Brand * 20000) * Math.Max(0.05, MarketIdx) / 12.0 * (1 + 0.04 * Departments.Mkt) * (t.Rosters.Count > 0 ? 1 : 0.2);
            Income(spons, "esport.teamsponsor"); t.SponsorYear += spons; t.SponsorTotal += spons;
            // Abwerbeversuche
            foreach (var r in t.Rosters)
                foreach (var p in r.Players.Where(x => x.Skill >= 82).ToList())
                {
                    if (!G.Chance(0.025) || S.Decisions.Any(d => d.Type == "es_poach" && d.A == p.Id)) continue;
                    var org = EsportData.ActiveOrgs(G.Year).OrderByDescending(o => OrgStrength(o) + G.Rand(-10, 10)).FirstOrDefault();
                    if (org == null) continue;
                    double fee = p.Salary * G.Rand(1.5, 3.0);
                    var d0 = Decisions.Push("es_poach", Loc.T("Ablöseangebot: ", "Transfer offer: ") + p.Tag,
                        Loc.T($"{org.Name} bietet {G.MoneyShort(fee)} Ablöse für {p.Tag} ({r.GameName}, Können {p.Skill:0}). Lehnst du ab, sinkt seine Stimmung.", $"{org.Name} offers a {G.MoneyShort(fee)} transfer fee for {p.Tag} ({r.GameName}, skill {p.Skill:0}). Declining lowers morale."),
                        Loc.T("Verkaufen", "Sell"), Loc.T("Ablehnen", "Decline"));
                    if (d0 != null) { d0.A = p.Id; d0.B = r.Id; d0.C = EsportData.Orgs.IndexOf(org); d0.X = fee; d0.ExpireWeek = G.Now + 6; }
                }
        }

        static void OnPoach(Decision d, int opt)
        {
            if (E?.Team == null) return;
            var r = E.Team.Rosters.FirstOrDefault(x => x.Id == d.B);
            var p = r?.Players.FirstOrDefault(x => x.Id == d.A);
            if (p == null) return;
            string org = d.C >= 0 && d.C < EsportData.Orgs.Count ? EsportData.Orgs[d.C].Name : "";
            if (opt == 0)
            {
                Income(d.X, "esport.transferin");
                r.Players.Remove(p); r.Synergy = Math.Max(0, r.Synergy - 20);
                News.Add(Loc.T($"{p.Tag} wechselt für {G.MoneyShort(d.X)} zu {org}.", $"{p.Tag} moves to {org} for {G.MoneyShort(d.X)}."), News.Own, G.PlayerId, true);
            }
            else p.Morale = G.Clamp(p.Morale - 15, 0, 100);
        }

        static void TeamYearStart()
        {
            var t = E.Team; if (t == null) return;
            foreach (var r in t.Rosters)
                foreach (var p in r.Players.ToList())
                {
                    p.Age++;
                    if (p.ContractEndYear < G.Year)
                    {
                        r.Players.Remove(p); r.Synergy = Math.Max(0, r.Synergy - 15);
                        News.Add(Loc.T($"Vertrag ausgelaufen: {p.Tag} verlässt {t.Name}.", $"Contract expired: {p.Tag} leaves {t.Name}."), News.Own, G.PlayerId);
                        if (G.Chance(0.5)) E.FreeAgents.Add(p);
                    }
                    else if (p.Age >= 31 && G.Chance(0.3))
                    {
                        r.Players.Remove(p);
                        News.Add(Loc.T($"{p.Tag} beendet mit {p.Age} die Profikarriere.", $"{p.Tag} retires at {p.Age}."), News.Own, G.PlayerId);
                    }
                }
            t.SponsorYear = 0; t.PrizeYear = 0; t.SalaryYear = 0; t.TitlesYear = 0;
        }

        // ===================================================================== Welt
        static void WorldMonthly()
        {
            foreach (var o in EsportData.ActiveOrgs(G.Year))
            {
                double f = E.OrgForm.TryGetValue(o.Name, out var v) ? v : 0;
                E.OrgForm[o.Name] = G.Clamp(f * 0.85 + G.Gauss() * 2.5, -12, 12);
            }
            // Große Turniere der Welt in den Nachrichten
            if (G.Now - E.LastWorldNewsWeek >= 8 && G.Chance(0.5))
            {
                var top = TopTitles(6).Where(kv => kv.Value >= 20 && !Mine(kv.Key)).ToList();
                var orgz = EsportData.ActiveOrganizers(G.Year).ToList();
                if (top.Count > 0 && orgz.Count > 0)
                {
                    var g = top[UnityEngine.Random.Range(0, top.Count)].Key;
                    var org = orgz.Where(o => !o.FightingOnly || g.maingenre == 10).OrderBy(_ => UnityEngine.Random.value).FirstOrDefault();
                    if (org != null)
                    {
                        string w = PickWinner(top.First(x => x.Key == g).Value, out _);
                        if (G.Year >= 1997) CountTitle(w);
                        double prize = TitlePrizeMonth(g) * G.Rand(0.3, 0.6);
                        string msg = G.Year >= 1997
                            ? Loc.T($"{org.Name}: {w} gewinnt das Turnier zu „{g.GetNameSimple()}“ ({G.MoneyShort(prize)} Preisgeld).", $"{org.Name}: {w} wins the \"{g.GetNameSimple()}\" tournament ({G.MoneyShort(prize)} prize money).")
                            : Loc.T($"{org.Name}: {w} stellt einen neuen Weltrekord in „{g.GetNameSimple()}“ auf.", $"{org.Name}: {w} sets a new world record in \"{g.GetNameSimple()}\".");
                        News.Add(msg, News.Market);
                        AddLog(msg);
                        E.LastWorldNewsWeek = G.Now;
                    }
                }
            }
            // Meilensteine
            int now = G.Year * 12 + G.Month;
            for (int i = 0; i < EsportData.Milestones.Length; i++)
            {
                if (E.MilestonesShown.Contains(i)) continue;
                var m = EsportData.Milestones[i];
                int at = m.Year * 12 + m.Month;
                if (now < at) continue;
                E.MilestonesShown.Add(i);
                if (now - at > 12) continue;           // ältere still übernehmen (Spielstart in späterem Jahr)
                string msg = Loc.T("E-Sport: ", "Esports: ") + Loc.T(m.De, m.En);
                News.Add(msg, News.Market, -1, true);
                AddLog(msg);
            }
        }

        public static IEnumerable<KeyValuePair<string, double>> TopTeams(int n)
        {
            if (E == null) return Enumerable.Empty<KeyValuePair<string, double>>();
            var list = EsportData.ActiveOrgs(G.Year).Select(o => new KeyValuePair<string, double>(o.Name, OrgStrength(o) + 6 * (E.OrgTitlesYear.TryGetValue(o.Name, out var t) ? t : 0))).ToList();
            if (E.Team != null && E.Team.Rosters.Count > 0)
                list.Add(new KeyValuePair<string, double>(E.Team.Name, E.Team.Rosters.Max(r => RosterStrength(r)) + 6 * E.Team.TitlesYear));
            return list.OrderByDescending(x => x.Value + G.Rand(-3, 3)).Take(n);
        }

        public static double AwardBonus(gameScript g)
        {
            if (!On || !g) return 0;
            double s = Score(g) * 0.15;
            if (E.Games.TryGetValue(g.myID, out var eg)) s += eg.Scene * 0.1 + Math.Log10(1 + eg.HoursYear) * 0.5;
            return s;
        }

        // ===================================================================== Takt
        public static void RegisterHandlers()
        {
            Decisions.Register("es_license", OnLicense);
            Decisions.Register("es_poach", OnPoach);
        }

        public static void AfterLoad()
        {
            if (S?.X == null) return;
            if (S.X.Es == null) S.X.Es = new EsportState();
            _scoreKey = -1;
        }

        public static void Weekly()
        {
            if (!On) return;
            foreach (var ev in E.Events.Where(e => e.Status == 0 && e.Week <= G.Now).ToList()) RunEvent(ev);
            foreach (var lg in E.Leagues.Where(l => l.Active).ToList()) LeagueWeekly(lg);
            E.Events.RemoveAll(e => e.Status != 0 && G.Now - e.Week > 480);
        }

        public static void Monthly()
        {
            if (!On) return;
            RefreshScores(true);
            foreach (var g in G.AllGames.Where(x => Mine(x) && x.isOnMarket && RawScore(x) >= 3)) Info(g);
            SceneMonthly();
            foreach (var lg in E.Leagues.Where(l => l.Active)) LeagueMonthly(lg);
            if (G.Year >= 1997) Offers();
            TeamMonthly();
            WorldMonthly();
            E.HoursHist.Add((float)E.HoursMonth); if (E.HoursHist.Count > 120) E.HoursHist.RemoveAt(0);
            E.HoursMonth = 0;
            // Freie Spieler kommen und gehen
            if (E.FreeAgents.Count > 0)
            {
                foreach (var p in E.FreeAgents.Where(_ => G.Chance(0.06)).ToList()) E.FreeAgents.Remove(p);
                foreach (var p in E.FreeAgents) { if (p.Age < 24) p.Skill += (p.Potential - p.Skill) * 0.015; p.Salary = SalaryFor(p.Skill); }
            }
        }

        public static void YearStart()
        {
            if (E == null) return;
            if (On)
            {
                foreach (var lg in E.Leagues.Where(l => l.Active).ToList()) LeagueSeasonEnd(lg);
                TeamYearStart();
                foreach (var p in E.FreeAgents) p.Age++;
                E.FreeAgents.RemoveAll(p => p.Age > 32);
            }
            E.IncomeLastYear = E.IncomeYear; E.CostLastYear = E.CostYear; E.IncomeYear = 0; E.CostYear = 0;
            E.HoursLastYear = E.HoursYear; E.HoursYear = 0;
            foreach (var eg in E.Games.Values) eg.HoursYear = 0;
            E.OrgTitlesYear.Clear();
        }

        /// <summary>Nachfrage eigener Spiele: lebendige Szene, Liga, Nachwirkung großer Turniere.</summary>
        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var eg in E.Games.Values)
            {
                var g = G.Game(eg.GameId);
                if (!Mine(g) || !g.isOnMarket) continue;
                double f = 1 + eg.Scene / 100.0 * 0.08;
                if (E.Leagues.Any(l => l.Active && l.GameId == g.myID)) f += 0.02;
                if (eg.BumpUntil >= G.Now) f *= eg.BumpF;
                if (Math.Abs(f - 1) > 0.004) Macro.Mul(g.myID, G.Clamp(f, 1, 1.35), Loc.T("E-Sport", "Esports"));
            }
        }
    }
}
