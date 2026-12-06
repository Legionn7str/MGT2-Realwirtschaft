using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Katalog (Backlist): Spiele, die aus dem Kerngeschäft fallen, verkaufen langfristig weiter.
    /// Dazu: Preisstufen, Sale-Aktionen, Comeback-Updates und das Kundenvertrauen.
    /// </summary>
    public static class Catalog
    {
        static ModState S => State.S;
        public static bool InSellGame;

        public static readonly string[] TierNames = { "Vollpreis|Full price", "Reduziert|Reduced", "Budget|Budget" };
        static readonly double[] TierUnits = { 1.0, 1.6, 2.6 };
        static readonly double[] TierPrice = { 1.0, 0.6, 0.3 };
        public static readonly string[] ScopeNames = { "Patch-Paket|Patch bundle", "Großes Update|Major update", "Komplette Überarbeitung (2.0)|Complete overhaul (2.0)" };

        public static void RegisterHandlers()
        {
            Decisions.Register("shitstorm", OnShitstorm);
        }

        static bool Eligible(gameScript g)
        {
            if (g.typ_bundle || g.typ_bundleAddon || g.typ_budget || g.typ_goty || g.freeware || g.arcade || g.typ_contractGame) return false;
            if (g.gameTyp != 0) return false; // MMO/F2P: Server abgeschaltet
            if (g.sellsTotal <= 0 || g.inDevelopment) return false;
            return true;
        }

        public static bool IsMine(gameScript g)
        {
            try { return g.IsMyGame() || g.ownerID == G.PlayerId; } catch { return false; }
        }

        public static void OnRemoveFromMarket(gameScript g)
        {
            if (!Cfg.Catalog.Value || S.Catalog.ContainsKey(g.myID) || !Eligible(g)) return;
            bool mine = IsMine(g);
            if (!mine && !Cfg.CatalogNpc.Value) return;
            if (mine && !InSellGame)
            {
                // Manuell vom Markt genommen
                if (S.Tracks.TryGetValue(g.myID, out var t) && G.Now - t.ReleaseWeek < 26 && g.reviewTotal < 60)
                    Reputation.Change(-4, Loc.T($"„{g.GetNameSimple()}“ kurz nach Release zurückgezogen", $"\"{g.GetNameSimple()}\" pulled shortly after release"));
                S.Catalog[g.myID] = NewEntry(g, false);
                S.Catalog[g.myID].Withdrawn = true;
                return;
            }
            var e = NewEntry(g, !mine);
            S.Catalog[g.myID] = e;
            if (mine) News.Add(Loc.T($"„{g.GetNameSimple()}“ fällt aus dem Kerngeschäft und wechselt in den Katalog.", $"\"{g.GetNameSimple()}\" leaves the front catalogue and moves to the back catalogue."), News.Catalog, G.PlayerId, true);
        }

        static CatalogEntry NewEntry(gameScript g, bool npc)
        {
            var e = new CatalogEntry { GameId = g.myID, SinceWeek = G.Now, Npc = npc, PriceTier = npc ? UnityEngine.Random.Range(0, 3) : 1 };
            e.BaseRate = BaseRate(g);
            long price = 0;
            try { price = g.digitalVersion && g.verkaufspreis[3] > 0 ? g.verkaufspreis[3] : g.verkaufspreis[0]; } catch { }
            if (npc || price <= 0) price = (long)Econ.RetailPrice(g.date_year > 0 ? g.date_year : G.Year);
            e.PriceBase = price;
            return e;
        }

        public static double BaseRateOf(gameScript g) => BaseRate(g);

        /// <summary>Neuauflage (seit 1.13): Das Spiel wechselt als eigenes Katalogspiel zu dir, läuft auf heutigen Plattformen und startet mit Rückenwind.</summary>
        public static CatalogEntry Rerelease(gameScript g, int boostWeeks, double boost)
        {
            if (!S.Catalog.TryGetValue(g.myID, out var e)) { e = NewEntry(g, false); S.Catalog[g.myID] = e; }
            e.Npc = false; e.Withdrawn = false; e.Rerelease = true;
            e.SinceWeek = G.Now; e.PriceTier = 1;
            e.BaseRate = Math.Max(e.BaseRate, BaseRate(g));
            e.PriceBase = (long)Econ.RetailPrice(G.Year);
            e.BoostUntil = G.Now + boostWeeks; e.BoostFactor = boost;
            return e;
        }

        static double BaseRate(gameScript g)
        {
            double q = 0.3 + Math.Pow(Math.Max(0, g.reviewTotal) / 100.0, 1.5) * 1.2;
            return g.sellsTotal * 0.0008 * q;
        }

        /// <summary>Geschätzte Wochenverkäufe (für Gamepass-Preise).</summary>
        public static double EstimateWeekly(gameScript g)
        {
            if (S != null && S.Catalog.TryGetValue(g.myID, out var e) && !e.Withdrawn) return Math.Max(e.LastUnits, 1);
            double years = Math.Max(0, (G.YearF - (g.date_year + g.date_month / 12.0)));
            double hl = 1.0 + Math.Max(0, g.reviewTotal) / 100.0 * 3.0;
            return BaseRate(g) * Math.Pow(0.5, Math.Max(0, years - 1.5) / hl);
        }

        public static double PriceNow(CatalogEntry e)
        {
            double p = e.PriceBase * TierPrice[Mathf.Clamp(e.PriceTier, 0, 2)];
            if (e.SaleUntil >= G.Now) p *= 1 - e.SaleDiscount;
            return p;
        }

        public static void Weekly()
        {
            if (!Cfg.Catalog.Value) return;
            RetireDeadGames();
            bool summer = G.Month == 7, winter = G.Month == 12;
            var dead = new List<int>();
            foreach (var e in S.Catalog.Values)
            {
                if (e.Withdrawn) continue;
                var g = G.Game(e.GameId);
                if (!g) { dead.Add(e.GameId); continue; }
                if (g.isOnMarket || g.inDevelopment) continue;
                double age = (G.Now - e.SinceWeek) / 48.0;
                double hl = 1.0 + Math.Max(0, g.reviewTotal) / 100.0 * 3.0;
                double decay = Math.Pow(0.5, age / hl);
                double alive = e.Rerelease ? 1.0 : PlatformFactor(g);
                int tier = Mathf.Clamp(e.PriceTier, 0, 2);
                double units = e.BaseRate * decay * alive * TierUnits[tier];
                if (e.SaleUntil >= G.Now) units *= 2 + e.SaleDiscount * 8;
                if (summer || winter) units *= 1.5;
                if (e.BoostUntil >= G.Now) units *= e.BoostFactor;
                bool mine = !e.Npc;
                if (mine) units *= 0.7 + S.Rep.Trust / 100.0 * 0.5;
                if (g.inGamePass) units *= 0.55;
                units *= Cfg.CatalogSalesScale.Value * G.Rand(0.85, 1.15);
                units *= Macro.SellFactor(g);   // Konjunktur, Deals, Seasons, Jugendschutz …
                long u = (long)Math.Floor(units);
                if (G.Rand(0, 1) < units - u) u++;
                if (u <= 0)
                {
                    e.LastUnits = 0; e.LastRevenue = 0;
                    if (e.Npc && age > 6 && e.BaseRate * decay < 0.5) e.Withdrawn = true;
                    continue;
                }
                double price = PriceNow(e);
                double net = price * G.Lerp(0.55, 0.7, (G.YearF - 2000) / 20.0);
                double rev = u * net;
                g.sellsTotal += u;
                g.umsatzTotal += (long)rev;
                if (S.Tracks.TryGetValue(g.myID, out var t)) t.LastSells += u;
                if (mine)
                {
                    if (g.publisherID == G.PlayerId)
                    {
                        G.EarnGame(rev, 3, "catalog.rev");
                        try { g.PayGewinnbeteiligung((long)rev); } catch { }
                    }
                    else
                    {
                        var pub = G.Pub(g.publisherID);
                        double share = pub ? pub.GetShare() : 10;
                        double mineRev = u * share;
                        G.EarnGame(mineRev, 3, "catalog.rev");
                        Market.AddRev(g.publisherID, Math.Max(0, rev - mineRev));
                    }
                }
                else
                {
                    int pubId = g.publisherID >= 0 ? g.publisherID : g.developerID;
                    if (pubId == g.developerID) Market.AddRev(pubId, rev);
                    else { Market.AddRev(pubId, rev * 0.85); Market.AddRev(g.developerID, rev * 0.15); }
                    Funding.OnGameRevenue(g, rev);
                }
                e.Units += u; e.Revenue += rev; e.LastUnits = u; e.LastRevenue = rev; e.MonthAcc += rev;
            }
            foreach (var id in dead) S.Catalog.Remove(id);
            UpdateProjects();
        }

        /// <summary>Eigene Spiele, die seit Wochen nichts mehr verkaufen, wechseln automatisch in den Katalog.</summary>
        static void RetireDeadGames()
        {
            foreach (var g in G.AllGames.ToList())
            {
                if (!g.isOnMarket || g.inDevelopment || g.weeksOnMarket < 30 || g.releaseDate > 0) continue;
                if (!IsMine(g) || g.publisherID != G.PlayerId || !Eligible(g) || g.abonnements > 0 || g.vorbestellungen > 0) continue;
                if (g.sellsPerWeek == null || g.sellsPerWeek.Length < 4) continue;
                bool dead = true;
                for (int i = 0; i < 4; i++) if (g.sellsPerWeek[i] > 0) { dead = false; break; }
                if (!dead) continue;
                InSellGame = true;
                try { g.RemoveFromMarket(); }
                catch (Exception e) { Plugin.Err("RetireDeadGames", e); }
                finally { InSellGame = false; }
            }
        }

        static double PlatformFactor(gameScript g)
        {
            bool anyAlive = false, pc = false;
            try
            {
                g.FindMyPlatforms();
                for (int i = 0; i < g.gamePlatformScript.Length; i++)
                {
                    var p = g.gamePlatformScript[i]; if (!p) continue;
                    if (!p.vomMarktGenommen) anyAlive = true;
                    if (p.typ == 0) pc = true;
                }
            }
            catch { return 0.5; }
            if (anyAlive) return 1.0;
            return pc ? 0.6 : 0.12;
        }

        public static void Monthly()
        {
            foreach (var e in S.Catalog.Values)
            {
                e.RevMonths[e.Ring] = e.MonthAcc; e.Ring = (e.Ring + 1) % 12; e.MonthAcc = 0;
            }
        }

        public static void SetTier(CatalogEntry e, int tier)
        {
            int old = e.PriceTier;
            e.PriceTier = Mathf.Clamp(tier, 0, 2);
            if (e.PriceTier > old) Reputation.Change(0.3, null);
        }

        public static string StartSale(CatalogEntry e, double discount, int weeks)
        {
            if (e.SaleUntil >= G.Now) return Loc.T("Es läuft bereits ein Sale.", "A sale is already running.");
            e.SaleDiscount = G.Clamp(discount, 0.1, 0.9);
            e.SaleUntil = G.Now + Math.Max(1, weeks) - 1;
            G.Pay(5000 * Econ.Cpi(), Book.MiscExpense, "catalog.sale");
            return null;
        }

        public static void Withdraw(CatalogEntry e, bool withdraw) { e.Withdrawn = withdraw; }

        /// <summary>Fortsetzungen/Remaster beleben die Vorgänger im Katalog.</summary>
        public static void OnRelease(gameScript g)
        {
            if (g.typ_nachfolger || g.typ_remaster || g.typ_spinoff)
            {
                foreach (var e in S.Catalog.Values)
                {
                    var og = G.Game(e.GameId);
                    if (!og || og.mainIP != g.mainIP || og.myID == g.myID) continue;
                    e.BoostUntil = G.Now + 8;
                    e.BoostFactor = g.typ_remaster ? 1.5 : 2.5;
                }
            }
            if (IsMine(g)) Reputation.OnPlayerRelease(g);
        }

        // =================================================================== Comeback-Updates
        static readonly double[] ScopeCost = { 0.05, 0.2, 0.45 };
        static readonly double[] ScopeTime = { 0.1, 0.3, 0.6 };

        public static double UpdateCost(gameScript g, int scope)
        {
            double basis = Math.Max(g.costs_entwicklung, Econ.RefBudget(g.gameSize) * 0.5);
            return basis * ScopeCost[Mathf.Clamp(scope, 0, 2)];
        }
        public static int UpdateWeeks(gameScript g, int scope) => Math.Max(2, (int)(Econ.RefWeeks(g.gameSize) * ScopeTime[Mathf.Clamp(scope, 0, 2)]));

        public static IEnumerable<gameScript> UpdatableGames() => G.AllGames.Where(g => IsMine(g) && !g.inDevelopment && g.sellsTotal > 0 && g.gameTyp == 0 && !g.typ_bundle && !g.typ_bundleAddon && !g.typ_budget && !g.typ_goty);

        public static string StartUpdate(gameScript g, int scope)
        {
            if (S.Updates.Any(u => u.GameId == g.myID && !u.Done)) return Loc.T("Für dieses Spiel läuft schon ein Update.", "An update is already running for this game.");
            double cost = UpdateCost(g, scope);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(cost, 4, "catalog.update");
            var u = new UpdateProject { Id = S.NextUpdateId++, GameId = g.myID, Scope = scope, Cost = cost, StartWeek = G.Now, Weeks = UpdateWeeks(g, scope) };
            S.Updates.Add(u);
            News.Add(Loc.T($"Arbeit an „{L(ScopeNames[scope])}“ für „{g.GetNameSimple()}“ begonnen ({G.Weeks(u.Weeks)}).", $"Work on \"{L(ScopeNames[scope])}\" for \"{g.GetNameSimple()}\" started ({G.Weeks(u.Weeks)})."), News.Catalog, G.PlayerId, true);
            return null;
        }

        static string L(string pair) => Subsidiaries.L(pair);

        static void UpdateProjects()
        {
            foreach (var u in S.Updates.Where(x => !x.Done).ToList())
            {
                if (G.Now - u.StartWeek < u.Weeks) continue;
                u.Done = true;
                var g = G.Game(u.GameId); if (!g) continue;
                double studio = 0.5; try { studio = Math.Min(1, G.M.GetStudioLevel(G.M.studioPoints) / 10.0); } catch { }
                double p = 0.6 + studio * 0.25 + u.Scope * 0.03;
                u.Success = G.Chance(p);
                double[] userBoost = { 0.10, 0.30, 0.60 };
                double[] hype = { 5, 15, 30 };
                double[] rep = { 2, 5, 10 };
                double mult = u.Success ? 1 : 0.35;
                int total = g.userPositiv + g.userNegativ;
                int shift = (int)(g.userNegativ * userBoost[u.Scope] * mult);
                g.userNegativ -= shift; g.userPositiv += shift + (int)(total * 0.05 * mult);
                g.points_bugs = 0; g.points_bugsInvis = 0;
                g.AddHype((float)(hype[u.Scope] * mult));
                if (u.Scope == 2 && u.Success)
                {
                    int old = g.reviewTotal;
                    g.reviewTotal = Mathf.Clamp(g.reviewTotal + Mathf.RoundToInt((float)Math.Max(0, (88 - g.reviewTotal) * 0.35)), 0, 100);
                    u.Result = Loc.T($"Neubewertung: {old} % → {g.reviewTotal} %", $"Re-review: {old}% → {g.reviewTotal}%");
                }
                bool wasBad = g.reviewTotal < 65;
                Reputation.Change(rep[u.Scope] * mult * (wasBad ? 1.5 : 1), null);
                if (S.Tracks.TryGetValue(g.myID, out var t) && t.FixDeadline >= 0 && !t.FixDelivered) { t.FixDelivered = true; Reputation.Change(6, Loc.T("Versprochenes Update geliefert", "Promised update delivered")); }
                g.amountUpdates++;
                if (g.isOnMarket) g.bonusSellsUpdates += (float)(new[] { 2.0, 6.0, 12.0 }[u.Scope] * mult);
                else
                {
                    if (!S.Catalog.TryGetValue(g.myID, out var e)) { e = NewEntry(g, false); S.Catalog[g.myID] = e; }
                    e.Withdrawn = false;
                    e.BaseRate = Math.Max(e.BaseRate, BaseRate(g) * (0.5 + u.Scope * 0.4));
                    e.BoostUntil = G.Now + 12; e.BoostFactor = new[] { 1.5, 2.5, 4.0 }[u.Scope] * (u.Success ? 1 : 0.6);
                }
                if (string.IsNullOrEmpty(u.Result)) u.Result = u.Success ? Loc.T("Fans sind begeistert", "Fans are delighted") : Loc.T("Gemischte Reaktionen", "Mixed reactions");
                News.Add(Loc.T($"„{L(ScopeNames[u.Scope])}“ für „{g.GetNameSimple()}“ veröffentlicht: {u.Result}.", $"\"{L(ScopeNames[u.Scope])}\" for \"{g.GetNameSimple()}\" released: {u.Result}."), News.Catalog, G.PlayerId, true);
            }
        }

        // =================================================================== Shitstorm
        static void OnShitstorm(Decision d, int opt)
        {
            var g = G.Game(d.A); if (!g) return;
            if (!S.Tracks.TryGetValue(g.myID, out var t)) return;
            t.Response = opt;
            switch (opt)
            {
                case 0:
                    t.FixDeadline = G.Now + 24;
                    Reputation.Change(-1, null);
                    break;
                case 1:
                    double cost = t.FirstMonthUnits * Math.Max(1, g.verkaufspreis[0]) * 0.25;
                    G.Pay(cost, Book.MiscExpense, "shitstorm");
                    Reputation.Change(4, Loc.T("Rückerstattungen angeboten", "Refunds offered"));
                    break;
                case 2:
                    for (int i = 0; i < g.verkaufspreis.Length; i++) g.verkaufspreis[i] = Mathf.Max(1, Mathf.RoundToInt(g.verkaufspreis[i] * 0.7f));
                    Reputation.Change(1, null);
                    break;
                default:
                    Reputation.Change(-8, Loc.T($"Kritik an „{g.GetNameSimple()}“ ignoriert", $"Criticism of \"{g.GetNameSimple()}\" ignored"));
                    break;
            }
        }
    }

    /// <summary>Kundenvertrauen in die Spielerfirma (0–100).</summary>
    public static class Reputation
    {
        static ModState S => State.S;

        public static void Change(double delta, string reason)
        {
            var r = S.Rep;
            if (delta < 0) delta *= 1 - Departments.ReputationDamping();   // Konzern-PR fängt einen Teil ab
            r.Trust = G.Clamp(r.Trust + delta, 0, 100);
            if (!string.IsNullOrEmpty(reason))
            {
                r.Log.Add(G.MonthYear(G.Now) + ": " + reason + " (" + (delta >= 0 ? "+" : "") + delta.ToString("0") + ")");
                if (r.Log.Count > 40) r.Log.RemoveAt(0);
            }
        }

        public static double HypeFactor => 0.75 + S.Rep.Trust / 200.0;

        public static void OnPlayerRelease(gameScript g)
        {
            if (g.typ_addon || g.typ_bundle || g.typ_budget || g.typ_bundleAddon || g.typ_goty) return;
            int r = g.reviewTotal;
            Change((r - 65) * 0.06, null);
            g.hype = Mathf.Clamp((float)(g.hype * HypeFactor), 0, 100);
            try
            {
                if (g.inAppPurchase != null && g.inAppPurchase.Any(x => x) && g.gameTyp == 0) Change(-1.5, Loc.T($"Mikrotransaktionen in „{g.GetNameSimple()}“", $"Microtransactions in \"{g.GetNameSimple()}\""));
                if (r < 60 && g.verkaufspreis[0] > Econ.RetailPrice(G.YearF) * 1.05) Change(-2, Loc.T($"Vollpreis für schwaches Spiel „{g.GetNameSimple()}“", $"Full price for weak game \"{g.GetNameSimple()}\""));
            }
            catch { }
            if (r < 50 || (r < 60 && g.points_bugs > 150))
            {
                if (!S.Tracks.TryGetValue(g.myID, out var t)) return;
                if (S.Decisions.Any(x => x.Type == "shitstorm")) return;
                t.ShitstormWeek = G.Now;
                var d = Decisions.Push("shitstorm", Loc.T("Shitstorm!", "Backlash!"),
                    Loc.T($"Spieler sind enttäuscht von „{g.GetNameSimple()}“ (Wertung {r} %). Foren und Presse sind voller Kritik. Wie reagierst du?",
                          $"Players are disappointed by \"{g.GetNameSimple()}\" (rating {r}%). Forums and press are full of criticism. How do you respond?"),
                    Loc.T("Entschuldigen und großes Update versprechen (24 Wochen)", "Apologise and promise a major update (24 weeks)"),
                    Loc.T("Rückerstattungen anbieten", "Offer refunds"),
                    Loc.T("Preis um 30 % senken", "Cut price by 30%"),
                    Loc.T("Ignorieren", "Ignore it"));
                d.A = g.myID;
            }
        }

        public static void Weekly()
        {
            var r = S.Rep;
            r.Trust += (60 - r.Trust) * 0.004;
            foreach (var kv in S.Tracks)
            {
                var t = kv.Value;
                if (t.FixDeadline >= 0 && !t.FixDelivered && G.Now > t.FixDeadline)
                {
                    t.FixDeadline = -1;
                    var g = G.Game(kv.Key);
                    Change(-10, Loc.T($"Versprochenes Update für „{(g ? g.GetNameSimple() : "?")}“ nicht geliefert", $"Promised update for \"{(g ? g.GetNameSimple() : "?")}\" not delivered"));
                    News.Add(Loc.T("Fans sind wütend: Das versprochene Update kam nie.", "Fans are furious: the promised update never came."), News.Own, G.PlayerId, true);
                }
            }
            if (G.Week == 1) { r.Hist.Add((float)r.Trust); if (r.Hist.Count > 120) r.Hist.RemoveAt(0); }
        }
    }
}
