using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Konkurrierende Abodienste der Plattformhalter und großen Publisher (Abonnentenzahlen grob nach öffentlichen Angaben:
    /// Xbox Game Pass 2020 ≈ 15 Mio., 2022 ≈ 25 Mio., 2024 ≈ 34 Mio.; EA Play ≈ 6,5 Mio. 2020; PS Now ≈ 3 Mio. 2021,
    /// danach PS Plus Extra/Premium). Sie drücken das Wachstum deines Passes, bieten bei Day-One-Lizenzen mit
    /// und kaufen sich mit Day-One-Deals bei deinen Spielen ein.
    /// </summary>
    public static class Services
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        class Def
        {
            public string Key, Name, Owner; public int Launch, End; public double Price, Strength; public double[] Years, Subs;
        }

        static readonly Def[] Defs =
        {
            new Def { Key = "eaaccess", Name = "EA Play", Owner = "Electronic Arts", Launch = 2014, End = 9999, Price = 5, Strength = 55, Years = new double[] { 2014, 2016, 2020, 2023, 2026 }, Subs = new double[] { 0.5e6, 2e6, 6.5e6, 7e6, 7e6 } },
            new Def { Key = "psnow", Name = "PlayStation Now", Owner = "Sony", Launch = 2014, End = 2022, Price = 15, Strength = 50, Years = new double[] { 2014, 2018, 2021, 2022 }, Subs = new double[] { 0.3e6, 0.7e6, 3.2e6, 3.2e6 } },
            new Def { Key = "gamepass", Name = "Xbox Game Pass", Owner = "Microsoft", Launch = 2017, End = 9999, Price = 12, Strength = 80, Years = new double[] { 2017, 2018, 2020, 2022, 2024, 2026 }, Subs = new double[] { 0.5e6, 3e6, 15e6, 25e6, 34e6, 36e6 } },
            new Def { Key = "ubisoftplus", Name = "Ubisoft+", Owner = "Ubisoft", Launch = 2019, End = 9999, Price = 15, Strength = 45, Years = new double[] { 2019, 2022, 2026 }, Subs = new double[] { 0.3e6, 1.5e6, 2e6 } },
            new Def { Key = "applearcade", Name = "Apple Arcade", Owner = "Apple", Launch = 2019, End = 9999, Price = 5, Strength = 40, Years = new double[] { 2019, 2021, 2026 }, Subs = new double[] { 2e6, 6e6, 8e6 } },
            new Def { Key = "stadia", Name = "Stadia Pro", Owner = "Google", Launch = 2019, End = 2023, Price = 10, Strength = 25, Years = new double[] { 2019, 2021, 2023 }, Subs = new double[] { 0.3e6, 0.75e6, 0.6e6 } },
            new Def { Key = "psplus", Name = "PlayStation Plus Extra", Owner = "Sony", Launch = 2022, End = 9999, Price = 15, Strength = 70, Years = new double[] { 2022, 2024, 2026 }, Subs = new double[] { 10e6, 13e6, 14e6 } },
        };

        static double Interp(double x, double[] xs, double[] ys)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++) if (x <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
            return ys[ys.Length - 1];
        }

        public static void Ensure()
        {
            if (S == null) return;
            foreach (var d in Defs)
            {
                if (X.Services.Any(s => s.Key == d.Key)) continue;
                var owner = Market.FindByName(d.Owner);
                X.Services.Add(new RivalService { Key = d.Key, Name = d.Name, OwnerId = owner != null ? owner.Id : -1, LaunchYear = d.Launch, EndYear = d.End, Price = d.Price, Strength = d.Strength });
            }
        }

        public static IEnumerable<RivalService> Active => S == null ? Enumerable.Empty<RivalService>() : X.Services.Where(s => s.Active);

        public static void Monthly()
        {
            if (S == null || !Cfg.PlatformDeals.Value) return;
            Ensure();
            double y = G.YearF;
            foreach (var s in X.Services)
            {
                var d = Defs.FirstOrDefault(x => x.Key == s.Key);
                bool shouldRun = G.Year >= s.LaunchYear && G.Year < s.EndYear;
                // Plattformhalter pleite oder übernommen: Dienst endet
                var owner = Market.Get(s.OwnerId);
                if (owner != null && owner.Closed) shouldRun = false;
                if (shouldRun && !s.Active)
                {
                    s.Active = true;
                    News.Add(Loc.T($"Neuer Abodienst: {s.Name} startet ({s.Price * Econ.Cpi():0} $ im Monat).", $"New subscription service: {s.Name} launches (${s.Price * Econ.Cpi():0}/month)."), News.Pass, s.OwnerId, true);
                }
                else if (!shouldRun && s.Active)
                {
                    s.Active = false;
                    News.Add(Loc.T($"{s.Name} wird eingestellt.", $"{s.Name} is shut down."), News.Pass, s.OwnerId, true);
                }
                if (!s.Active) { s.Subs = 0; continue; }
                if (d != null && y < 2026.5) s.Subs = Interp(y, d.Years, d.Subs);
                else
                {
                    double myAttr = PassDeals.PassActive ? S.PassInfo.Attractiveness : 0;
                    double g = 0.002 + (s.Strength - 50) / 10000.0 - (myAttr > s.Strength ? 0.002 : 0);
                    s.Subs = Math.Max(1e5, s.Subs * (1 + g + G.Gauss() * 0.004));
                }
                s.Strength = G.Clamp(s.Strength + (d != null ? (d.Strength - s.Strength) * 0.02 : 0) + G.Gauss() * 0.5, 10, 95);
                if (G.Month == 1) { s.SubsHist.Add((float)s.Subs); if (s.SubsHist.Count > 30) s.SubsHist.RemoveAt(0); }
            }
        }

        public static double TotalRivalSubs() => Active.Sum(s => s.Subs);

        /// <summary>Wöchentliche Abwanderung beim eigenen Pass durch starke Konkurrenten.</summary>
        public static long CompetitionChurn(double myAttractiveness)
        {
            if (S == null || !Cfg.PlatformDeals.Value || G.Pass == null) return 0;
            var act = Active.ToList();
            if (act.Count == 0) return 0;
            double best = act.Max(s => s.Strength);
            double pressure = G.Clamp(best / Math.Max(10, myAttractiveness) - 0.7, 0, 1.5) * Math.Min(1.5, act.Count / 2.0);
            return (long)(G.Pass.gamePass_Abos * 0.001 * pressure);
        }

        /// <summary>Bietergefecht: Konkurrenten treiben den Preis für begehrte Day-One- und Top-Titel.</summary>
        public static double BidPremium(gameScript g)
        {
            if (S == null || !Cfg.PlatformDeals.Value || !g) return 1;
            int n = Active.Count(s => s.Strength >= 50 && s.OwnerId != g.publisherID);
            if (n == 0) return 1;
            bool hot = g.inDevelopment ? g.hype >= 50 || g.gameSize >= 4 : g.reviewTotal >= 75;
            return hot ? Math.Min(1.6, 1 + 0.15 * n) : Math.Min(1.2, 1 + 0.04 * n);
        }

        /// <summary>Ein großer Titel verlässt deinen Pass: Abonnenten kündigen.</summary>
        public static void OnTitleLeaves(gameScript g)
        {
            if (!Cfg.PlatformDeals.Value || G.Pass == null || g.reviewTotal < 75) return;
            double pct = g.reviewTotal >= 85 ? 0.04 : 0.02;
            if (g.gameSize >= 4) pct *= 1.5;
            long lost = (long)(G.Pass.gamePass_Abos * pct);
            G.Pass.gamePass_Abos = Math.Max(0, G.Pass.gamePass_Abos - lost);
            if (lost > 0) News.Add(Loc.T($"Nach dem Abgang von „{g.GetNameSimple()}“ kündigen {G.Num(lost)} Abonnenten.", $"After \"{g.GetNameSimple()}\" leaves, {G.Num(lost)} subscribers cancel."), News.Pass, -1, true);
        }

        /// <summary>Monatlich: Day-One-Angebote der Konkurrenzdienste für eigene Spiele kurz vor dem Release.</summary>
        public static void OfferDayOne()
        {
            if (S == null || !Cfg.PlatformDeals.Value) return;
            var act = Active.Where(s => s.Strength >= 40).ToList();
            if (act.Count == 0) return;
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.developerID != G.PlayerId || g.gameSize < 2) continue;
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                if (prog < 50 || PlatformDeals.Has(g.myID, 3)) continue;
                if (X.PlatOfferWeek.TryGetValue(g.myID * 10 + 3, out int w) && G.Now - w < 24) continue;
                if (!G.Chance(0.15 + g.hype / 400.0)) continue;
                X.PlatOfferWeek[g.myID * 10 + 3] = G.Now;
                var s = act.OrderByDescending(x => x.Strength + G.Rand(-15, 15)).First();
                double exp = ProjectFinance.ExpectedRevenue(g);
                double pay = exp * G.Rand(0.12, 0.28) * (s.Strength / 80.0);
                PlatformDeals.Offer(3, g, s.OwnerId, s.Name, pay, 48, 0.75,
                    Loc.T($"{s.Name} ({G.Num((long)s.Subs)} Abonnenten) möchte „{g.GetNameSimple()}“ zum Release in den Dienst aufnehmen und zahlt <b>{G.MoneyShort(pay)}</b>.\n\nIm ersten Jahr sinken deine Verkäufe um etwa 25 %, dafür erreicht das Spiel viel mehr Spieler. Den eigenen Pass darfst du in dieser Zeit nicht nutzen.",
                          $"{s.Name} ({G.Num((long)s.Subs)} subscribers) wants \"{g.GetNameSimple()}\" day one and pays <b>{G.MoneyShort(pay)}</b>.\n\nIn the first year your sales drop by about 25%, but the game reaches far more players. You may not put it in your own pass during that time."));
                break;
            }
        }
    }

    /// <summary>
    /// Plattform-Deals mit Plattformhaltern und Stores: Co-Marketing, Exklusivinhalte/Marketing-Exklusivität,
    /// PC-Store-Exklusivität (ab 2019) und Day-One-Abos. Die Exklusivverträge des Spiels selbst bleiben unberührt.
    /// </summary>
    public static class PlatformDeals
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static string KindName(int k)
        {
            switch (k)
            {
                case 0: return Loc.T("Co-Marketing", "Co-marketing");
                case 1: return Loc.T("Exklusivinhalte & Marketing", "Exclusive content & marketing");
                case 2: return Loc.T("PC-Store-Exklusivität", "PC store exclusivity");
                default: return Loc.T("Day-One im Abodienst", "Day one in subscription");
            }
        }

        public static void RegisterHandlers() { Decisions.Register("plat_offer", OnOffer); }

        public static bool Has(int gameId, int kind) => S != null && X.PlatDeals.Any(d => d.GameId == gameId && d.Kind == kind && d.Status <= 1);

        public static void Offer(int kind, gameScript g, int partnerId, string partner, double payment, int weeks, double demandMod, string text)
        {
            var d = Decisions.Push("plat_offer", Loc.T($"{KindName(kind)}: {partner}", $"{KindName(kind)}: {partner}"), text, Loc.T("Annehmen", "Accept"), Loc.T("Ablehnen", "Decline"));
            if (d == null) return;
            d.A = kind; d.B = g.myID; d.C = partnerId; d.X = payment; d.Y = weeks; d.Z = demandMod; d.ExpireWeek = G.Now + 4;
        }

        static void OnOffer(Decision d, int opt)
        {
            int ix = d.Title.IndexOf(": ", StringComparison.Ordinal);
            string partner = ix >= 0 ? d.Title.Substring(ix + 2) : G.PubName(d.C);
            if (opt != 0) return;
            var g = G.Game(d.B); if (!g) return;
            if (d.A == 3 && g.inGamePass) return;
            var deal = new PlatDeal { Id = X.NextPlatDealId++, Kind = d.A, GameId = g.myID, PartnerId = d.C, Partner = partner ?? G.PubName(d.C), Payment = d.X, Weeks = (int)d.Y, DemandMod = d.Z, SignedWeek = G.Now, Status = 1 };
            if (!g.inDevelopment) deal.StartWeek = G.Now;
            X.PlatDeals.Add(deal);
            G.Earn(d.X, Book.DealIncome, "platform.deal");
            if (d.A == 1) Reputation.Change(-1, Loc.T("Exklusivdeal", "Exclusivity deal"));
            if (d.A == 2) Reputation.Change(-2, Loc.T("Store-Exklusivität", "Store exclusivity"));
            if (d.A == 3) g.hype = Math.Min(100, g.hype + 5);
            News.Add(Loc.T($"{KindName(d.A)} für „{g.GetNameSimple()}“ mit {deal.Partner}: {G.MoneyShort(d.X)}.", $"{KindName(d.A)} for \"{g.GetNameSimple()}\" with {deal.Partner}: {G.MoneyShort(d.X)}."), News.Pass, G.PlayerId, true);
        }

        static bool OnPc(gameScript g)
        {
            if (g.gamePlatformScript == null) return false;
            foreach (var ps in g.gamePlatformScript) if (ps && ps.typ == 0) return true;
            return false;
        }

        static platformScript HolderPlatform(gameScript g)
        {
            if (g.gamePlatformScript == null) return null;
            foreach (var ps in g.gamePlatformScript)
                if (ps && ps.typ >= 1 && ps.ownerID >= 0 && ps.ownerID != G.PlayerId) return ps;
            return null;
        }

        public static void ContributeDemand()
        {
            if (!Cfg.PlatformDeals.Value) return;
            foreach (var d in X.PlatDeals.Where(x => x.Status == 1 && x.StartWeek >= 0))
                Macro.Mul(d.GameId, d.DemandMod, KindName(d.Kind));
        }

        public static void Weekly()
        {
            if (S == null || !Cfg.PlatformDeals.Value) return;
            foreach (var d in X.PlatDeals.Where(x => x.Status == 1).ToList())
            {
                var g = G.Game(d.GameId);
                if (!g) { d.Status = 2; continue; }
                if (d.StartWeek < 0) { if (!g.inDevelopment) d.StartWeek = G.Now; continue; }
                if (d.Kind == 3 && g.inGamePass && G.Pass && G.Pass.gamePass_aktiv)
                {
                    d.Status = 3; d.Breached = true;
                    G.Pay(d.Payment * 0.5, Book.Legal, "platform.breach");
                    Reputation.Change(-2, Loc.T("Vertragsbruch", "Breach of contract"));
                    News.Add(Loc.T($"Vertragsbruch: „{g.GetNameSimple()}“ läuft im eigenen Pass – {d.Partner} fordert {G.MoneyShort(d.Payment * 0.5)} zurück.", $"Breach: \"{g.GetNameSimple()}\" runs in your own pass – {d.Partner} claws back {G.MoneyShort(d.Payment * 0.5)}."), News.Pass, G.PlayerId, true);
                    continue;
                }
                if (G.Now - d.StartWeek >= d.Weeks) d.Status = 2;
            }
        }

        /// <summary>Monatlich: Plattformhalter und Stores melden sich bei eigenen Spielen in Entwicklung.</summary>
        public static void Monthly()
        {
            if (S == null || !Cfg.PlatformDeals.Value) return;
            Services.OfferDayOne();
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.developerID != G.PlayerId || g.gameSize < 2 || g.hype < 20) continue;
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                if (prog < 30) continue;
                double exp = ProjectFinance.ExpectedRevenue(g);
                var hp = HolderPlatform(g);
                if (hp && G.Year >= 1985 && !Has(g.myID, 0) && G.Chance(0.1 + g.hype / 500.0) && Fresh(g, 0))
                {
                    double pay = exp * G.Rand(0.03, 0.06);
                    Offer(0, g, hp.ownerID, G.PubName(hp.ownerID), pay, 24, 1.06,
                        Loc.T($"{G.PubName(hp.ownerID)} möchte „{g.GetNameSimple()}“ in der Werbung für {hp.GetName()} zeigen und beteiligt sich mit <b>{G.MoneyShort(pay)}</b> am Marketing. Etwa +6 % Verkäufe im ersten halben Jahr.",
                              $"{G.PubName(hp.ownerID)} wants to feature \"{g.GetNameSimple()}\" in {hp.GetName()} advertising and contributes <b>{G.MoneyShort(pay)}</b> to marketing. About +6% sales in the first half year."));
                    return;
                }
                if (hp && G.Year >= 1995 && g.gameSize >= 3 && !Has(g.myID, 1) && G.Chance(0.06 + g.hype / 600.0) && Fresh(g, 1))
                {
                    double pay = exp * G.Rand(0.05, 0.1);
                    Offer(1, g, hp.ownerID, G.PubName(hp.ownerID), pay, 48, 1.03,
                        Loc.T($"{G.PubName(hp.ownerID)} bietet <b>{G.MoneyShort(pay)}</b> für exklusive Inhalte und das Marketing-Recht an „{g.GetNameSimple()}“. Spieler anderer Plattformen reagieren verärgert (Ansehen −1).",
                              $"{G.PubName(hp.ownerID)} offers <b>{G.MoneyShort(pay)}</b> for exclusive content and marketing rights to \"{g.GetNameSimple()}\". Players on other platforms are annoyed (reputation −1)."));
                    return;
                }
                if (!Stores.On && G.Year >= 2019 && OnPc(g) && g.gameSize >= 2 && !Has(g.myID, 2) && G.Chance(0.07 + g.hype / 500.0) && Fresh(g, 2))
                {
                    var store = Market.FindByName("Epic Games");
                    string name = store != null ? Market.NameOf(store) : Loc.T("Ein neuer PC-Store", "A new PC store");
                    double epic = G.Year <= 2021 ? 1.0 : G.Year <= 2023 ? 0.6 : 0.35;
                    double pay = exp * 0.35 * G.Rand(0.35, 0.6) * epic;
                    Offer(2, g, store != null ? store.Id : -1, name, pay, 48, 0.85,
                        Loc.T($"{name} garantiert <b>{G.MoneyShort(pay)}</b>, wenn „{g.GetNameSimple()}“ auf dem PC ein Jahr lang nur dort erscheint. Du verlierst etwa 15 % der Verkäufe, und viele PC-Spieler sind verärgert (Ansehen −2).",
                              $"{name} guarantees <b>{G.MoneyShort(pay)}</b> if \"{g.GetNameSimple()}\" is exclusive to its store on PC for a year. You lose about 15% of sales and many PC players are annoyed (reputation −2)."));
                    return;
                }
            }
        }

        static bool Fresh(gameScript g, int kind)
        {
            int key = g.myID * 10 + kind;
            if (X.PlatOfferWeek.TryGetValue(key, out int w) && G.Now - w < 36) return false;
            X.PlatOfferWeek[key] = G.Now;
            return true;
        }
    }
}
