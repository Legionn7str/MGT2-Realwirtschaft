using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Streamer und Let's Plays (seit 1.5, ab Mitte 2011 mit dem Start von Twitch). Seit 1.6 echte Creator aus Deutschland und
    /// aller Welt (RealStreamers) – sie tauchen in ihrem Startjahr auf und folgen grob ihrer echten Reichweite – plus fiktiver
    /// Nachwuchs. Jede Woche suchen sie sich Spiele aus. Zuschauerstunden bringen Verkäufe, Hype und Fans – Story-Spiele leiden
    /// teils unter Spoilern, Multiplayer-, Horror- und Survival-Spiele profitieren besonders. Du kannst Keys verteilen,
    /// Streams sponsern oder ein Creator-Programm starten.
    /// </summary>
    public static class Streamers
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.Streamers.Value && S != null && S.X != null && S.X.Ind != null && G.YearF >= (Always ? 2010 : 2011.4);
        /// <summary>Seit 1.12.2: Szene ab 2010, echte Creator kommen bis 2025 nach und nach dazu (ab ihrem Startjahr), niemand hört auf.</summary>
        public static bool Always => Cfg.StreamersAlways.Value;
        public static int FromYear => Always ? 2010 : 2011;
        public static bool RealOn => Cfg.RealCreators.Value;
        public static bool IsReal(Streamer s) => s != null && !string.IsNullOrEmpty(s.Key);

        static readonly Dictionary<string, string[]> Countries = new Dictionary<string, string[]>
        {
            { "DE", new[] { "Deutschland", "Germany" } }, { "AT", new[] { "Österreich", "Austria" } }, { "CH", new[] { "Schweiz", "Switzerland" } },
            { "US", new[] { "USA", "USA" } }, { "CA", new[] { "Kanada", "Canada" } }, { "GB", new[] { "Großbritannien", "United Kingdom" } },
            { "IE", new[] { "Irland", "Ireland" } }, { "SE", new[] { "Schweden", "Sweden" } }, { "ES", new[] { "Spanien", "Spain" } },
            { "FR", new[] { "Frankreich", "France" } }, { "PL", new[] { "Polen", "Poland" } }, { "BR", new[] { "Brasilien", "Brazil" } },
            { "AR", new[] { "Argentinien", "Argentina" } }, { "MX", new[] { "Mexiko", "Mexico" } }, { "SV", new[] { "El Salvador", "El Salvador" } },
            { "KR", new[] { "Südkorea", "South Korea" } }, { "JP", new[] { "Japan", "Japan" } }, { "AU", new[] { "Australien", "Australia" } },
            { "TR", new[] { "Türkei", "Turkey" } }, { "NL", new[] { "Niederlande", "Netherlands" } }, { "NZ", new[] { "Neuseeland", "New Zealand" } },
            { "IT", new[] { "Italien", "Italy" } }, { "CL", new[] { "Chile", "Chile" } },
        };
        public static string CountryName(string c) => string.IsNullOrEmpty(c) ? "–" : Countries.TryGetValue(c, out var n) ? (Loc.De ? n[0] : n[1]) : c;
        public static string CountryOf(Streamer s) => !string.IsNullOrEmpty(s.Country) ? s.Country : s.German ? "DE" : "";

        public static string StyleName(int s)
        {
            switch (s)
            {
                case 0: return Loc.T("Variety", "Variety");
                case 1: return Loc.T("Competitive", "Competitive");
                case 2: return Loc.T("Horror & Survival", "Horror & survival");
                case 3: return Loc.T("Story & Let's Play", "Story & let's play");
                case 4: return Loc.T("Gemütlich & Simulation", "Cozy & simulation");
                case 5: return Loc.T("Retro & Speedrun", "Retro & speedrun");
                default: return Loc.T("Strategie", "Strategy");
            }
        }

        static readonly string[] NamesEn = { "PixelPaula", "GrumpyGarrett", "NoScopeNina", "CaptainCozy", "LootLlama", "SpeedySam", "ThatOneTactician", "MidnightMara", "Bonfire Bert", "ComboQueen", "RetroRiley", "QuietStorm", "FrostByteFox", "Professor Puzzle", "TankTheTrucker", "SilentSiren", "Dungeon Dad", "HypeTrainHannah", "Lagless Leo", "ArchiveAlex", "Meteor Mia", "CritCrit", "OldSaveOscar", "SnackBreakSally", "Victory Vince", "BuildBuddy", "SpookyScout", "Nightshift Nate", "Galaxy Gwen", "Turbo Tom" };
        static readonly string[] NamesDe = { "Kartoffelkaiser", "ZockerZoe", "PixelPeter", "Frau Feierabend", "LetsPlayLars", "Bergziege", "Mausklick Marie", "Onkel Ork", "Sofa-Strategin", "Kurzschluss Karl", "GamerGretel", "Wolkenkratzer", "Lebkuchenlord", "Nachteule Nele", "Konsolen-Kurt" };

        // ===================================================================== Szene
        static double GrowthPerYear(double y)
        {
            if (y < 2000) return 0.08;      // nur mit „Streamer immer da“: vor dem Internet wächst wenig
            if (y < 2011) return 0.15;
            if (y < 2014) return 0.55;
            if (y < 2016) return 0.35;
            if (y < 2020) return 0.18;
            if (y < 2021.5) return 0.35;
            return 0.04;
        }

        static void EnsureScene()
        {
            if (I.Streamers.Count == 0)
            {
                int n = RealOn ? 8 : 24;
                for (int i = 0; i < n; i++) I.Streamers.Add(NewStreamer(!RealOn && i < 6));
            }
            if (Always) foreach (var s in I.Streamers) s.Retired = false;     // wer früher aufgehört hat, ist wieder da
            SpawnReal();
        }

        /// <summary>Echte Creator erscheinen in ihrem Startjahr (Monat je Name fest verteilt), wer vor 2010 anfing, ist ab Beginn da.</summary>
        static void SpawnReal()
        {
            if (!RealOn) return;
            foreach (var e in RealStreamers.All)
            {
                if (G.Year < e.Debut) continue;
                if (G.Year == e.Debut && G.Month < 1 + (Hash(e.Name) % 12)) continue;
                if (I.Streamers.Any(x => x.Key == e.Name)) continue;
                var st = new Streamer
                {
                    Id = I.NextStreamerId++, Name = e.Name, Key = e.Name, Country = e.Country, Platform = e.Platform, German = e.German,
                    Style = e.Style, StartYear = e.Debut, Followers = Math.Max(500, RealStreamers.FollowersAt(e, G.YearF, Always)), Mood = G.Rand(40, 60),
                };
                st.AvgViewers = st.Followers * RealStreamers.ViewerRatio(e);
                I.Streamers.Add(st);
                if (G.Year > 2011 && e.Peak >= 3e6 && G.Year == e.Debut)
                    News.Add(Loc.T($"Neu in der Szene: {e.Name} ({CountryName(e.Country)}) startet mit Gaming-Videos auf {e.Platform}.", $"New on the scene: {e.Name} ({CountryName(e.Country)}) starts gaming content on {e.Platform}."), News.Market);
            }
        }

        static int Hash(string n) { int h = 7; foreach (char ch in n) h = (h * 31 + ch) & 0x7fffffff; return h; }

        static Streamer NewStreamer(bool big)
        {
            bool de = G.Chance(0.3);
            var pool = de ? NamesDe : NamesEn;
            string name = pool[UnityEngine.Random.Range(0, pool.Length)];
            for (int t = 0; t < 20 && I.Streamers.Any(x => x.Name == name); t++) name = pool[UnityEngine.Random.Range(0, pool.Length)] + (t > 8 ? "_" + UnityEngine.Random.Range(2, 99) : "");
            double scale = G.Lerp(0.15, 1.0, (G.YearF - 2011) / 12.0) * (G.YearF < 2011 ? RealStreamers.InternetEra(G.YearF) : 1);
            double f = big ? G.Rand(200000, 1500000) : Math.Pow(10, G.Rand(3.5, 5.6));
            var s = new Streamer
            {
                Id = I.NextStreamerId++, Name = name, German = de, Style = UnityEngine.Random.Range(0, 7), StartYear = G.Year,
                Followers = f * scale * (de ? 0.5 : 1), Mood = G.Rand(35, 65),
            };
            s.AvgViewers = s.Followers * G.Rand(0.006, 0.02);
            return s;
        }

        static double Fit(Streamer s, gameScript g)
        {
            int m = g.maingenre, sub = g.subgenre;
            bool Has(params int[] a) => Array.IndexOf(a, m) >= 0 || Array.IndexOf(a, sub) >= 0;
            switch (s.Style)
            {
                case 0: return 1.0;
                case 1: return Has(14, 16, 19, 20, 10, 8, 17) || g.gameTyp > 0 ? 1.8 : 0.4;
                case 2: return Has(18, 20) ? 1.9 : Has(5, 2, 14, 16) ? 0.8 : 0.4;
                case 3: return Has(2, 3, 12, 15, 5) ? 1.7 : 0.6;
                case 4: return Has(7, 9, 11, 1, 6) ? 1.8 : 0.5;
                case 5: return Has(6, 0, 5) || g.retro ? 1.7 : 0.5;
                default: return Has(4, 13, 9) ? 1.9 : 0.4;
            }
        }

        static bool Mine(gameScript g) => g && (g.developerID == G.PlayerId || g.publisherID == G.PlayerId);
        public static IEnumerable<StreamPromo> ActivePromos(int gameId = -1) => I.Promos.Where(p => p.Active && (gameId < 0 || p.GameId == gameId || p.Kind == 2));

        static double Attraction(Streamer s, gameScript g)
        {
            double novelty = g.weeksOnMarket <= 2 ? 2.2 : g.weeksOnMarket <= 8 ? 1.5 : g.weeksOnMarket <= 26 ? 1.0 : 0.5;
            if (g.gameTyp > 0 && g.weeksOnMarket > 26) novelty = 0.9;      // Live-Service-Spiele bleiben interessant
            double q = Math.Max(0.1, (g.reviewTotal - 30) / 50.0);
            if (g.reviewTotal < 35 && s.Style == 0) q = 0.6;               // „Trash-Stream“
            double pop = 0.5 + g.hype / 100.0 + Math.Log10(1 + Math.Max(0, g.sellsPerWeek != null && g.sellsPerWeek.Length > 0 ? g.sellsPerWeek[0] : 0)) / 5.0;
            double a = Fit(s, g) * novelty * q * pop;
            if (g.gameTyp == 2) a *= F2p.CreatorAttraction(g);                // Creator-Codes (seit 1.16)
            if (s.Style == 1 && Esports.On) a *= 1 + Esports.Score(g) / 120.0;      // Competitive-Streamer lieben E-Sport-Titel
            if (Mine(g))
            {
                foreach (var p in ActivePromos(g.myID))
                {
                    if (p.Kind == 0) a *= 1.6;
                    else if (p.Kind == 2) a *= 1.25;
                }
                a *= 0.8 + s.Mood / 125.0;
            }
            return a * G.Rand(0.6, 1.4);
        }

        // ===================================================================== Woche
        public static void Weekly()
        {
            if (!On) return;
            EnsureScene();
            var cands = G.AllGames.Where(g => g.isOnMarket && !g.inDevelopment && g.reviewTotal > 0 && !g.arcade && !g.typ_bundle && !g.typ_budget && (g.weeksOnMarket <= 40 || g.gameTyp > 0)).ToList();
            foreach (var st in I.Streams.Values) { st.HoursWeek = 0; st.Streamers = 0; }
            if (cands.Count == 0) return;
            // Gesponserte Streams zuerst
            var sponsored = new Dictionary<int, int>();
            foreach (var p in I.Promos.Where(x => x.Active && x.Kind == 1 && x.StartWeek == G.Now)) sponsored[p.StreamerId] = p.GameId;
            foreach (var s in I.Streamers.Where(x => !x.Retired))
            {
                gameScript pick = null;
                if (sponsored.TryGetValue(s.Id, out int gid)) pick = G.Game(gid);
                if (!pick)
                {
                    var cur = G.Game(s.CurrentGame);
                    bool keep = cur && cur.isOnMarket && G.Chance(0.45 * Fit(s, cur) / 1.8);
                    if (keep) pick = cur;
                    else
                    {
                        double best = -1;
                        // Stichprobe statt aller Spiele
                        for (int t = 0; t < 14; t++)
                        {
                            var g = cands[UnityEngine.Random.Range(0, cands.Count)];
                            double a = Attraction(s, g);
                            if (a > best) { best = a; pick = g; }
                        }
                        foreach (var g in cands.Where(x => Mine(x) && ActivePromos(x.myID).Any()))
                        {
                            double a = Attraction(s, g);
                            if (a > best) { best = a; pick = g; }
                        }
                    }
                }
                if (!pick) continue;
                if (s.CurrentGame != pick.myID) { s.CurrentGame = pick.myID; s.CurrentSince = G.Now; }
                double hours = s.AvgViewers * G.Rand(12, 24);
                if (!I.Streams.TryGetValue(pick.myID, out var stat)) { stat = new StreamStat { GameId = pick.myID }; I.Streams[pick.myID] = stat; }
                stat.HoursWeek += hours; stat.HoursTotal += hours; stat.Streamers++;
                if (s.AvgViewers > stat.PeakViewers) { stat.PeakViewers = s.AvgViewers; stat.Top = s.Name; }
            }
            // Wirkung auf Hype und Fans eigener Spiele
            foreach (var st in I.Streams.Values)
            {
                if (st.HoursWeek <= 0) continue;
                var g = G.Game(st.GameId);
                if (!g) continue;
                double h = Math.Log10(1 + st.HoursWeek / 20000.0);
                g.AddHype((float)Math.Min(4, h * 0.8));
                if (g.hype > 100) g.hype = 100;
                if (Mine(g))
                {
                    int fans = (int)Math.Min(20000, st.HoursWeek / 3000.0);
                    if (fans > 0) { try { G.M.AddFans(fans, g.maingenre); } catch { } }
                }
                st.Hist.Add((float)st.HoursWeek); if (st.Hist.Count > 52) st.Hist.RemoveAt(0);
            }
            // Viraler Moment: ein kleines eigenes Spiel bei einem großen Streamer
            foreach (var st in I.Streams.Values.Where(x => x.HoursWeek > 0).ToList())
            {
                var g = G.Game(st.GameId);
                if (!Mine(g) || g.gameSize > 1 || st.PeakViewers < 20000 || !G.Chance(0.04)) continue;
                string key = "viral" + g.myID;
                if (Outsource.O != null && Outsource.O.EventsShown.Contains(key)) continue;
                Outsource.O?.EventsShown.Add(key);
                st.HoursWeek *= 3;
                g.AddHype(20); if (g.hype > 100) g.hype = 100;
                News.Add(Loc.T($"Viral! {st.Top} spielt „{g.GetNameSimple()}“ – Clips gehen durch alle Netzwerke.", $"Viral! {st.Top} plays \"{g.GetNameSimple()}\" – clips spread across every network."), News.Own, G.PlayerId, true);
            }
            // Promotionen ablaufen lassen
            foreach (var p in I.Promos.Where(x => x.Active && x.EndWeek < G.Now)) p.Active = false;
            WeeklyProgram();
        }

        /// <summary>Für den Nachfrage-Aufbau: Zuschauerstunden → Verkäufe eigener Spiele.</summary>
        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var st in I.Streams.Values)
            {
                if (st.HoursWeek <= 0) continue;
                var g = G.Game(st.GameId);
                if (!Mine(g) || !g.isOnMarket) continue;
                double h = Math.Log10(1 + st.HoursWeek / 50000.0);
                double f = 1 + 0.07 * h;
                bool story = Array.IndexOf(new[] { 2, 12, 15 }, g.maingenre) >= 0;
                bool social = Array.IndexOf(new[] { 18, 19, 20, 14, 10 }, g.maingenre) >= 0 || g.gameTyp > 0;
                if (story) f = 1 + 0.03 * h - (h > 1 ? 0.02 : 0);                 // Spoiler: viele schauen statt zu kaufen
                else if (social) f = 1 + 0.1 * h;
                if (Math.Abs(f - 1) > 0.004) Macro.Mul(g.myID, G.Clamp(f, 0.95, 1.4), Loc.T("Streamer", "Streamers"));
            }
        }

        // ===================================================================== Aktionen des Spielers
        static double RatePerViewerHour() => G.Lerp(0.008, 0.035, (G.YearF - 2011) / 14.0) * Econ.Cpi() / Econ.Cpi(G.Clamp(G.YearF, 2011, 2025));
        public static double KeyCost(gameScript g) => (3000 + 4000 * g.gameSize) * Econ.Cpi() / Econ.Cpi(2015) * (1 - Departments.StreamerDiscount());
        public static double SponsorCost(Streamer s) => Math.Max(500 * Econ.Cpi() / Econ.Cpi(2015), s.AvgViewers * 4 * RatePerViewerHour() * 8) * (1 - Departments.StreamerDiscount());
        public static double ProgramCostMonthly() => 25000 * Econ.Cpi() / Econ.Cpi(2015) * (1 + G.Clamp((G.YearF - 2016) / 6.0, 0, 2));

        public static string SendKeys(gameScript g)
        {
            if (!On) return Loc.T($"Streamer gibt es erst ab {FromYear}.", $"Streamers only exist from {FromYear}.");
            if (!g || !Mine(g)) return Loc.T("Kein eigenes Spiel.", "Not your game.");
            if (I.Promos.Any(p => p.Active && p.Kind == 0 && p.GameId == g.myID)) return Loc.T("Für dieses Spiel sind schon Keys unterwegs.", "Keys for this game are already out.");
            double c = KeyCost(g);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(c, 12, "stream.keys");
            Spend(c);
            I.Promos.Add(new StreamPromo { Id = I.NextPromoId++, Kind = 0, GameId = g.myID, StartWeek = G.Now, EndWeek = G.Now + 6, Cost = c });
            if (g.inDevelopment) { g.AddHype(3); }
            return null;
        }

        public static string Sponsor(Streamer s, gameScript g)
        {
            if (!On) return Loc.T($"Streamer gibt es erst ab {FromYear}.", $"Streamers only exist from {FromYear}.");
            if (s == null || s.Retired) return Loc.T("Kein Streamer gewählt.", "No streamer selected.");
            if (!g || !Mine(g) || !g.isOnMarket) return Loc.T("Nur eigene Spiele im Handel.", "Only your games on the market.");
            if (I.Promos.Any(p => p.Active && p.Kind == 1 && p.StreamerId == s.Id)) return Loc.T("Dieser Streamer ist schon gebucht.", "This streamer is already booked.");
            double c = SponsorCost(s);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(c, 12, "stream.sponsor");
            Spend(c);
            I.Promos.Add(new StreamPromo { Id = I.NextPromoId++, Kind = 1, GameId = g.myID, StreamerId = s.Id, StartWeek = G.Now + 1, EndWeek = G.Now + 1, Cost = c });
            s.Sponsored++;
            s.Mood = G.Clamp(s.Mood + 4, 0, 100);
            // Offenlegungs-Ärger
            if (G.Chance(0.03))
            {
                Reputation.Change(-1, Loc.T("Schleichwerbung", "Undisclosed sponsorship"));
                News.Add(Loc.T($"Kritik an deiner Firma: Bei der bezahlten Aktion zu „{g.GetNameSimple()}“ fehlte in deinen Unterlagen der Werbehinweis.", $"Criticism of your company: the paid campaign for \"{g.GetNameSimple()}\" lacked an ad disclosure in your briefing."), News.Own, G.PlayerId, true);
            }
            return null;
        }

        public static bool ProgramActive => S?.X?.Ind != null && I.Promos.Any(p => p.Active && p.Kind == 2);

        public static string ToggleProgram()
        {
            if (!On) return Loc.T($"Streamer gibt es erst ab {FromYear}.", $"Streamers only exist from {FromYear}.");
            var p = I.Promos.FirstOrDefault(x => x.Active && x.Kind == 2);
            if (p != null) { p.Active = false; return null; }
            I.Promos.Add(new StreamPromo { Id = I.NextPromoId++, Kind = 2, StartWeek = G.Now, EndWeek = int.MaxValue / 2, Cost = ProgramCostMonthly() });
            return null;
        }

        static void WeeklyProgram()
        {
            var p = I.Promos.FirstOrDefault(x => x.Active && x.Kind == 2);
            if (p == null || G.Week != 1) return;
            double c = ProgramCostMonthly();
            if (!G.CanPay(c)) { p.Active = false; return; }
            G.PayGame(c, 12, "stream.program");
            Spend(c); p.Cost += c;
            foreach (var s in I.Streamers.Where(x => !x.Retired)) s.Mood = G.Clamp(s.Mood + 0.5, 0, 100);
        }

        static void Spend(double c) { I.StreamSpendYear += c; I.StreamSpendTotal += c; }

        // ===================================================================== Monat / Jahr
        public static void Monthly()
        {
            if (!On) return;
            EnsureScene();
            double g = Math.Pow(1 + GrowthPerYear(G.YearF), 1 / 12.0) - 1;
            foreach (var s in I.Streamers.Where(x => !x.Retired))
            {
                var cur = G.Game(s.CurrentGame);
                var e = IsReal(s) ? RealStreamers.Find(s.Key) : null;
                if (e != null)
                {
                    // Echte Creator folgen grob ihrer echten Reichweite, gute Spiele geben etwas Rückenwind.
                    double target = RealStreamers.FollowersAt(e, G.YearF, Always) * (1 + G.Gauss() * 0.02) * (cur && cur.reviewTotal >= 80 ? 1.01 : 1);
                    s.Followers = Math.Max(500, s.Followers + (target - s.Followers) * 0.3);
                    double lo = e.YouTube ? 0.001 : 0.004, hi = e.YouTube ? 0.004 : 0.02;
                    s.AvgViewers = Math.Max(5, s.Followers * G.Clamp(s.AvgViewers / Math.Max(1, s.Followers) + G.Gauss() * 0.0003, lo, hi));
                }
                else
                {
                    double f = g + G.Gauss() * 0.03;
                    if (cur && cur.reviewTotal >= 80) f += 0.01;
                    if (G.YearF >= 2021 && G.Year - s.StartYear < 4) f += 0.02;      // Nachwuchs wächst schneller
                    s.Followers = Math.Max(500, s.Followers * (1 + f));
                    s.AvgViewers = Math.Max(5, s.Followers * G.Clamp(s.AvgViewers / Math.Max(1, s.Followers) + G.Gauss() * 0.0005, 0.004, 0.03));
                    if (!Always && G.Chance(0.004)) { s.Retired = true; News.Add(Loc.T($"{s.Name} hört mit dem Streamen auf.", $"{s.Name} quits streaming."), News.Market); }
                }
                s.Mood += (50 - s.Mood) * 0.03;
            }
            SpawnReal();
            // Fiktiver Nachwuchs: ohne echte Creator wie bisher die ganze Szene, sonst ein wachsender Rest neuer Gesichter.
            int fict = I.Streamers.Count(x => !x.Retired && !IsReal(x));
            double since = Math.Max(0, G.YearF - 2011);
            int target2 = RealOn ? 8 + (int)(since * 0.8) : 24 + (int)(since * 1.5);
            if (fict < target2 && G.Chance(0.5)) I.Streamers.Add(NewStreamer(G.Chance(0.05)));
            foreach (var id in I.Streams.Keys.ToList()) { var gg = G.Game(id); if (!gg || (!gg.isOnMarket && I.Streams[id].HoursWeek <= 0)) I.Streams.Remove(id); }
        }

        public static void YearStart()
        {
            if (S?.X?.Ind == null) return;
            I.StreamSpendYear = 0;
            I.Promos.RemoveAll(p => !p.Active && G.Now - p.EndWeek > 96);
            I.StreamersYear = G.Year;
        }

        public static IEnumerable<Streamer> TopCreators(int n) => S?.X?.Ind == null ? Enumerable.Empty<Streamer>() : I.Streamers.Where(s => !s.Retired).OrderByDescending(s => s.Followers * G.Rand(0.8, 1.2)).Take(n);
        public static IEnumerable<Streamer> Ranked => S?.X?.Ind == null ? Enumerable.Empty<Streamer>() : I.Streamers.Where(s => !s.Retired).OrderByDescending(s => s.AvgViewers);
        public static Streamer ById(int id) => I.Streamers.FirstOrDefault(s => s.Id == id);
        public static double HoursOf(int gameId) => S?.X?.Ind != null && I.Streams.TryGetValue(gameId, out var st) ? st.HoursWeek : 0;
    }
}
