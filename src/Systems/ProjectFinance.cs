using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Projektfinanzierung: Crowdfunding (ab 2009, Boom ab 2012 nach Double Fine Adventure) und Publishing-Vorschüsse
    /// gegen Lizenzgebühren (Recoup-Modell: Der Vorschuss wird mit deinem Erlösanteil verrechnet, bevor du wieder Geld siehst).
    /// Größenordnungen: typische erfolgreiche Spielekampagnen 20.000–500.000 $, Spitzen 3–6 Mio. $ (Pillars of Eternity, Shenmue III).
    /// Plattform- und Zahlungsgebühren rund 8–10 %, Dankeschöns kosten etwa 15 % der Summe.
    /// </summary>
    public static class ProjectFinance
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static void RegisterHandlers() { Decisions.Register("pub_offer", OnPubOffer); }

        // ================================================================== Crowdfunding
        public static bool CrowdAvailable => G.Year >= 2009;

        public static double YearFactor(int y) => y < 2009 ? 0 : y < 2012 ? 0.4 : y == 2012 ? 1.4 : y == 2013 ? 1.6 : y == 2014 ? 1.3 : y == 2015 ? 1.1 : y < 2020 ? 0.8 : 0.7;

        public static IEnumerable<gameScript> CrowdCandidates()
        {
            foreach (var g in G.AllGames)
                if (g.inDevelopment && g.developerID == G.PlayerId && !X.Campaigns.Any(c => c.GameId == g.myID)) yield return g;
        }

        public static IEnumerable<Order> CrowdOrders() => S.Orders.Where(o => o.Status <= 1 && o.Kind <= 3 && !X.Campaigns.Any(c => c.OrderId == o.Id));

        public static double Potential(int genre, int size, double hype, gameScript baseIp, out string why)
        {
            var w = new List<string>();
            double fans = 0; try { fans = G.Genres.GetAmountFans(); } catch { }
            double gfans = 0; try { if (genre >= 0) gfans = G.Genres.genres_FANS[genre]; } catch { }
            // Logarithmisch: 100.000 Fans ≈ +0,4, 1 Mio. ≈ +1,2, 10 Mio. ≈ +2,1 (sonst wachsen Kampagnen ins Absurde)
            double fame = 0.1 + Math.Log10(1 + fans / 2e5) * 1.2 + Math.Log10(1 + gfans / 2e5) * 1.5;
            try { fame += G.M.GetStudioLevel(G.M.studioPoints) * 0.15; } catch { }
            fame += (S.Rep.Trust - 60) / 30.0;
            if (baseIp)
            {
                double ageY = (G.Year - baseIp.date_year);
                double sales = Math.Max(1, baseIp.sellsTotal);
                fame += Math.Max(0, Math.Log10(sales / 1e5)) * 1.2;
                if (ageY >= 10) { fame *= 1.5; w.Add(Loc.T("Nostalgie-Bonus", "nostalgia bonus")); }
            }
            fame = Math.Max(0.05, fame);
            double yf = YearFactor(G.Year);
            double hf = 0.7 + hype / 100.0 * 0.8;
            double sf = size <= 1 ? 0.7 : size == 2 ? 1 : size == 3 ? 1.2 : 1.3;
            if (yf >= 1.3) w.Add(Loc.T("Crowdfunding-Boom", "crowdfunding boom")); else if (yf < 0.8) w.Add(Loc.T("Unterstützer sind übersättigt", "backer fatigue"));
            why = string.Join(", ", w);
            double raw = 150000 * Econ.Cpi() * fame * yf * hf * sf;
            // Weiche Obergrenze: Rekordkampagnen für Spiele lagen bei 3–6 Mio. $ (Shenmue III 6,3 Mio. $)
            double cap = 7e6 * Econ.Cpi();
            return cap * (1 - Math.Exp(-raw / cap));
        }

        public static string Launch(gameScript g, Order o, double goal, int promisedMonths)
        {
            if (!Cfg.ProjectFinance.Value) return Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.");
            if (!CrowdAvailable) return Loc.T("Crowdfunding-Plattformen für Spiele gibt es erst ab 2009.", "Crowdfunding platforms for games only exist from 2009.");
            if (X.Campaigns.Any(c => c.Status == 0)) return Loc.T("Es läuft bereits eine Kampagne.", "A campaign is already running.");
            if (goal < 10000 * Econ.Cpi()) return Loc.T("Das Ziel ist zu niedrig.", "The goal is too low.");
            string title; int genre, size; double hype; gameScript ip = null;
            if (g) { title = g.GetNameSimple(); genre = g.maingenre; size = g.gameSize; hype = g.hype; if (g.typ_nachfolger || g.typ_remaster || g.typ_spinoff) ip = G.Game(g.originalGameID); }
            else if (o != null) { title = Subsidiaries.OrderTitle(o); genre = o.Genre; size = o.Size; hype = 10; ip = G.Game(o.BaseGameId); }
            else return Loc.T("Bitte ein Projekt wählen.", "Please choose a project.");
            double pot = Potential(genre, size, hype, ip, out _) * Math.Exp(G.Gauss() * 0.35);
            var c = new Campaign
            {
                Id = X.NextCampaignId++, GameId = g ? g.myID : -1, OrderId = o != null ? o.Id : -1, Title = title, Goal = goal,
                StartWeek = G.Now, EndWeek = G.Now + 4, Status = 0, PromisedWeek = G.Now + promisedMonths * 4, Potential = pot
            };
            X.Campaigns.Add(c);
            G.Pay(5000 * Econ.Cpi(), Book.Fees, "crowd.campaign"); // Video, Seite, Werbung
            News.Add(Loc.T($"Crowdfunding-Kampagne für „{title}“ gestartet – Ziel {G.MoneyShort(goal)}.", $"Crowdfunding campaign for \"{title}\" launched – goal {G.MoneyShort(goal)}."), News.Funding, G.PlayerId, true);
            return null;
        }

        static readonly double[] Curve = { 0.42, 0.15, 0.13, 0.30 };

        static void WeeklyCampaigns()
        {
            foreach (var c in X.Campaigns.Where(x => x.Status == 0).ToList())
            {
                int wk = G.Clamp(G.Now - c.StartWeek - 1, 0, 3);
                double add = c.Potential * Curve[wk] * G.Rand(0.8, 1.2);
                // Erfolgsdynamik: Kampagnen kurz vor dem Ziel ziehen im Endspurt an
                if (wk == 3 && c.Pledged + add < c.Goal && c.Pledged + add > c.Goal * 0.85) add *= 1.25;
                c.Pledged += add; c.Backers = (int)(c.Pledged / (60 * Econ.Cpi()));
                c.Curve.Add((float)c.Pledged);
                if (G.Now < c.EndWeek) continue;
                if (c.Pledged >= c.Goal)
                {
                    c.Status = 1;
                    double net = c.Pledged * 0.91;
                    c.Fulfilment = c.Pledged * 0.15;
                    G.Earn(net, Book.Crowdfunding, "crowd.net");
                    var g = G.Game(c.GameId);
                    if (!g) g = G.Game(S.Orders.FirstOrDefault(o => o.Id == c.OrderId)?.GameId ?? -1);
                    if (g) g.hype = Math.Min(100, g.hype + (float)Math.Min(25, 5 + Math.Log10(Math.Max(10, c.Backers)) * 4));
                    Reputation.Change(2, Loc.T("Erfolgreiches Crowdfunding", "Successful crowdfunding"));
                    News.Add(Loc.T($"Crowdfunding erfolgreich: „{c.Title}“ sammelt {G.MoneyShort(c.Pledged)} von {G.Num(c.Backers)} Unterstützern ({G.Pct(c.Pledged / c.Goal, 0)} des Ziels). Ausgezahlt nach Gebühren: {G.MoneyShort(net)}.",
                                   $"Crowdfunding success: \"{c.Title}\" raises {G.MoneyShort(c.Pledged)} from {G.Num(c.Backers)} backers ({G.Pct(c.Pledged / c.Goal, 0)} of goal). Paid out after fees: {G.MoneyShort(net)}."), News.Funding, G.PlayerId, true);
                }
                else
                {
                    c.Status = 2;
                    Reputation.Change(-1, Loc.T("Gescheitertes Crowdfunding", "Failed crowdfunding"));
                    News.Add(Loc.T($"Crowdfunding gescheitert: „{c.Title}“ erreicht nur {G.MoneyShort(c.Pledged)} von {G.MoneyShort(c.Goal)} – nach dem Alles-oder-nichts-Prinzip fließt kein Geld.", $"Crowdfunding failed: \"{c.Title}\" only reaches {G.MoneyShort(c.Pledged)} of {G.MoneyShort(c.Goal)} – all-or-nothing, so no money."), News.Funding, G.PlayerId, true);
                }
            }
            // Versprechen gegenüber den Unterstützern
            foreach (var c in X.Campaigns.Where(x => x.Status == 1).ToList())
            {
                var g = G.Game(c.GameId);
                if (!g && c.OrderId >= 0) g = G.Game(S.Orders.FirstOrDefault(o => o.Id == c.OrderId)?.GameId ?? -1);
                bool cancelled = c.OrderId >= 0 ? S.Orders.Any(o => o.Id == c.OrderId && o.Status == 3) : !g;
                if (cancelled)
                {
                    c.Status = 4; Reputation.Change(-10, Loc.T("Crowdfunding-Projekt eingestellt", "Crowdfunded project cancelled"));
                    News.Add(Loc.T($"„{c.Title}“ eingestellt – {G.Num(c.Backers)} Unterstützer sind wütend.", $"\"{c.Title}\" cancelled – {G.Num(c.Backers)} backers are furious."), News.Funding, G.PlayerId, true);
                    continue;
                }
                if (g && !g.inDevelopment)
                {
                    G.Pay(c.Fulfilment, Book.FundingCosts, "crowd.rewards");
                    c.Status = g.reviewTotal >= 60 ? 3 : 4;
                    if (G.Now > c.PromisedWeek + 24) Reputation.Change(-3, Loc.T("Crowdfunding-Spiel stark verspätet", "Crowdfunded game badly late"));
                    if (g.reviewTotal < 60) Reputation.Change(-3, Loc.T("Unterstützer enttäuscht", "Backers disappointed"));
                    else Reputation.Change(1, Loc.T("Versprechen gehalten", "Promise kept"));
                    continue;
                }
                if (G.Now > c.PromisedWeek && (G.Now - c.PromisedWeek) % 24 == 0)
                {
                    Reputation.Change(-2, Loc.T("Crowdfunding-Spiel verspätet", "Crowdfunded game late"));
                    News.Add(Loc.T($"Unterstützer von „{c.Title}“ warten seit {(G.Now - c.PromisedWeek) / 4} Monaten auf das versprochene Spiel.", $"Backers of \"{c.Title}\" have been waiting {(G.Now - c.PromisedWeek) / 4} months past the promised date."), News.Funding, G.PlayerId);
                }
            }
        }

        // ================================================================== Publishing-Vorschuss
        /// <summary>
        /// Umsatzschätzung wie bei einem Publisher (seit 1.16.5): vergleichbare Kaufspiele der letzten sechs Jahre – deine
        /// eigenen nach ihrem tatsächlichen Umsatz, die des Markts nach verkauften Einheiten –, angeglichen an Größe,
        /// Plattformart und Marktwachstum, dazu Hype und Studioruf. Fortsetzungen orientieren sich an der eigenen Marke.
        /// Früher nur Richtwert-Budget × Hype; das lag bei erfolgreichen Studios um ein Vielfaches unter den echten Umsätzen.
        /// </summary>
        public static double ExpectedRevenue(gameScript g) => ExpectedRevenue(g, out _, out _);

        public static double ExpectedRevenue(gameScript g, out int ownN, out int mktN)
        {
            ownN = 0; mktN = 0;
            if (!g) return 0;
            double q = 1;
            try { q = 0.7 + G.M.GetStudioLevel(G.M.studioPoints) * 0.06; } catch { }
            double hype = G.Clamp(g.hype, 0, 100);
            double legacy = Econ.RefBudget(g.gameSize) * 2.0 * (0.6 + hype / 100.0) * q;
            try
            {
                BuildComps();
                double own = Median(_own, g, true, out ownN);
                double mkt = Median(_mkt, g, false, out mktN) * q;
                if (mktN < 3) mkt = mkt > 0 ? (mkt + legacy) / 2 : legacy / (0.6 + hype / 100.0);
                double w = ownN >= 3 ? 0.75 : ownN == 2 ? 0.6 : ownN == 1 ? 0.45 : 0;
                double est = own * w + mkt * (1 - w);
                return Math.Max(legacy * 0.5, est * (0.8 + hype / 250.0));
            }
            catch (Exception e) { Plugin.Err("ProjectFinance.ExpectedRevenue", e); return legacy; }
        }

        class Comp { public int Size, Genre, Ip, Typ, Kind; public double Rev; }
        static List<Comp> _own, _mkt; static int _compWeek = -999;

        static int KindOf(gameScript g) => g.arcade ? 2 : g.handy ? 1 : 0;

        static void BuildComps()
        {
            if (_own != null && _compWeek == G.Now) return;
            _own = new List<Comp>(); _mkt = new List<Comp>(); _compWeek = G.Now;
            int y0 = G.Year - 6;
            double now = Econ.AaaBudget(G.YearF);
            foreach (var h in G.AllGames)
            {
                if (!h || h.inDevelopment || h.schublade || h.date_year < y0 || h.date_year > G.Year) continue;
                if (h.typ_addon || h.typ_mmoaddon || h.typ_addonStandalone || h.typ_bundle || h.typ_bundleAddon || h.typ_goty || h.typ_budget || h.typ_contractGame || h.auftragsspiel) continue;
                if (h.isOnMarket && h.weeksOnMarket < 12) continue;                       // noch zu jung für ein Urteil
                bool mine = Calendar.IsOwn(h);
                double rev = mine ? h.umsatzTotal : h.sellsTotal * Econ.NetPerUnit(h, G.YearF);
                if (rev <= 0) continue;
                double grow = G.Clamp(Math.Sqrt(now / Math.Max(1, Econ.AaaBudget(h.date_year + 0.5))), 1, 2);
                (mine ? _own : _mkt).Add(new Comp { Size = h.gameSize, Genre = h.maingenre, Ip = h.mainIP, Typ = h.gameTyp, Kind = KindOf(h), Rev = rev * grow });
            }
        }

        static double SizeAdj(int to, int from)
        {
            var f = Econ.SizeFactor;
            to = Math.Max(0, Math.Min(to, f.Length - 1)); from = Math.Max(0, Math.Min(from, f.Length - 1));
            return G.Clamp(Math.Pow(f[to] / f[from], 0.6), 0.2, 5);
        }

        /// <summary>Median vergleichbarer Spiele, auf die Größe von <paramref name="g"/> umgerechnet.</summary>
        static double Median(List<Comp> list, gameScript g, bool own, out int n)
        {
            int kind = KindOf(g);
            var pool = list.Where(c => c.Typ == g.gameTyp && c.Kind == kind).ToList();
            double ipBoost = 1;
            if (own && g.mainIP >= 0)
            {
                var ip = pool.Where(c => c.Ip == g.mainIP).ToList();
                if (ip.Count > 0) { pool = ip; ipBoost = 1.05; }                          // Fortsetzung: an der eigenen Marke messen
            }
            var near = pool.Where(c => Math.Abs(c.Size - g.gameSize) <= 1).ToList();
            if (near.Count >= 3 || (own && near.Count > 0)) pool = near;
            var vals = pool.Select(c => c.Rev * SizeAdj(g.gameSize, c.Size) * (c.Genre == g.maingenre ? 1.1 : 1.0)).OrderBy(v => v).ToList();
            n = vals.Count;
            if (n == 0) return 0;
            double med = n % 2 == 1 ? vals[n / 2] : (vals[n / 2 - 1] + vals[n / 2]) / 2;
            return med * ipBoost;
        }

        public static PubDeal DealFor(int gameId) => S?.X.PubDeals.FirstOrDefault(d => d.GameId == gameId && d.Active);

        public static IEnumerable<gameScript> PubCandidates()
        {
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.developerID != G.PlayerId || DealFor(g.myID) != null) continue;
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                if (prog < 15 || g.gameSize < 1) continue;
                yield return g;
            }
        }

        static IEnumerable<publisherScript> Publishers() => G.Publishers.Where(p => p.publisher && p.isUnlocked && !G.IsMySub(p) && !p.onlyMobile && p.myID != G.PlayerId && p.stars >= 35);

        public static bool CanRequest(gameScript g, out string why)
        {
            why = null;
            if (!Cfg.ProjectFinance.Value) { why = Loc.T("In der Konfiguration deaktiviert.", "Disabled in config."); return false; }
            if (X.PubOfferWeek.TryGetValue(g.myID, out int w) && G.Now - w < 12) { why = Loc.T("Für dieses Spiel wurden kürzlich Angebote eingeholt (alle 3 Monate möglich).", "Offers were requested recently for this game (every 3 months)."); return false; }
            return true;
        }

        /// <summary>Holt Angebote ein: bis zu drei Publisher melden sich als Entscheidung.</summary>
        public static string RequestOffers(gameScript g)
        {
            if (!CanRequest(g, out string why)) return why;
            X.PubOfferWeek[g.myID] = G.Now;
            double exp = ExpectedRevenue(g, out int ownN, out int mktN);
            string basisDe = ownN + mktN > 0 ? $" (nach {ownN} eigenen und {mktN} vergleichbaren Spielen der letzten Jahre)" : "";
            string basisEn = ownN + mktN > 0 ? $" (based on {ownN} of your games and {mktN} comparable market titles)" : "";
            var pubs = Publishers().OrderByDescending(p => p.stars + G.Rand(-15, 15) + (p.fanGenre == g.maingenre ? 15 : 0)).Take(6).ToList();
            int n = 0;
            foreach (var p in pubs)
            {
                if (n >= 3) break;
                if (!G.Chance(0.35 + p.stars / 200.0 + g.hype / 300.0)) continue;
                double big = p.stars / 100.0;
                double ratio = G.Rand(0.15, 0.3) * (0.8 + big * 0.5);
                double advance = exp * ratio;
                // Teilfinanzierung plus Vertrieb/Marketing: Publisher behält je nach Vorschuss etwa 30–55 %
                double share = G.Clamp(0.22 + ratio * 0.9 + big * 0.06 + G.Rand(-0.04, 0.04), 0.25, 0.6);
                double boost = 0.12 + big * 0.18;
                int bt = 0; double bf = 0;
                if (ReviewBonus.On && G.Chance(0.6 + big * 0.3)) ReviewBonus.ForOffer(p, g, out bt, out bf);
                string clause = bt > 0 ? Loc.T($"\n\nWertungsbonus: <b>{G.MoneyShort(advance * bf)}</b> ab {bt} % Wertung, doppelt ab {Math.Min(95, bt + 8)} %.", $"\n\nRating bonus: <b>{G.MoneyShort(advance * bf)}</b> from a {bt}% rating, double from {Math.Min(95, bt + 8)}%.") : "";
                var d = Decisions.Push("pub_offer", Loc.T($"Publishing-Angebot: {p.GetName()}", $"Publishing offer: {p.GetName()}"),
                    Loc.T($"{p.GetName()} bietet für „{g.GetNameSimple()}“ einen Vorschuss von <b>{G.MoneyShort(advance)}</b>.\n\nDafür behält {p.GetName()} fünf Jahre ab Release <b>{G.Pct(share, 0)}</b> aller Erlöse. Dein Anteil ({G.Pct(1 - share, 0)}) wird so lange einbehalten, bis der Vorschuss verrechnet ist (Recoup). Im Gegenzug übernimmt der Publisher Vertrieb und Marketing: etwa <b>+{G.Pct(boost, 0)}</b> Verkäufe.\n\nErwarteter Umsatz laut Publisher: {G.MoneyShort(exp)}{basisDe}.",
                          $"{p.GetName()} offers an advance of <b>{G.MoneyShort(advance)}</b> for \"{g.GetNameSimple()}\".\n\nIn return {p.GetName()} keeps <b>{G.Pct(share, 0)}</b> of all revenue for five years after release. Your share ({G.Pct(1 - share, 0)}) is withheld until the advance is recouped. The publisher handles distribution and marketing: about <b>+{G.Pct(boost, 0)}</b> sales.\n\nPublisher's revenue estimate: {G.MoneyShort(exp)}{basisEn}.") + clause,
                    Loc.T("Annehmen", "Accept"), Loc.T("Ablehnen", "Decline"));
                if (d != null) { d.A = g.myID; d.B = p.myID; d.X = advance; d.Y = share; d.Z = boost; d.C = bt > 0 ? bt * 1000 + (int)Math.Round(bf * 1000) : -1; d.ExpireWeek = G.Now + 4; n++; }
            }
            return n == 0 ? Loc.T("Kein Publisher hat ein Angebot abgegeben. Mehr Hype oder ein bekannteres Studio helfen.", "No publisher made an offer. More hype or a better-known studio helps.") : null;
        }

        static void OnPubOffer(Decision d, int opt)
        {
            if (opt != 0) return;
            var g = G.Game(d.A); var p = G.Pub(d.B);
            if (!g || !p || !g.inDevelopment || DealFor(g.myID) != null) return;
            var deal = new PubDeal { Id = X.NextPubDealId++, GameId = g.myID, PubId = p.myID, Advance = d.X, PubShare = d.Y, MarketingBoost = d.Z, SignedWeek = G.Now, LastUmsatz = g.umsatzTotal };
            X.PubDeals.Add(deal);
            G.Earn(d.X, Book.DealIncome, "pub.advance");
            if (d.C > 1000) { int bt = d.C / 1000; double bf = (d.C % 1000) / 1000.0; ReviewBonus.Add(g.myID, p.myID, p.GetName(), 0, bt, d.X * bf, Math.Min(95, bt + 8), "deal"); }
            g.hype = Math.Min(100, g.hype + 8);
            News.Add(Loc.T($"{p.GetName()} übernimmt das Publishing von „{g.GetNameSimple()}“ – Vorschuss {G.MoneyShort(d.X)}.", $"{p.GetName()} will publish \"{g.GetNameSimple()}\" – advance {G.MoneyShort(d.X)}."), News.Funding, G.PlayerId, true);
        }

        public static void ContributeDemand()
        {
            if (!Cfg.ProjectFinance.Value) return;
            foreach (var d in X.PubDeals.Where(x => x.Active)) Macro.Mul(d.GameId, 1 + d.MarketingBoost, Loc.T("Publisher", "Publisher"));
        }

        static void WeeklyDeals()
        {
            foreach (var d in X.PubDeals.Where(x => x.Active).ToList())
            {
                var g = G.Game(d.GameId);
                if (!g) { d.Active = false; continue; }
                if (g.inDevelopment) { d.LastUmsatz = g.umsatzTotal; continue; }
                d.Released = true;
                if (d.ReleaseWeek < 0) d.ReleaseWeek = G.Now;
                if (G.Now - d.ReleaseWeek >= 240 && d.Recouped >= d.Advance - 1)
                {
                    d.Active = false;
                    News.Add(Loc.T($"Der Publishing-Vertrag für „{g.GetNameSimple()}“ ist ausgelaufen – die Rechte liegen wieder voll bei dir.", $"The publishing deal for \"{g.GetNameSimple()}\" has expired – the rights are fully yours again."), News.Funding, G.PlayerId);
                    continue;
                }
                double rev = Math.Max(0, g.umsatzTotal - d.LastUmsatz);
                d.LastUmsatz = g.umsatzTotal;
                rev = Math.Max(0, rev - Stores.TakeUnclaimed(g.myID));   // Anteil vom Erlös nach Store-Gebühren
                if (rev <= 0)
                {
                    bool inCatalog = S.Catalog.TryGetValue(g.myID, out var e) && !e.Withdrawn;
                    if (!g.isOnMarket && !inCatalog) d.Active = false;
                    continue;
                }
                double pay = rev * d.PubShare;
                if (d.Recouped < d.Advance)
                {
                    double mine = rev - pay;
                    double rec = Math.Min(mine, d.Advance - d.Recouped);
                    d.Recouped += rec; pay += rec;
                    if (d.Recouped >= d.Advance - 1) News.Add(Loc.T($"„{g.GetNameSimple()}“ hat den Vorschuss eingespielt – ab jetzt fließt dein Anteil.", $"\"{g.GetNameSimple()}\" has recouped its advance – your share flows from now on."), News.Funding, G.PlayerId, true);
                }
                G.Pay(pay, Book.RevenueSharePaid, "pub.share");
                d.PaidOut += pay;
                Market.AddRev(d.PubId, pay);
            }
        }

        public static void Weekly()
        {
            if (S == null || !Cfg.ProjectFinance.Value) return;
            WeeklyCampaigns();
            WeeklyDeals();
        }

        /// <summary>Monatlich: Publisher melden sich gelegentlich von selbst für Spiele mit viel Hype.</summary>
        public static void Monthly()
        {
            if (S == null || !Cfg.ProjectFinance.Value) return;
            foreach (var g in PubCandidates().Where(x => x.hype >= 40).ToList())
            {
                if (X.PubOfferWeek.TryGetValue(g.myID, out int w) && G.Now - w < 24) continue;
                if (!G.Chance(0.12)) continue;
                RequestOffers(g);
                break;
            }
        }
    }
}
