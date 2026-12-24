using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Seasons und Live-Service für eigene Spiele im Handel und im Katalog. Ab 2010 als Content-Season (DLC-Saisonpass),
    /// ab 2017 mit Battle Pass. Einnahmen hängen an den aktiven Spielern: Bindung sinkt mit dem Alter des Spiels,
    /// Online-Spiele (MMO, Free-to-Play) halten Spieler viel länger. Für reine Einzelspieler-Titel lohnt sich das selten.
    /// </summary>
    public static class Seasons
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;
        public const int DevWeeksDefault = 10, LiveWeeksDefault = 12;
        static readonly int[] Team = { 3, 6, 12, 30, 70, 150 };

        public static bool BattlePass => G.Year >= 2017;
        public static string ModelName => BattlePass ? Loc.T("Battle Pass", "Battle pass") : Loc.T("Content-Season (Saisonpass)", "Content season (season pass)");

        public static IEnumerable<Season> For(int gameId) => S == null ? Enumerable.Empty<Season>() : X.Seasons.Where(s => s.GameId == gameId);
        public static Season Running(int gameId) => For(gameId).FirstOrDefault(s => s.Status <= 1);
        public static int NextNumber(int gameId) => For(gameId).Count(s => s.Status != 3) + 1;

        public static bool IsOwnGame(gameScript g)
        {
            if (!g) return false;
            if (g.developerID == G.PlayerId || g.publisherID == G.PlayerId || g.ownerID == G.PlayerId) return true;
            var d = G.Pub(g.developerID); return d && G.IsMySub(d);
        }

        public static bool CanHaveSeason(gameScript g, out string why)
        {
            why = null;
            if (!Cfg.Seasons.Value) { why = Loc.T("Seasons sind in der Konfiguration deaktiviert.", "Seasons are disabled in config."); return false; }
            if (G.Year < 2010) { why = Loc.T("Seasons und Saisonpässe gibt es erst ab etwa 2010.", "Seasons and season passes only exist from about 2010."); return false; }
            if (!g || g.inDevelopment) { why = Loc.T("Das Spiel ist noch nicht erschienen.", "The game hasn't been released yet."); return false; }
            if (!IsOwnGame(g)) { why = Loc.T("Nur für eigene Spiele und Spiele deiner Töchter.", "Only for your own games and your subsidiaries' games."); return false; }
            if (g.typ_addon || g.typ_addonStandalone || g.typ_bundle || g.typ_bundleAddon || g.typ_goty) { why = Loc.T("Nur für Hauptspiele.", "Only for main games."); return false; }
            if (!g.isOnMarket && !(S.Catalog.TryGetValue(g.myID, out var e) && !e.Withdrawn)) { why = Loc.T("Das Spiel wird nicht mehr verkauft.", "The game is no longer sold."); return false; }
            if (Running(g.myID) != null) { why = Loc.T("Für dieses Spiel läuft bereits eine Season.", "A season is already running for this game."); return false; }
            return true;
        }

        public static double AgeYears(gameScript g)
        {
            if (S.Tracks.TryGetValue(g.myID, out var t) && t.ReleaseWeek >= 0) return Math.Max(0, (G.Now - t.ReleaseWeek) / 48.0);
            return Math.Max(0, g.weeksOnMarket / 48.0);
        }

        public static double TypeFactor(gameScript g) => g.gameTyp == 1 ? 2.2 : g.gameTyp == 2 ? 3.0 : 1.0;

        /// <summary>Geschätzt aktive Spieler eines Spiels.</summary>
        public static double ActivePlayers(gameScript g)
        {
            double age = AgeYears(g);
            double units = Math.Max(0, g.sellsTotal) + Math.Max(0, g.gamePassPlayer) * 0.5;
            double ret = 0.25 * Math.Exp(-age / 1.8) + 0.02;
            double q = G.Clamp((g.reviewTotal - 40) / 50.0, 0.1, 1.2);
            int done = For(g.myID).Count(s => s.Status == 2);
            double loyal = 1 + Math.Min(0.6, done * 0.12);
            return units * ret * q * TypeFactor(g) * loyal;
        }

        public static double WeeklyTeamCost(int size, double share)
        {
            int team = Team[G.Clamp(size, 0, Team.Length - 1)];
            return team * share * Econ.AvgWage(G.YearF) / 48.0 * 1.3;
        }

        public static double SeasonCost(int size) => WeeklyTeamCost(size, 1) * DevWeeksDefault + WeeklyTeamCost(size, 0.4) * LiveWeeksDefault;
        public static double RefCostShare(int size) => G.Clamp(WeeklyTeamCost(size, 1) * DevWeeksDefault / Math.Max(1, Econ.RefBudget(size)), 0.03, 0.4);

        public static double PricePerSeason => (BattlePass ? 12 : 10) * Econ.Cpi();
        /// <summary>Anteil, der nach Store- und Plattformgebühr (rund 30 %) beim Publisher ankommt.</summary>
        public const double NetShare = 0.7;
        public static double Attach(double quality) => (BattlePass ? 0.22 : 0.08) * (0.5 + quality / 100.0);

        public static double ExpectedRevenue(gameScript g, double quality) => ActivePlayers(g) * 1.15 * Attach(quality) * PricePerSeason * NetShare;

        // ------------------------------------------------------------------ Start
        public static string StartOwn(gameScript g)
        {
            if (!CanHaveSeason(g, out string why)) return why;
            var dev = G.Pub(g.developerID);
            if (dev && G.IsMySub(dev))
            {
                var o = new Order { PubId = dev.myID, Kind = 7, BaseGameId = g.myID, Genre = g.maingenre, Theme = g.gameMainTheme, Size = g.gameSize, Target = g.gameZielgruppe };
                Subsidiaries.Reference(o, out double b, out int w, out double m);
                o.Budget = b; o.Weeks = w; o.Marketing = m;
                string err = Subsidiaries.Validate(o);
                if (err != null) return err;
                Subsidiaries.Submit(o);
                return null;
            }
            double cost = WeeklyTeamCost(g.gameSize, 1);
            if (!G.CanSpend(cost * 2)) return Loc.T("Nicht genug Geld für das Season-Team.", "Not enough money for the season team.");
            double q = 50;
            try { q = 48 + G.M.GetStudioLevel(G.M.studioPoints) * 3.5; } catch { }
            q += (Board.Skill(Board.CTO) > 0 ? (Board.Skill(Board.CTO) - 50) * 0.1 : 0) + G.Gauss() * 7;
            X.Seasons.Add(new Season
            {
                Id = X.NextSeasonId++, GameId = g.myID, StudioId = -1, Number = NextNumber(g.myID), StartWeek = G.Now,
                DevWeeks = DevWeeksDefault, LiveWeeks = LiveWeeksDefault, CostWeekly = cost, Quality = G.Clamp(q, 20, 95), Status = 0
            });
            News.Add(Loc.T($"Season {NextNumber(g.myID) - 1} für „{g.GetNameSimple()}“ in Arbeit ({ModelName}).", $"Season {NextNumber(g.myID) - 1} for \"{g.GetNameSimple()}\" in production ({ModelName})."), News.Catalog, G.PlayerId);
            return null;
        }

        /// <summary>Tochterfirma hat eine Season als Auftrag fertiggestellt.</summary>
        public static void LaunchFromOrder(Order o, double quality)
        {
            var g = G.Game(o.BaseGameId); if (!g) return;
            var s = new Season
            {
                Id = X.NextSeasonId++, GameId = g.myID, StudioId = o.PubId, Number = NextNumber(g.myID), StartWeek = G.Now,
                DevWeeks = 0, LiveWeeks = LiveWeeksDefault, CostWeekly = WeeklyTeamCost(g.gameSize, 0.4), Quality = quality, Status = 1, OrderId = o.Id,
                Spent = o.Spent + o.MarketingSpent
            };
            X.Seasons.Add(s);
            News.Add(Loc.T($"Season {s.Number} von „{g.GetNameSimple()}“ ist live.", $"Season {s.Number} of \"{g.GetNameSimple()}\" is live."), News.Catalog, o.PubId, true);
        }

        public static void Cancel(Season s)
        {
            if (s == null || s.Status >= 2) return;
            s.Status = 3;
            if (s.Revenue <= 0) Reputation.Change(-1, Loc.T("Season abgesagt", "Season cancelled"));
        }

        // ------------------------------------------------------------------ Takt
        public static void ContributeDemand()
        {
            if (!Cfg.Seasons.Value) return;
            foreach (var s in X.Seasons.Where(x => x.Status == 1))
                Macro.Mul(s.GameId, 1 + 0.12 * G.Clamp(s.Quality / 80.0, 0.3, 1.2), "Season");
        }

        public static void Weekly()
        {
            if (S == null || !Cfg.Seasons.Value) return;
            foreach (var s in X.Seasons.Where(x => x.Status <= 1).ToList())
            {
                var g = G.Game(s.GameId);
                if (!g) { s.Status = 3; continue; }
                int age = G.Now - s.StartWeek;
                if (s.Status == 0)
                {
                    G.Pay(s.CostWeekly, Book.UpdateProjects, "season.cost"); s.Spent += s.CostWeekly;
                    if (age >= s.DevWeeks)
                    {
                        s.Status = 1; s.StartWeek = G.Now; s.CostWeekly *= 0.4;
                        News.Add(Loc.T($"Season {s.Number} von „{g.GetNameSimple()}“ ist live.", $"Season {s.Number} of \"{g.GetNameSimple()}\" is live."), News.Catalog, G.PlayerId, true);
                    }
                    continue;
                }
                // live
                G.Pay(s.CostWeekly, Book.UpdateProjects, "season.cost"); s.Spent += s.CostWeekly;
                double players = ActivePlayers(g) * 1.15;
                s.Players = players;
                // Einnahmen konzentrieren sich auf die ersten Wochen einer Season
                double w = age < 4 ? 0.13 : age < 8 ? 0.08 : 0.04;
                double gross = players * Attach(s.Quality) * PricePerSeason * w * G.Rand(0.85, 1.15);
                double rev = gross * NetShare;
                if (rev > 0)
                {
                    G.Earn(rev, Book.LiveService, "season.rev");
                    s.Revenue += rev;
                    g.umsatzTotal += (long)gross; g.umsatzInApp += (long)gross;
                }
                if (age >= s.LiveWeeks)
                {
                    s.Status = 2;
                    bool good = s.Revenue > s.Spent;
                    News.Add(Loc.T($"Season {s.Number} von „{g.GetNameSimple()}“ beendet: {G.MoneyShort(s.Revenue)} Einnahmen bei {G.MoneyShort(s.Spent)} Kosten.", $"Season {s.Number} of \"{g.GetNameSimple()}\" ended: {G.MoneyShort(s.Revenue)} revenue at {G.MoneyShort(s.Spent)} cost."), News.Catalog, G.PlayerId, !good);
                    if (s.Quality >= 70) Reputation.Change(1, Loc.T("Gute Season", "Good season"));
                    else if (s.Quality < 40) Reputation.Change(-2, Loc.T("Schwache Season", "Weak season"));
                }
            }
        }
    }
}
