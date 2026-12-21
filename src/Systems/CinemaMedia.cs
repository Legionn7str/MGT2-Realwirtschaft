using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Filmstudio (seit 1.18): eigener Fernsehsender (ab 1985) und Streamingdienst (ab 2010), Spiele zu fremden Blockbustern.</summary>
    public static partial class Cinema
    {
        // ===================================================================== Sender und Streaming
        public const int StreamFrom = 2010;
        // Weltmarkt in Mrd. $ (damalige Preise)
        static readonly double[] TvX = { 1985, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2026 }, TvY = { 3, 7, 14, 27, 46, 62, 70, 64, 52 };
        static readonly double[] StX = { 2010, 2012, 2014, 2016, 2018, 2020, 2022, 2024, 2026 }, StY = { 1.5, 4, 9, 20, 40, 70, 105, 135, 160 };

        static double Interp(double[] x, double[] y, double v)
        {
            if (v <= x[0]) return y[0];
            for (int i = 1; i < x.Length; i++) if (v <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (v - x[i - 1]) / (x[i] - x[i - 1]);
            return y[y.Length - 1];
        }
        /// <summary>Jahresumsatz des Marktes.</summary>
        public static double OutletMarket(int kind)
        {
            double y = G.YearF, b = 1e9 * (kind == 0 ? Interp(TvX, TvY, y) : Interp(StX, StY, y));
            return y > 2026 ? b * Econ.Cpi() / Econ.Cpi(2026) * (kind == 0 ? Math.Pow(0.98, y - 2026) : 1) : b;
        }
        public static double MarketPrice() => 8.5 * Econ.Cpi() / Econ.Cpi(2020);
        static double OwnPoints(Outlet o) => o.Shows.Sum(s => s.Points * Math.Max(0, 1 - (G.Now - s.Week) / 96.0));
        /// <summary>Programmwert pro Jahr: Einkauf, eigene Premieren der letzten zwei Jahre und die Bibliothek.</summary>
        public static double Content(Outlet o)
        {
            double lib = Licensed ? 0 : LibraryIncome() * 2;
            return o.Programme + OwnPoints(o) * 0.75 + lib;
        }
        public static double TargetShare(Outlet o)
        {
            // Streaming ist ein Geschäft für Große: Kleine Dienste verlieren Geld, erst ab einer gewissen Programmtiefe kippt es
            double pw = o.Kind == 0 ? 1 : 1.25, k = Math.Pow(OutletMarket(o.Kind) * (o.Kind == 0 ? 0.55 : 0.235), pw), c = Content(o);
            double mk = 0.72 + 0.4 * (1 - Math.Exp(-o.Marketing / Math.Max(1, c * 0.25 + 1)));
            double cp = Math.Pow(Math.Max(0, c), pw), share = cp / (cp + k) * mk;
            if (o.Kind == 1) share *= Math.Exp(-0.9 * (o.Price - 1)) * (o.Bundle && PassDeals.PassActive ? 1.08 : 1) * (o.Ads ? 1.06 : 1);
            return G.Clamp(share, 0, 0.6);
        }
        static double FixCost(Outlet o) => (o.Kind == 0 ? 5e6 : 30e6) * CpiIdx * Era;
        public static double RevenueYear(Outlet o, double share) => OutletMarket(o.Kind) * share * (o.Kind == 1 ? o.Price : 1) * (o.Ads && o.Kind == 1 ? 1.05 : 1);
        public static double CostYear(Outlet o, double share) => FixCost(o) + o.Programme + o.Marketing + RevenueYear(o, share) * (o.Kind == 0 ? 0.36 : 0.45);

        public static double OutletFound(int kind) => (kind == 0 ? 22e6 : 120e6) * CpiIdx * Era;
        public static string OpenOutlet(int kind, string name)
        {
            if (!Film.HasStudio) return Loc.T("Dafür brauchst du ein eigenes Filmstudio.", "You need your own film studio for this.");
            var o = kind == 0 ? C.Tv : C.Stream;
            if (o.Active) return Loc.T("Gibt es schon.", "Already exists.");
            if (kind == 1 && G.Year < StreamFrom) return Loc.T($"Streamingdienste gibt es ab {StreamFrom}.", $"Streaming services are possible from {StreamFrom}.");
            double c = OutletFound(kind); if (!Film.Afford(c)) return Need(c);
            G.Pay(c, Book.MiscExpense, "film.outlet"); F.YearCost += c; F.Studio.Invested += c;
            var n = new Outlet { Kind = kind, Active = true, Name = string.IsNullOrWhiteSpace(name) ? Film.StudioName + (kind == 0 ? " TV" : "+") : name.Trim(), SinceWeek = G.Now, Programme = (kind == 0 ? 12e6 : 60e6) * CpiIdx * Era, Marketing = (kind == 0 ? 2e6 : 12e6) * CpiIdx * Era };
            if (kind == 0) C.Tv = n; else C.Stream = n;
            News.Add(Loc.T($"{n.Name} geht auf Sendung.", $"{n.Name} goes live."), News.Own, G.PlayerId, true);
            return null;
        }

        public static double OutletValue(Outlet o) => Math.Max(OutletFound(o.Kind) * 0.3, o.Revenue * 12 * (o.Revenue >= o.Cost ? 1.8 : 0.7));
        public static string CloseOutlet(int kind)
        {
            var o = kind == 0 ? C.Tv : C.Stream; if (!o.Active) return Loc.T("Gibt es nicht.", "Doesn't exist.");
            double v = OutletValue(o);
            G.Earn(v, Book.MiscIncome, "film.outlet"); F.YearIncome += v;
            News.Add(Loc.T($"Du verkaufst {o.Name} für {G.MoneyShort(v)}.", $"You sell {o.Name} for {G.MoneyShort(v)}."), News.Own, G.PlayerId, true);
            if (kind == 0) C.Tv = new Outlet { Kind = 0 }; else C.Stream = new Outlet { Kind = 1 };
            return null;
        }

        /// <summary>Welcher eigene Kanal bekommt diesen Film oder diese Serie? Streaming vor Fernsehen.</summary>
        public static Outlet OutletFor(Adaptation a)
        {
            if (!On || !a.Own) return null;
            bool film = a.Format <= 1;
            foreach (var o in new[] { C.Stream, C.Tv }) if (o.Active && (film ? o.OwnFilms : o.OwnSeries)) return o;
            return null;
        }
        public static double OutletReach(Outlet o) => G.Clamp(0.3 + o.Share * 8, 0.3, 1);
        public static void OutletAdd(Outlet o, Adaptation a, double value)
        {
            double q = 0.4 + (a.Quality * 0.4 + a.Audience * 0.6) / 100.0;
            o.Shows.Add(new OutletShow { Title = a.Title + (a.Season > 1 ? " " + a.Season : ""), Points = value * q, Week = G.Now });
        }

        static void OutletsMonthly()
        {
            foreach (var o in new[] { C.Tv, C.Stream })
            {
                if (!o.Active) continue;
                o.Shows.RemoveAll(s => G.Now - s.Week > 96);
                double t = TargetShare(o);
                o.Share += (t - o.Share) * (t > o.Share ? 0.07 : 0.11);
                double rev = RevenueYear(o, o.Share) / 12.0 * G.Rand(0.96, 1.04), cost = CostYear(o, o.Share) / 12.0;
                o.Subs = o.Kind == 1 ? rev / (MarketPrice() * o.Price) : o.Share;
                o.Revenue = rev; o.Cost = cost; o.RevYear += rev; o.CostYear += cost; o.RevTotal += rev; o.CostTotal += cost;
                G.Earn(rev, Book.MiscIncome, o.Kind == 0 ? "film.tv" : "film.stream"); G.Pay(cost, Book.MiscExpense, o.Kind == 0 ? "film.tv" : "film.stream");
                F.YearIncome += rev; F.YearCost += cost;
                o.Hist.Add((float)(o.Kind == 1 ? o.Subs / 1e6 : o.Share * 100)); if (o.Hist.Count > 240) o.Hist.RemoveAt(0);
            }
        }

        // ===================================================================== Spiele zu fremden Filmen
        public static double LicBase(MovieLic l) => Math.Max(0.12e6 * CpiIdx, l.Budget * 0.035);
        static bool GoodForGame(int genre) => genre <= 4 || genre == 8 || genre == 11 || genre == 13;

        static void LicsMonthly()
        {
            C.Lics.RemoveAll(l => l.Status == 2 && G.Now > l.FilmWeek || l.Status == 0 && l.FilmWeek - G.Now < 20 || l.Status == 3 && G.Now - l.FilmWeek > 400);
            if (C.Lics.Count(l => l.Status == 0) < 5)
            {
                var c = F.Upcoming.Where(u => !u.GameAdapt && GoodForGame(u.Genre) && u.ReleaseWeek - G.Now >= 44 && !C.Lics.Any(l => l.Title == u.Title) && u.Budget >= 12e6 * CpiIdx * Era).OrderByDescending(u => u.Budget * G.Rand(0.6, 1.4)).FirstOrDefault();
                if (c != null) C.Lics.Add(new MovieLic { Id = C.LicNext++, Title = c.Title, Studio = c.Studio, Genre = c.Genre, FilmWeek = c.ReleaseWeek, CloseWeek = G.Now + 8, Budget = c.Budget, Royalty = c.Budget > 80e6 * CpiIdx * Era ? 0.12 : 0.08 });
            }
            // Beteiligung am Spielumsatz, sobald die Garantie eingespielt ist
            foreach (var l in C.Lics.Where(l => l.Status == 1 && l.GameId >= 0))
            {
                var g = G.Game(l.GameId); if (!g || g.inDevelopment) continue;
                long u = g.umsatzTotal; double due = Math.Max(0, u - l.LastRev) * l.Royalty; l.LastRev = u;
                l.Recouped += due;
                double pay = Math.Min(due, Math.Max(0, l.Recouped - l.Guarantee));
                if (pay > 0) { G.PayGame(pay, 7, "film.gamelic"); l.Paid += pay; C.LicPaidTotal += pay; }
            }
        }

        /// <summary>Gebot auf eine Lizenz: 0 Grundpreis, 1 gut, 2 aggressiv. Entscheidung am Ende der Ausschreibung.</summary>
        public static double BidAmount(MovieLic l, int level) => Math.Round(LicBase(l) * (level == 0 ? 1 : level == 1 ? 1.5 : 2.3) / 1e3) * 1e3;
        public static double BidChance(MovieLic l, double bid) => G.Clamp((bid / LicBase(l) - 0.55) / 1.9 + 0.1, 0.05, 0.95);
        public static string BidLic(MovieLic l, int level)
        {
            if (l == null || l.Status != 0) return Loc.T("Die Ausschreibung ist vorbei.", "The tender is over.");
            double b = BidAmount(l, level); if (!Film.Afford(b)) return Need(b);
            l.Bid = b;
            return null;
        }

        static void LicsWeekly()
        {
            foreach (var l in C.Lics.Where(l => l.Status == 0 && G.Now >= l.CloseWeek).ToList())
            {
                if (l.Bid > 0 && Film.Afford(l.Bid) && G.Chance(BidChance(l, l.Bid)))
                {
                    l.Status = 1; l.Guarantee = l.Bid; l.Paid = l.Bid; C.LicPaidTotal += l.Bid;
                    G.PayGame(l.Bid, 7, "film.gamelic");
                    News.Add(Loc.T($"Zuschlag: Du machst das Spiel zu „{l.Title}“ ({l.Studio}). Der Film startet {G.MonthYear(l.FilmWeek)} – der Termin steht fest.", $"Awarded: you make the game of \"{l.Title}\" ({l.Studio}). The film opens {G.MonthYear(l.FilmWeek)} – the date is fixed."), News.Own, G.PlayerId, true);
                }
                else if (l.Bid > 0) { l.Status = 2; News.Add(Loc.T($"Die Spielelizenz zu „{l.Title}“ geht an einen Konkurrenten.", $"The game licence for \"{l.Title}\" goes to a rival."), News.Own, G.PlayerId, true); }
                else l.Status = 2;
            }
            foreach (var l in C.Lics.Where(l => l.Status == 1).ToList())
            {
                var film = F.Upcoming.FirstOrDefault(u => u.Title == l.Title); if (film != null) l.FilmWeek = film.ReleaseWeek;
                var g = l.GameId >= 0 ? G.Game(l.GameId) : null;
                if (g && !g.inDevelopment && l.GameWeek < 0) l.GameWeek = State.S.Tracks.TryGetValue(g.myID, out var tr) && tr.ReleaseWeek >= 0 ? tr.ReleaseWeek : G.Now;
                if (!l.FilmDone)
                {
                    var c = F.Charts.FirstOrDefault(x => x.Title == l.Title && x.ReleaseWeek >= l.FilmWeek - 4);
                    if (c != null) { l.FilmDone = true; l.FilmWeek = c.ReleaseWeek; l.Gross = c.Opening; }
                    else if (G.Now > l.FilmWeek + 8) { l.FilmDone = true; l.Gross = l.Budget * 0.8; }
                }
                if (l.FilmDone && l.GameWeek >= 0 && !l.GameDone)
                {
                    l.GameDone = true;
                    int off = l.GameWeek - l.FilmWeek;
                    var c = F.Charts.FirstOrDefault(x => x.Title == l.Title);
                    double hit = c != null ? G.Clamp((c.Opening / Math.Max(1, c.Legs) + c.Total) / 2 / Math.Max(1, l.Budget) / 3.0, 0, 1.6) : 0.4;
                    double near = off >= -8 && off <= 10 ? 1 : off > 10 ? Math.Max(0, 1 - (off - 10) / 30.0) : Math.Max(0.2, 1 + (off + 8) / 40.0);
                    l.Boost = 1 + (0.12 + hit * 0.42) * near; l.BoostUntil = G.Now + 18;
                    int rev = g ? g.reviewTotal : 50;
                    l.Result = near >= 0.9 ? Loc.T("pünktlich zum Film", "on time with the film") : off > 0 ? Loc.T("zu spät", "too late") : Loc.T("lange vor dem Film", "long before the film");
                    News.Add(Loc.T($"Spiel zu „{l.Title}“: {l.Result}, etwa +{(l.Boost - 1) * 100:0} % Verkäufe für vier Monate.", $"Game of \"{l.Title}\": {l.Result}, about +{(l.Boost - 1) * 100:0}% sales for four months."), News.Own, G.PlayerId, true);
                    if (g && rev < 45 && near >= 0.6)
                    {
                        l.Boost *= 0.75; Reputation.Change(-2, g.GetNameSimple());
                        News.Add(Loc.T($"Ein Filmspiel wie „E.T.“: „{g.GetNameSimple()}“ enttäuscht die Fans des Films, viele Händler schicken Kopien zurück.", $"A film game like \"E.T.\": \"{g.GetNameSimple()}\" disappoints the film's fans, many retailers return copies."), News.Own, G.PlayerId, true);
                    }
                    else if (g && rev >= 85) { Reputation.Change(2, g.GetNameSimple()); News.Add(Loc.T($"Ein Filmspiel wie „GoldenEye“: „{g.GetNameSimple()}“ gilt als besser als der Film.", $"A film game like \"GoldenEye\": \"{g.GetNameSimple()}\" is called better than the film."), News.Own, G.PlayerId, true); }
                }
                if (G.Now > l.FilmWeek + 120 && (l.GameId < 0 || !g || l.GameDone && G.Now > l.BoostUntil && !g.isOnMarket)) { l.Status = 3; if (l.GameId < 0) l.Result = Loc.T("Lizenz ungenutzt verfallen", "licence lapsed unused"); }
            }
        }

        public static string AttachLic(MovieLic l, gameScript g)
        {
            if (l == null || l.Status != 1 || !g || !g.inDevelopment) return Loc.T("Wähle ein eigenes Spiel in Entwicklung.", "Pick an own game in development.");
            if (l.GameId >= 0) return Loc.T("Zu dieser Lizenz gibt es schon ein Spiel.", "This licence already has a game.");
            string tie = FilmTie(g); if (tie != null) return tie;
            var film = Adaptations.TieInOf(g); if (film != null) return Loc.T($"Das ist schon das Spiel zu „{film.Title}“.", $"That is already the game for \"{film.Title}\".");
            l.GameId = g.myID; l.LastRev = g.umsatzTotal;
            try { g.AddHype(18); if (g.hype > 100) g.hype = 100; } catch { }
            return null;
        }

        static void LicDemand()
        {
            foreach (var l in C.Lics.Where(l => l.Status == 1 && l.GameId >= 0))
            {
                if (l.GameDone && l.BoostUntil >= G.Now) Macro.Mul(l.GameId, l.Boost, Loc.T("Film ", "Film ") + l.Title);
                else if (!l.FilmDone && l.GameWeek >= 0) Macro.Mul(l.GameId, 1.08, Loc.T("Lizenz ", "Licence ") + l.Title);
            }
        }
    }
}
