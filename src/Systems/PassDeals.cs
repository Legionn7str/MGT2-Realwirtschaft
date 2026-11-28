using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Gamepass-Lizenzen für Spiele anderer Firmen: Day-One oder nachträglich, befristet oder unbegrenzt,
    /// bezahlt per Einmalzahlung, pro Spieler oder als monatliche Pauschale.
    /// </summary>
    public static class PassDeals
    {
        static ModState S => State.S;
        public const int OneTime = 0, PerPlayer = 1, MonthlyFee = 2;

        public static bool PassActive => G.Pass && G.Pass.gamePass_aktiv;

        public static string ModelName(int m) => m == OneTime ? Loc.T("Einmalzahlung", "One-time fee") : m == PerPlayer ? Loc.T("Pro Spieler", "Per player") : Loc.T("Monatliche Pauschale", "Monthly flat fee");

        public static bool HasActiveDeal(int gameId) => S != null && S.PassDeals.Any(d => d.GameId == gameId && d.Active && !d.PendingRelease);
        public static PassDeal DealFor(int gameId) => S?.PassDeals.FirstOrDefault(d => d.GameId == gameId && d.Active);

        static bool OwnIp(gameScript g)
        {
            try { return g.ownerID == G.PlayerId || g.IpFromTochterfirma() || g.IsMyGame(); } catch { return false; }
        }

        /// <summary>Spiele fremder Firmen, die für den Pass lizenziert werden können.</summary>
        public static IEnumerable<gameScript> Candidates()
        {
            foreach (var g in G.AllGames)
            {
                if (g.gameTyp != 0 || g.handy || g.arcade || g.freeware || g.typ_contractGame) continue;
                if (g.typ_addon || g.typ_addonStandalone || g.typ_mmoaddon || g.typ_bundle || g.typ_budget || g.typ_bundleAddon || g.typ_goty) continue;
                if (OwnIp(g) || g.inGamePass && !HasActiveDeal(g.myID)) continue;
                if (g.schublade || g.pubAngebot || g.auftragsspiel) continue;
                bool released = !g.inDevelopment && (g.isOnMarket || g.sellsTotal > 0);
                bool announced = g.inDevelopment && g.angekuendigt;
                if (!released && !announced) continue;
                yield return g;
            }
        }

        public static bool Refuses(gameScript g, out string why)
        {
            why = null;
            var p = G.Pub(g.publisherID >= 0 ? g.publisherID : g.developerID);
            if (p && p.ownPlatform) { why = Loc.T("Plattformhersteller geben ihre Spiele nicht in fremde Abos.", "Platform holders don't put their games into rival subscriptions."); return true; }
            if (p && p.relation < 5 && g.reviewTotal > 85) { why = Loc.T("Der Publisher hat kein Interesse (zu schlechte Beziehung).", "The publisher isn't interested (relationship too poor)."); return true; }
            return false;
        }

        /// <summary>Erwarteter normaler Umsatz des Spiels über die Laufzeit (ohne Pass).</summary>
        static double ExpectedRevenue(gameScript g, int weeks)
        {
            double unit = Econ.NetPerUnit(g, G.YearF);
            if (g.inDevelopment)
            {
                var p = G.Pub(g.developerID);
                double launch = Econ.RefBudget(g.gameSize) * (1.2 + g.hype / 100.0 * 2.5) * (0.6 + (p ? p.stars : 50) / 100.0);
                return launch * Math.Min(1, weeks / 48.0 + 0.4);
            }
            if (g.isOnMarket)
            {
                double w0 = 0; int n = 0;
                if (g.sellsPerWeek != null) for (int i = 0; i < Math.Min(4, g.sellsPerWeek.Length); i++) { w0 += Math.Max(0, g.sellsPerWeek[i]); n++; }
                w0 = n > 0 ? w0 / n : 0;
                double sum = 0, w = w0;
                for (int i = 0; i < weeks; i++) { sum += w; w *= 0.975; }
                return sum * unit + Catalog.EstimateWeekly(g) * unit * Math.Max(0, weeks - 48) * 0.5;
            }
            return Catalog.EstimateWeekly(g) * unit * weeks;
        }

        public static double Ask(gameScript g, int model, int months, out double perPlayerRate)
        {
            int weeks = months <= 0 ? 48 * 5 : months * 4;
            double rev = ExpectedRevenue(g, weeks);
            double cannibal = g.inDevelopment ? 0.55 : g.isOnMarket ? 0.45 : 0.3;
            double prestige = 0.6 + Math.Max(0, g.reviewTotal) / 100.0;
            var p = G.Pub(g.publisherID >= 0 ? g.publisherID : g.developerID);
            double rel = p ? 1 - p.relation / 100.0 * 0.15 : 1;
            double minFee = Econ.RefBudget(Math.Max(0, g.gameSize - 1)) * 0.05;
            double oneTime = Math.Max(minFee, rev * cannibal * prestige * rel);
            if (g.inDevelopment) oneTime *= 1.35;           // Day-One-Aufschlag
            if (months <= 0) oneTime *= 1.6;                // unbegrenzt
            oneTime *= Services.BidPremium(g);              // konkurrierende Abodienste bieten mit
            double expPlayersPerMonth = Math.Max(1000, (G.Pass ? G.Pass.gamePass_Abos : 0) * (0.02 + Math.Max(0, g.reviewTotal) / 100.0 * 0.06));
            int mEff = months <= 0 ? 60 : months;
            perPlayerRate = oneTime * 1.1 / (expPlayersPerMonth * mEff);
            if (model == OneTime) return oneTime;
            if (model == MonthlyFee) return oneTime * 1.15 / mEff;
            return perPlayerRate;
        }

        public static string Sign(gameScript g, int model, int months, double offeredPrice, out bool accepted)
        {
            accepted = false;
            if (!PassActive) return Loc.T("Du hast noch keinen aktiven Gamepass.", "You don't have an active game pass yet.");
            if (Refuses(g, out string why)) return why;
            double ask = Ask(g, model, months, out _);
            double ratio = offeredPrice / Math.Max(0.0001, ask);
            double p = 1 / (1 + Math.Exp(-(ratio - 0.93) / 0.07));
            if (!G.Chance(p))
            {
                var pub = G.Pub(g.publisherID); if (pub) pub.relation = Mathf.Clamp(pub.relation - 2, 0, 100);
                return Loc.T("Der Publisher lehnt dein Angebot ab.", "The publisher declines your offer.");
            }
            if (model == OneTime && !G.CanPay(offeredPrice)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            accepted = true;
            int pubId = g.publisherID >= 0 ? g.publisherID : g.developerID;
            var d = new PassDeal
            {
                Id = S.NextPassDealId++, GameId = g.myID, PubId = pubId, Model = model, Price = offeredPrice,
                StartWeek = G.Now, EndWeek = months > 0 ? G.Now + months * 4 : -1, DayOne = g.inDevelopment, PendingRelease = g.inDevelopment,
            };
            S.PassDeals.Add(d);
            if (model == OneTime) { G.Pay(offeredPrice, Book.PassLicenses, "pass.license"); d.PaidTotal += offeredPrice; Market.AddRev(pubId, offeredPrice); }
            if (!d.PendingRelease) Activate(d, g);
            News.Add(Loc.T($"Gamepass-Deal: „{g.GetNameSimple()}“ von {G.PubName(pubId)} kommt {(d.DayOne ? "zum Release " : "")}in {G.Pass.GetName()} ({ModelName(model)}, {(months > 0 ? months + " Monate" : "unbegrenzt")}).",
                           $"Game pass deal: \"{g.GetNameSimple()}\" by {G.PubName(pubId)} joins {G.Pass.GetName()}{(d.DayOne ? " on day one" : "")} ({ModelName(model)}, {(months > 0 ? months + " months" : "unlimited")})."), News.Pass, pubId, true);
            return Loc.T("Deal abgeschlossen!", "Deal signed!");
        }

        static void Activate(PassDeal d, gameScript g)
        {
            d.PendingRelease = false;
            G.Pass.GAMEPASS_AddGame(g, true);
            // Neuzugang steigert das Interesse am Pass
            double appeal = Math.Max(0, g.reviewTotal - 40) / 60.0 * (0.5 + g.hype / 200.0) * (1 + g.gameSize * 0.25);
            double age = g.inDevelopment || g.weeksOnMarket < 8 ? 1.0 : g.isOnMarket ? 0.6 : 0.3;
            S.PassInfo.Fresh += appeal * age * (d.DayOne ? 2.2 : 1.0);
        }

        public static void TryAddOwnGame(gameScript g)
        {
            if (!PassActive || !g || g.inGamePass) return;
            try { if (g.CanBeInGamePass()) { G.Pass.GAMEPASS_AddGame(g, true); S.PassInfo.Fresh += Math.Max(0, g.reviewTotal - 40) / 60.0 * 1.8; } } catch { }
        }

        public static void OnRelease(gameScript g)
        {
            foreach (var d in S.PassDeals.Where(x => x.Active && x.PendingRelease && x.GameId == g.myID).ToList())
            {
                Activate(d, g);
                News.Add(Loc.T($"„{g.GetNameSimple()}“ startet heute direkt im {G.Pass.GetName()}!", $"\"{g.GetNameSimple()}\" launches today straight into {G.Pass.GetName()}!"), News.Pass, d.PubId, true);
            }
            try { Subsidiaries.OnRelease(g); } catch { }
        }

        public static void End(PassDeal d, string reason)
        {
            if (!d.Active) return;
            d.Active = false;
            var g = G.Game(d.GameId);
            if (g && g.inGamePass && !OwnIp(g)) G.Pass.GAMEPASS_RemoveGame(g, true);
            S.PassInfo.Fresh -= 0.2;
            if (g) Services.OnTitleLeaves(g);
            News.Add(Loc.T($"„{(g ? g.GetNameSimple() : "?")}“ verlässt den {G.Pass?.GetName()} ({reason}).", $"\"{(g ? g.GetNameSimple() : "?")}\" leaves {G.Pass?.GetName()} ({reason})."), News.Pass, d.PubId, true);
        }

        /// <summary>Attraktivität der Bibliothek (0–100).</summary>
        public static double Attractiveness()
        {
            double sum = 0; int n = 0;
            foreach (var g in G.AllGames)
            {
                if (!g.inGamePass) continue;
                n++;
                double q = Math.Max(0, g.reviewTotal - 40) / 60.0;
                double fresh = g.isOnMarket ? 1.0 : 0.45;
                sum += q * fresh * (1 + g.gameSize * 0.2);
            }
            double a = 100 * (1 - Math.Exp(-sum / 12.0));
            a += Math.Min(15, S.PassInfo.Fresh * 4);
            return G.Clamp(a, 0, 100);
        }

        /// <summary>Wöchentlich (vor der Abo-Verteilung): Neuzugänge und Bibliotheksqualität ziehen Abonnenten an.</summary>
        public static void WeeklySubscriberEffect()
        {
            if (!PassActive || !Cfg.GamePassDeals.Value) return;
            var gp = G.Pass;
            double attr = Attractiveness();
            S.PassInfo.Attractiveness = attr;
            double pool = Math.Max(0, gp.gamePass_userGesamt - gp.gamePass_Abos);
            double rate = (attr - 45) / 100.0 * 0.0025 + S.PassInfo.Fresh * 0.0015;
            long extra = (long)(pool * rate);
            if (extra < 0) extra = Math.Max(extra, -(long)(gp.gamePass_Abos * 0.01));
            extra -= Services.CompetitionChurn(attr);
            gp.gamePass_AbosLetzteWoche += extra;
            S.PassInfo.ExtraSubsTotal += extra;
            S.PassInfo.Fresh *= 0.9;
        }

        public static void Weekly()
        {
            if (!Cfg.GamePassDeals.Value) return;
            foreach (var d in S.PassDeals.Where(x => x.Active).ToList())
            {
                var g = G.Game(d.GameId);
                if (!g) { d.Active = false; continue; }
                if (!PassActive) { if (!d.PendingRelease) End(d, Loc.T("Pass eingestellt", "pass discontinued")); continue; }
                if (d.EndWeek >= 0 && G.Now >= d.EndWeek) { End(d, Loc.T("Lizenz ausgelaufen", "license expired")); continue; }
                if (!d.PendingRelease)
                {
                    if (!g.inGamePass) G.Pass.GAMEPASS_AddGame(g, false);
                    d.LastPlayers = g.gamePassPlayer;
                    d.PlayersTotal += g.gamePassPlayer;
                }
            }
            if (G.Week == 1) S.PassInfo.AttrHist.Add((float)S.PassInfo.Attractiveness);
            if (S.PassInfo.AttrHist.Count > 60) S.PassInfo.AttrHist.RemoveAt(0);
        }

        /// <summary>Monatliche Abrechnung.</summary>
        public static void Monthly()
        {
            foreach (var d in S.PassDeals.Where(x => x.Active && !x.PendingRelease))
            {
                double cost = 0;
                if (d.Model == MonthlyFee) cost = d.Price;
                else if (d.Model == PerPlayer) { cost = d.Price * Math.Max(0, d.PlayersTotal) / 4.0; d.PlayersTotal = 0; }
                if (cost <= 0) continue;
                G.Pay(cost, Book.PassLicenses, "pass.license");
                d.PaidTotal += cost;
                Market.AddRev(d.PubId, cost);
            }
        }
    }
}
