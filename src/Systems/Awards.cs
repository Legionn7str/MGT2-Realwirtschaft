using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Preisverleihung im Dezember statt der Mad Games Awards (seit 1.5): bis 1982 Arkie Awards, 1983–2002 Golden Joystick
    /// Awards, 2003–2013 Spike Video Game Awards, ab 2014 The Game Awards – mit den Kategorien ihrer Zeit (Game of the Year,
    /// Best Game Direction, Best Narrative, Best Art Direction, Best Score and Music, Best Audio Design, Best Performance,
    /// Games for Impact, Best Ongoing Game, Best Community Support, Best Independent Game, Best Debut Indie Game, Best Mobile
    /// Game, Innovation in Accessibility, Genre-Preise, Best Multiplayer, Best Adaptation, Most Anticipated Game, Best Esports
    /// Game, Content Creator of the Year, Players' Voice). Die Zähler und Erfolge des Spiels laufen weiter.
    /// </summary>
    public static class Awards
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.Awards.Value && S != null && S.X != null && S.X.Ind != null && G.M && !G.M.multiplayer;

        public static string ShowName(int y)
        {
            if (y >= 2014) return "The Game Awards";
            if (y >= 2003) return "Spike Video Game Awards";
            if (y >= 1983) return "Golden Joystick Awards";
            return "Arkie Awards";
        }

        class Cat
        {
            public string Key, De, En; public int From, To = 9999; public int Noms = 5;
            public Func<gameScript, double> Score;      // null = nicht wählbar
            public bool Ongoing, Upcoming;              // Spiele im Handel bzw. angekündigte Spiele
            public Cat(string key, string de, string en, int from, Func<gameScript, double> score) { Key = key; De = de; En = en; From = from; Score = score; }
            public string Name => Loc.De ? De : En;
        }

        static readonly int[] ActionG = { 5, 14, 16, 6 }, StoryG = { 2, 3, 12, 15 }, StratG = { 4, 7, 9, 11, 13 }, SportG = { 8, 17 }, MultiG = { 19, 20, 14, 8, 17, 10 }, EsportG = { 19, 14, 10, 20, 13, 8 };
        static bool In(int[] a, int g) => Array.IndexOf(a, g) >= 0;
        static bool Genre(gameScript g, int[] a) => In(a, g.maingenre) || In(a, g.subgenre);
        static double Sales(gameScript g) => Math.Log10(1 + Math.Max(0, g.sellsTotal));
        static bool Mocap(gameScript g) { try { return g.motionCaptureStudio != null && g.motionCaptureStudio.Any(b => b); } catch { return false; } }

        static Cat[] Cats()
        {
            return new[]
            {
                new Cat("goty", "Spiel des Jahres", "Game of the Year", 1976, g => g.reviewTotal * 1.0 + g.hype * 0.08 + Sales(g) * 1.5) { Noms = 6 },
                new Cat("direction", "Beste Regie", "Best Game Direction", 2014, g => g.reviewTotal * 0.6 + g.reviewGameplay * 0.4 + g.gameSize),
                new Cat("narrative", "Beste Erzählung", "Best Narrative", 1998, g => Genre(g, StoryG) ? g.reviewTotal * 0.7 + g.reviewGameplay * 0.3 + 5 : -1),
                new Cat("art", "Beste künstlerische Gestaltung", "Best Art Direction", 1976, g => g.reviewGrafik + g.reviewTotal * 0.1),
                new Cat("score", "Beste Musik", "Best Score and Music", 1976, g => g.reviewSound + g.reviewTotal * 0.1),
                new Cat("audio", "Bestes Sounddesign", "Best Audio Design", 2014, g => g.reviewSound * 0.7 + g.reviewTotal * 0.3 + (Mocap(g) ? 3 : 0)),
                new Cat("performance", "Beste Darstellung", "Best Performance", 2003, g => Mocap(g) && Genre(g, new[] { 2, 3, 5, 12, 16 }) ? g.reviewTotal * 0.6 + g.reviewGrafik * 0.4 : -1),
                new Cat("impact", "Games for Impact", "Games for Impact", 2014, g => g.gameSize <= 2 && g.reviewTotal >= 70 ? g.reviewTotal + G.Rand(0, 15) : -1),
                new Cat("ongoing", "Bestes Live-Service-Spiel", "Best Ongoing Game", 2017, g => g.gameTyp == 1 || g.gameTyp == 2 ? g.reviewTotal * 0.5 + Math.Log10(1 + g.abonnements + g.inAppPurchaseWeek * 10.0) * 6 : -1) { Ongoing = true },
                new Cat("community", "Beste Community-Pflege", "Best Community Support", 2019, g => g.weeksOnMarket > 30 && (g.gameTyp > 0 || g.reviewTotal >= 75) ? g.reviewTotal * 0.6 + Math.Min(30, g.weeksOnMarket / 10.0) + (g.developerID == G.PlayerId ? SupportBonus() : G.Rand(0, 10)) : -1) { Ongoing = true },
                new Cat("indie", "Bestes Indie-Spiel", "Best Independent Game", 2003, g => Indie(g) ? g.reviewTotal + G.Rand(0, 4) : -1),
                new Cat("debut", "Bestes Indie-Debüt", "Best Debut Indie Game", 2019, g => Indie(g) && Debut(g) ? g.reviewTotal + G.Rand(0, 4) : -1),
                new Cat("mobile", "Bestes Mobile-Spiel", "Best Mobile Game", 2008, g => g.handy ? g.reviewTotal + Sales(g) : -1),
                new Cat("access", "Innovation in Barrierefreiheit", "Innovation in Accessibility", 2020, g => g.reviewSteuerung + g.reviewTotal * 0.2),
                new Cat("action", "Bestes Actionspiel", "Best Action Game", 1976, g => Genre(g, ActionG) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("actionadv", "Bestes Action-Adventure", "Best Action/Adventure", 1998, g => (g.maingenre == 2 && In(ActionG, g.subgenre)) || (In(ActionG, g.maingenre) && g.subgenre == 2) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("rpg", "Bestes Rollenspiel", "Best Role Playing Game", 1976, g => Genre(g, new[] { 3 }) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("fighting", "Bestes Kampfspiel", "Best Fighting Game", 1987, g => Genre(g, new[] { 10 }) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("family", "Bestes Familienspiel", "Best Family Game", 1990, g => g.usk <= 1 ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("simstrat", "Beste Simulation/Strategie", "Best Sim/Strategy Game", 1976, g => Genre(g, StratG) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("sports", "Bestes Sport-/Rennspiel", "Best Sports/Racing Game", 1976, g => Genre(g, SportG) ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("multiplayer", "Bester Multiplayer", "Best Multiplayer Game", 1997, g => Genre(g, MultiG) || g.gameTyp > 0 ? g.reviewTotal * 0.8 + Sales(g) : -1),
                new Cat("adaptation", "Beste Adaption", "Best Adaptation", 2020, g => g.gameLicence >= 0 ? g.reviewTotal + Sales(g) * 0.5 : -1),
                new Cat("esports", "Bestes E-Sport-Spiel", "Best Esports Game", 2015, g => Genre(g, EsportG) && g.weeksOnMarket > 20 ? Sales(g) * 8 + g.reviewTotal * 0.3 + Math.Log10(1 + g.abonnements) * 3 + Esports.AwardBonus(g) : -1) { Ongoing = true },
                new Cat("anticipated", "Am meisten erwartet", "Most Anticipated Game", 2003, g => g.hype + g.gameSize * 8) { Upcoming = true },
                new Cat("voice", "Players' Voice", "Players' Voice", 2016, g => g.hype * 0.6 + Sales(g) * 6 + g.reviewTotal * 0.3),
                new Cat("studio", "Studio des Jahres", "Studio of the Year", 1983, null) { To = 2013 },
                new Cat("publisher", "Publisher des Jahres", "Publisher of the Year", 1983, null) { To = 2013 },
                new Cat("creator", "Content Creator des Jahres", "Content Creator of the Year", 2015, null),
                new Cat("esteam", "Bestes E-Sport-Team", "Best Esports Team", 2015, null),
            };
        }

        static double SupportBonus()
        {
            double v = 10;
            try { v = 20 - G.M.GetAnrufe100Prozent() / 5.0; } catch { }
            return G.Clamp(v, 0, 20);
        }

        static bool Indie(gameScript g)
        {
            if (g.gameSize > 2) return false;
            if (g.developerID == G.PlayerId) { int n = 0; try { n = G.Employees.Count(); } catch { } return n <= 40; }
            var d = G.Pub(g.developerID);
            return d && d.stars < 55 && !(g.publisherID >= 0 && G.Pub(g.publisherID) && G.Pub(g.publisherID).stars > 75);
        }

        static bool Debut(gameScript g)
        {
            int n = 0;
            foreach (var x in G.AllGames) if (x.developerID == g.developerID && !x.inDevelopment && x.myID != g.myID && (x.date_year < g.date_year || (x.date_year == g.date_year && x.date_month < g.date_month))) { n++; if (n > 0) break; }
            return n == 0;
        }

        static bool Eligible(gameScript g)
        {
            if (!g || g.inDevelopment || g.schublade || g.pubAngebot || g.auftragsspiel || g.warBeiAwards) return false;
            if (!(g.typ_standard || g.typ_nachfolger || g.typ_remaster || g.typ_spinoff)) return false;
            if (g.typ_addon || g.typ_addonStandalone || g.typ_mmoaddon || g.typ_bundle || g.typ_budget || g.typ_bundleAddon || g.typ_goty) return false;
            return g.weeksOnMarket > 0 && g.reviewTotal > 0;
        }

        static bool OngoingEligible(gameScript g) => g && g.isOnMarket && !g.inDevelopment && g.reviewTotal > 0 && !g.typ_addon && !g.typ_bundle && !g.typ_budget;
        static bool UpcomingEligible(gameScript g) => g && g.inDevelopment && !g.schublade && Fairs.IsAnnounced(g) && !g.typ_addon && !g.typ_bundle;

        static bool Mine(gameScript g) => g && (g.developerID == G.PlayerId || g.publisherID == G.PlayerId);
        static string Studio(gameScript g) { try { return g.GetDeveloperName(); } catch { return "?"; } }

        // ===================================================================== Verleihung
        public static void Weekly()
        {
            if (!On) return;
            if (G.Month == 12 && G.Week == 2 && I.LastAwardYear != G.Year) Run();
        }

        public static void Run()
        {
            I.LastAwardYear = G.Year;
            int y = G.Year;
            var show = new AwardShow { Year = y, Name = ShowName(y) };
            var eligible = G.AllGames.Where(Eligible).ToList();
            var ongoing = G.AllGames.Where(OngoingEligible).ToList();
            var upcoming = G.AllGames.Where(UpcomingEligible).ToList();
            var used = new HashSet<string>();
            foreach (var c in Cats())
            {
                if (y < c.From || y > c.To) continue;
                var cat = new AwardCat { Key = c.Key, Name = c.Name };
                if (c.Key == "studio" || c.Key == "publisher") FillCompanies(cat, c.Key == "publisher", eligible);
                else if (c.Key == "creator") FillCreators(cat);
                else if (c.Key == "esteam") FillEsTeams(cat);
                else
                {
                    var pool = c.Upcoming ? upcoming : c.Ongoing ? ongoing : eligible;
                    var scored = new List<KeyValuePair<double, gameScript>>();
                    foreach (var g in pool)
                    {
                        double s; try { s = c.Score(g); } catch { s = -1; }
                        if (s < 0) continue;
                        scored.Add(new KeyValuePair<double, gameScript>(s + G.Rand(-2.5, 2.5) + Departments.AwardBoost(g), g));
                    }
                    foreach (var kv in scored.OrderByDescending(x => x.Key).Take(c.Noms))
                        cat.Noms.Add(new AwardNom { GameId = kv.Value.myID, Name = kv.Value.GetNameSimple(), Studio = Studio(kv.Value), Mine = Mine(kv.Value), Score = kv.Key });
                    if (cat.Noms.Count > 0)
                    {
                        // Jury: meistens der Favorit, manchmal eine Überraschung
                        int w = 0;
                        if (cat.Noms.Count > 1 && G.Chance(0.22)) w = 1;
                        if (cat.Noms.Count > 2 && G.Chance(0.06)) w = 2;
                        cat.Winner = w;
                    }
                }
                if (cat.Noms.Count == 0) continue;
                show.Cats.Add(cat);
            }
            Apply(show);
            foreach (var g in eligible) g.warBeiAwards = true;
            I.Awards.Add(show);
            if (I.Awards.Count > 60) I.Awards.RemoveAt(0);
            I.MyWinsTotal += show.MyWins; I.MyNomsTotal += show.MyNoms;
            AddVanillaHistory(show);
            Fairs.RunAwardsPremieres(y);
            string goty = show.Cats.FirstOrDefault(c => c.Key == "goty") is AwardCat gc && gc.Winner >= 0 ? gc.Noms[gc.Winner].Name + " (" + gc.Noms[gc.Winner].Studio + ")" : "–";
            News.Add(Loc.T($"{show.Name} {y}: Spiel des Jahres ist „{goty}“." + (show.MyWins > 0 ? $" Du gewinnst {show.MyWins} Preis(e)!" : show.MyNoms > 0 ? $" Du warst {show.MyNoms}× nominiert." : ""),
                           $"{show.Name} {y}: Game of the Year is \"{goty}\"." + (show.MyWins > 0 ? $" You win {show.MyWins} award(s)!" : show.MyNoms > 0 ? $" You had {show.MyNoms} nomination(s)." : "")), News.Market, G.PlayerId, true);
            try
            {
                bool hide = G.Settings && G.Settings.hideAwards;
                if (!hide) { UI.Windows.Industry.SetTab(4); UI.Windows.Industry.Open(); }
                G.Sound(50);
            }
            catch { }
        }

        static void FillCompanies(AwardCat cat, bool publisher, List<gameScript> eligible)
        {
            var score = new Dictionary<int, double>();
            foreach (var g in eligible)
            {
                int id = publisher ? g.publisherID : g.developerID;
                if (id < 0) continue;
                double s = Math.Max(0, g.reviewTotal - 55) + Sales(g) * 2;
                score[id] = (score.TryGetValue(id, out var o) ? o : 0) + s;
            }
            foreach (var kv in score.OrderByDescending(x => x.Value + G.Rand(-3, 3)).Take(5))
            {
                bool me = kv.Key == G.PlayerId;
                cat.Noms.Add(new AwardNom { GameId = -1000 - kv.Key, Name = me ? G.CompanyName : G.PubName(kv.Key), Studio = "", Mine = me, Score = kv.Value });
            }
            if (cat.Noms.Count > 0) cat.Winner = 0;
        }

        static void FillCreators(AwardCat cat)
        {
            foreach (var s in Streamers.TopCreators(5)) cat.Noms.Add(new AwardNom { GameId = -1, Name = s.Name, Studio = G.Num(s.Followers) + Loc.T(" Follower", " followers") });
            if (cat.Noms.Count > 0) cat.Winner = 0;
        }

        static void FillEsTeams(AwardCat cat)
        {
            if (!Esports.On) return;
            foreach (var t in Esports.TopTeams(5))
            {
                bool me = Esports.E.Team != null && t.Key == Esports.E.Team.Name;
                cat.Noms.Add(new AwardNom { GameId = -1, Name = t.Key, Studio = me ? Loc.T("deine Organisation", "your organisation") : "", Mine = me, Score = t.Value });
            }
            if (cat.Noms.Count > 0) cat.Winner = 0;
        }

        static void Apply(AwardShow show)
        {
            double fans = 0; try { fans = G.Genres.GetAmountFans(); } catch { }
            var mS = G.M;
            bool anyWin = false;
            foreach (var cat in show.Cats)
            {
                for (int i = 0; i < cat.Noms.Count; i++)
                {
                    var n = cat.Noms[i];
                    bool win = i == cat.Winner;
                    var g = n.GameId >= 0 ? G.Game(n.GameId) : null;
                    if (n.Mine) { show.MyNoms++; if (g) g.AddHype(win ? 0 : 4); }
                    if (!win) continue;
                    if (g)
                    {
                        if (cat.Key == "goty") g.AddHype(100f);
                        else if (cat.Key == "anticipated") g.AddHype(25f);
                        else g.AddHype(30f);
                        if (g.hype > 100) g.hype = 100;
                    }
                    if (n.Mine)
                    {
                        show.MyWins++; anyWin = true;
                        bool big = cat.Key == "goty";
                        int addFans = (int)Math.Round(Math.Min(big ? 60000 : 25000, fans * (big ? 0.03 : 0.01)) + (big ? 3000 : 800));
                        try { mS.AddFans(addFans, -1); } catch { }
                        try { mS.AddStudioPoints(big ? 60 : 20); } catch { }
                        if (g) { try { g.AddIpPoints(big ? 60f : 25f); } catch { } }
                        mS.awardBonusAmount += big ? 0.10f : 0.03f;
                        Reputation.Change(big ? 3 : 1, cat.Name);
                        switch (cat.Key)
                        {
                            case "goty": mS.award_GOTY++; Ach(35); break;
                            case "art": mS.award_Grafik++; Ach(38); break;
                            case "score": mS.award_Sound++; Ach(39); break;
                            case "studio": mS.award_Studio++; Ach(36); break;
                            case "publisher": mS.award_Publisher++; Ach(37); break;
                        }
                    }
                    else if (g)
                    {
                        // Zähler der NPC-Firmen für die Statistik des Spiels
                        try
                        {
                            if (!g.devS_) g.FindMyDeveloper();
                            int kind = cat.Key == "goty" ? 4 : cat.Key == "art" ? 0 : cat.Key == "score" ? 1 : -1;
                            if (kind >= 0 && g.devS_) mS.AddAwards(kind, g.devS_);
                        }
                        catch { }
                    }
                    else if (cat.Key == "studio" || cat.Key == "publisher")
                    {
                        var p = G.Pub(-1000 - n.GameId);
                        if (p) { try { mS.AddAwards(cat.Key == "studio" ? 2 : 3, p); } catch { } }
                    }
                    // Auszeichnungen bewegen Aktienkurse
                    var comp = n.GameId >= 0 ? (g ? Market.Get(g.developerID) : null) : n.GameId <= -1000 ? Market.Get(-1000 - n.GameId) : null;
                    if (comp != null && !comp.Closed) comp.PendingShock += cat.Key == "goty" ? 0.04 : 0.01;
                }
            }
            if (anyWin) mS.awardBonus = 20;
            if (mS.awardBonusAmount > 0.4f) mS.awardBonusAmount = 0.4f;
        }

        static void Ach(int id) { try { if (G.M.achScript_) G.M.achScript_.SetAchivement(id); } catch { } }

        static void AddVanillaHistory(AwardShow show)
        {
            int Id(string key) { var c = show.Cats.FirstOrDefault(x => x.Key == key); if (c == null || c.Winner < 0) return -1; int id = c.Noms[c.Winner].GameId; return id; }
            int art = Id("art"), score = Id("score"), goty = Id("goty");
            int studio = Id("studio"), pub = Id("publisher");
            studio = studio <= -1000 ? -1000 - studio : -1; pub = pub <= -1000 ? -1000 - pub : -1;
            try { G.M.AddMadGameConvetionVerlauf(art, score, studio, pub, goty, -1); } catch { }
        }

        public static AwardShow Latest => S?.X?.Ind != null ? I.Awards.LastOrDefault() : null;
    }
}
