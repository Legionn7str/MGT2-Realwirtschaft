using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Reviews, Embargos und Early Access (seit 1.7). Du legst fest, wann die Presse testen darf; Spieler vergeben eigene
    /// Wertungen (ab 2001, Steam-Nutzerreviews ab Ende 2013), die von Bugs, Preis, Mikrotransaktionen, Exklusivdeals und KI
    /// beeinflusst werden. Review-Bombing und Rückerstattungen (ab 2015) kosten Umsatz. Early Access (ab 2009, über Steam ab 2013)
    /// bringt Geld und Feedback in der Entwicklung, kann aber zur Falle werden.
    /// </summary>
    public static class Reviews
    {
        static ModState S => State.S;
        static MediaState M => State.S?.X?.Media;
        public static bool On => Cfg.ReviewsEA.Value && M != null;
        public static bool UserScoresExist => G.Year >= 2001;
        public static bool SteamReviews => G.YearF >= 2013.85;
        public static bool RefundsExist => G.YearF >= 2015.45;
        public static bool BombFilter => G.YearF >= 2019.2;
        public static bool EaPossible => G.Year >= 2009;
        public static bool SteamEa => G.YearF >= 2013.2;

        // ===================================================================== Embargo
        public static string EmbargoName(int e)
        {
            switch (e)
            {
                case 0: return Loc.T("Früh: Testmuster zwei Wochen vor Release", "Early: review copies two weeks before release");
                case 1: return Loc.T("Zum Release: Tests erscheinen am Launchtag", "At release: reviews go live on launch day");
                default: return Loc.T("Keine Testmuster: Tests erst nach dem Release", "No review copies: reviews only after release");
            }
        }

        public static int EmbargoOf(gameScript g) => g && M != null && M.EmbargoFor.TryGetValue(g.myID, out int e) ? e : M?.DefaultEmbargo ?? 1;
        public static void SetEmbargo(gameScript g, int e)
        {
            if (!g || M == null) return;
            e = G.Clamp(e, 0, 2);
            if (e == M.DefaultEmbargo) M.EmbargoFor.Remove(g.myID); else M.EmbargoFor[g.myID] = e;
        }

        public static GameReview Of(gameScript g) => g && M != null && M.Reviews.TryGetValue(g.myID, out var r) ? r : null;

        /// <summary>Angezeigte Nutzerwertung (mit laufendem Review-Bombing).</summary>
        public static double Shown(GameReview r) => r == null || r.User < 0 ? -1 : G.Clamp(r.User - (r.BombUntil >= G.Now ? r.BombDepth : 0), 1, 99);

        public static string Label(double u, double votes)
        {
            if (u < 0) return "–";
            bool many = votes >= 500;
            if (u >= 95 && many) return Loc.T("Äußerst positiv", "Overwhelmingly positive");
            if (u >= 80) return many ? Loc.T("Sehr positiv", "Very positive") : Loc.T("Positiv", "Positive");
            if (u >= 70) return Loc.T("Größtenteils positiv", "Mostly positive");
            if (u >= 40) return Loc.T("Ausgeglichen", "Mixed");
            if (u >= 20) return Loc.T("Größtenteils negativ", "Mostly negative");
            if (many && u < 10) return Loc.T("Äußerst negativ", "Overwhelmingly negative");
            return many ? Loc.T("Sehr negativ", "Very negative") : Loc.T("Negativ", "Negative");
        }

        // ===================================================================== Release
        public static void OnRelease(gameScript g)
        {
            if (!On || !g || !Catalog.IsMine(g)) return;
            if (g.typ_bundle || g.typ_bundleAddon || g.typ_goty) return;
            int rv = g.reviewTotal;
            var r = new GameReview { GameId = g.myID, ReleaseWeek = G.Now, Embargo = EmbargoOf(g), LastSells = g.sellsTotal };
            r.Keys = r.Embargo != 2;
            M.EmbargoFor.Remove(g.myID);
            var notes = new List<string>();
            double w = G.Year < 1995 ? 0.4 : 1;

            // ---- Embargo
            switch (r.Embargo)
            {
                case 0:
                    if (rv >= 75) { r.LaunchF = 1 + ((rv - 75) / 100.0 + 0.05) * w; Reputation.Change(0.5, null); notes.Add(Loc.T("frühe Tests treiben die Vorbestellungen", "early reviews drive pre-orders")); }
                    else if (rv < 60) { r.LaunchF = 1 - (0.1 + (60 - rv) / 200.0) * w; notes.Add(Loc.T("schlechte Tests schon vor dem Launch", "bad reviews before launch")); }
                    else r.LaunchF = 1.02;
                    r.LaunchUntil = G.Now + 4;
                    break;
                case 2:
                    if (rv < 60) { r.LaunchF = 1 + 0.08 * w; Reputation.Change(-3 * w, Loc.T($"Keine Testmuster für „{g.GetNameSimple()}“", $"No review copies for \"{g.GetNameSimple()}\"")); notes.Add(Loc.T("Käufer wussten nichts von den Schwächen", "buyers didn't know about the flaws")); }
                    else if (rv >= 75) { r.LaunchF = 1 - 0.07 * w; Reputation.Change(-0.5, null); notes.Add(Loc.T("ohne Testmuster fehlte der Rummel zum Start", "without review copies the launch lacked buzz")); }
                    else { r.LaunchF = 0.98; Reputation.Change(-1, null); }
                    r.LaunchUntil = G.Now + 2;
                    break;
                default:
                    r.LaunchF = rv < 55 ? 0.97 : 1; r.LaunchUntil = G.Now + 2;
                    break;
            }

            // ---- KI
            r.AiLvl = AiTools.LevelUsedFor(g);
            r.Ai = r.AiLvl > 0;
            if (r.Ai && !M.AiDisclose && G.Chance(AiTools.DiscoverChance(r.AiLvl)))
            {
                r.AiFound = true; M.AiScandalWeek = G.Now;
                Reputation.Change(-4, Loc.T($"Verschwiegene KI in „{g.GetNameSimple()}“", $"Undisclosed AI in \"{g.GetNameSimple()}\""));
                News.Add(Loc.T($"Skandal: Spieler entdecken nicht offengelegte KI-Inhalte in „{g.GetNameSimple()}“.", $"Scandal: players discover undisclosed AI content in \"{g.GetNameSimple()}\"."), News.Own, G.PlayerId, true);
            }
            AiTools.Forget(g.myID);

            // ---- Early Access
            if (M.EA.TryGetValue(g.myID, out var ea))
            {
                ea.Done = true; if (ea.EndWeek < 0) ea.EndWeek = G.Now;
                r.EaBonus = G.Clamp((ea.Mood - 60) / 4.0, -10, 8);
                double fans = GenreFans(g);
                r.Sat = G.Clamp(ea.Units / (ea.Units + fans * 0.02 + 30000), 0, 0.5);
                int months = Math.Max(1, (ea.EndWeek - ea.StartWeek) / 4);
                News.Add(Loc.T($"„{g.GetNameSimple()}“ verlässt nach {months} Monaten den Early Access ({G.Num(ea.Units)} Käufer, Stimmung {ea.Mood:0}).",
                               $"\"{g.GetNameSimple()}\" leaves early access after {months} months ({G.Num(ea.Units)} buyers, mood {ea.Mood:0})."), News.Own, G.PlayerId, true);
            }

            // ---- Nutzerwertung
            if (UserScoresExist)
            {
                r.User = UserScore(g, r, notes);
                // Review-Bombing
                string bomb = null;
                try
                {
                    if (g.inAppPurchase != null && g.inAppPurchase.Any(x => x) && g.gameTyp == 0 && G.Year >= 2013 && G.Chance(0.35)) bomb = Loc.T("Mikrotransaktionen im Vollpreisspiel", "microtransactions in a full-price game");
                }
                catch { }
                if (bomb == null && ExclusiveStore(g) && G.Chance(0.5)) bomb = Loc.T("Store-Exklusivität", "store exclusivity");
                if (bomb == null && r.AiFound) bomb = Loc.T("verschwiegene KI", "undisclosed AI");
                if (bomb == null && ea != null && ea.Mood < 30 && G.Chance(0.6)) bomb = Loc.T("enttäuschte Early-Access-Spieler", "disappointed early-access players");
                if (bomb == null && r.Embargo == 2 && rv < 55 && G.Chance(0.3)) bomb = Loc.T("das Verstecken vor der Presse", "hiding from the press");
                if (bomb != null && SteamReviews) Bomb(g, G.Rand(15, 35), UnityEngine.Random.Range(3, 9), bomb);
            }

            r.Notes = string.Join("; ", notes);
            M.Reviews[g.myID] = r;
            if (M.Reviews.Count > 400)
                foreach (var old in M.Reviews.Values.OrderBy(x => x.ReleaseWeek).Take(M.Reviews.Count - 400).ToList()) M.Reviews.Remove(old.GameId);
            if (r.User >= 0)
                News.Add(Loc.T($"Spielerwertung für „{g.GetNameSimple()}“: {r.User:0} % ({Label(r.User, 1000)}), Presse {rv} %.", $"Player rating for \"{g.GetNameSimple()}\": {r.User:0}% ({Label(r.User, 1000)}), press {rv}%."), News.Own, G.PlayerId, Math.Abs(r.User - rv) >= 15);
        }

        static double GenreFans(gameScript g) { try { return g.maingenre >= 0 ? G.Genres.genres_FANS[g.maingenre] : G.Genres.GetAmountFans() / 10.0; } catch { return 0; } }

        static bool ExclusiveStore(gameScript g)
        {
            if (!Stores.On || G.Year < 2019) return false;
            var gs = Stores.Get(g.myID, false);
            return gs != null && !string.IsNullOrEmpty(gs.Exclusive) && gs.Exclusive != "steam";
        }

        static double UserScore(gameScript g, GameReview r, List<string> notes)
        {
            double u = g.reviewTotal;
            double bugs = g.points_bugs;
            if (bugs > 80) { u -= Math.Min(25, (bugs - 80) / 8); if (bugs > 150) notes.Add(Loc.T("viele Bugs", "many bugs")); }
            try
            {
                if (g.verkaufspreis != null && g.verkaufspreis.Length > 0 && g.verkaufspreis[0] > Econ.RetailPrice(G.YearF) * 1.05 && g.reviewTotal < 75) { u -= 4; notes.Add(Loc.T("zu teuer", "too expensive")); }
                if (F2p.Applies(g)) u -= F2p.UserPenalty(g, notes);
                else if (g.inAppPurchase != null && g.inAppPurchase.Any(x => x))
                {
                    if (g.gameTyp == 0) { u -= G.Year >= 2008 ? 7 : 3; notes.Add(Loc.T("Mikrotransaktionen", "microtransactions")); }
                    else if (g.gameTyp == 2) u -= 2;
                }
            }
            catch { }
            if (ExclusiveStore(g)) { u -= 6; notes.Add(Loc.T("Store-Exklusivität", "store exclusivity")); }
            if (r.Ai && (M.AiDisclose || r.AiFound))
            {
                double b = AiTools.Backlash(G.YearF, r.AiLvl) * (r.AiFound ? 2 : 1);
                if (b > 0.5) { u -= b; notes.Add(Loc.T("KI-Einsatz", "AI use")); }
            }
            u += r.EaBonus;
            if (r.Embargo == 2 && g.reviewTotal < 60) u -= 4;
            u += (S.Rep.Trust - 60) / 8.0;
            if (g.typ_nachfolger && g.reviewTotal >= 80) u += 3;
            if (g.typ_remaster && g.reviewTotal < 70) u -= 3;
            u += G.Gauss() * 5;
            return G.Clamp(u, 3, 98);
        }

        /// <summary>Review-Bombing: senkt die angezeigte Nutzerwertung für einige Wochen. Ab 2019 filtert Steam einen Teil heraus.</summary>
        public static void Bomb(gameScript g, double depth, int weeks, string reason)
        {
            var r = Of(g); if (r == null || r.User < 0) return;
            if (BombFilter) depth *= 0.5;
            r.BombDepth = Math.Max(r.BombUntil >= G.Now ? r.BombDepth : 0, depth);
            r.BombUntil = Math.Max(r.BombUntil, G.Now + weeks);
            r.Bombs++;
            string filt = BombFilter ? Loc.T(" Steam markiert den Zeitraum als themenfremd.", " Steam flags the period as off-topic.") : "";
            News.Add(Loc.T($"Review-Bombing gegen „{g.GetNameSimple()}“ wegen {reason}: Nutzerwertung fällt auf {Shown(r):0} %.{filt}", $"Review bombing against \"{g.GetNameSimple()}\" over {reason}: user score drops to {Shown(r):0}%.{filt}"), News.Own, G.PlayerId, true);
        }

        // ===================================================================== Nachfrage
        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var r in M.Reviews.Values)
            {
                if (G.Now - r.ReleaseWeek > 300) continue;
                var g = G.Game(r.GameId); if (!g || !g.isOnMarket) continue;
                if (r.LaunchUntil >= G.Now && Math.Abs(r.LaunchF - 1) > 0.005) Macro.Mul(g.myID, r.LaunchF, Loc.T("Review-Embargo", "Review embargo"));
                int wk = G.Now - r.ReleaseWeek;
                if (r.Sat > 0 && wk < 12) Macro.Mul(g.myID, 1 - r.Sat * (1 - wk / 12.0), Loc.T("Early-Access-Käufer", "Early-access buyers"));
                double sh = Shown(r);
                if (sh >= 0)
                {
                    double wgt = SteamReviews ? 0.5 : 0.25;
                    double fade = Math.Max(0.35, 1 - wk / 150.0);
                    double f = 1 + (sh - g.reviewTotal) / 100.0 * wgt * fade + (sh - 60) / 400.0 * (SteamReviews ? 1 : 0.5);
                    f = G.Clamp(f, 0.7, 1.2);
                    if (Math.Abs(f - 1) > 0.01) Macro.Mul(g.myID, f, Loc.T("Nutzerwertungen", "User reviews"));
                }
            }
        }

        // ===================================================================== Woche
        public static void Weekly()
        {
            if (!On) return;
            foreach (var r in M.Reviews.Values)
            {
                if (G.Now - r.ReleaseWeek > 300) continue;
                var g = G.Game(r.GameId); if (!g) continue;
                long delta = Math.Max(0, g.sellsTotal - r.LastSells);
                r.LastSells = g.sellsTotal;
                if (!g.isOnMarket) continue;
                r.Votes += delta * (SteamReviews ? 0.012 : 0.003);
                if (r.User >= 0 && r.User < g.reviewTotal - 5) r.User += 0.03;                 // Patches und Zeit versöhnen
                // Rückerstattungen (Steam-Richtlinie seit Juni 2015)
                int wk = G.Now - r.ReleaseWeek;
                if (RefundsExist && wk < 8 && delta > 0 && g.publisherID == G.PlayerId)
                {
                    double sh = Shown(r);
                    double rate = 0.015 + (g.points_bugs > 150 ? 0.03 : g.points_bugs > 80 ? 0.012 : 0) + (sh >= 0 && sh < 40 ? 0.04 : sh >= 0 && sh < 55 ? 0.015 : 0) + (r.BombUntil >= G.Now ? 0.01 : 0);
                    double rev = 0;
                    if (Stores.On) { var gs = Stores.Get(g.myID, false); if (gs != null) rev = gs.LastWeekRevenue * 0.7; }
                    else rev = delta * Econ.NetPerUnit(g, G.YearF) * 0.35;
                    double refund = rev * rate;
                    if (refund > 1)
                    {
                        G.Pay(refund, Book.Fees, "review.refund");
                        r.Refunds += refund; M.RefundsYear += refund; M.RefundsTotal += refund;
                    }
                }
            }
            EaWeekly();
        }

        public static void YearStart() { if (M != null) M.RefundsYear = 0; }

        // ===================================================================== Early Access
        public static bool OnPc(gameScript g)
        {
            try { if (g.gamePlatformScript == null) return false; foreach (var p in g.gamePlatformScript) if (p && p.typ == 0) return true; } catch { }
            return false;
        }

        public static string CanStartEa(gameScript g)
        {
            if (!On) return Loc.T("Reviews & Early Access sind in diesem Spielstand aus.", "Reviews & early access are off in this save.");
            if (!EaPossible) return Loc.T("Early Access gibt es erst ab 2009 (Alphas wie Minecraft), über Steam ab 2013.", "Early access only exists from 2009 (alphas like Minecraft), on Steam from 2013.");
            if (!g || !g.inDevelopment || g.developerID != G.PlayerId || g.schublade) return Loc.T("Nur eigene Spiele in Entwicklung.", "Only your own games in development.");
            if (g.auftragsspiel || g.pubAngebot || (g.publisherID >= 0 && g.publisherID != G.PlayerId)) return Loc.T("Nur Spiele, die du selbst veröffentlichst.", "Only games you self-publish.");
            if (g.typ_addon || g.typ_addonStandalone || g.typ_bundle || g.typ_bundleAddon || g.typ_goty || g.typ_mmoaddon || g.typ_budget) return Loc.T("Nur Vollversionen.", "Full games only.");
            if (g.handy || g.arcade || !OnPc(g)) return Loc.T("Early Access braucht eine PC-Version.", "Early access needs a PC version.");
            if (M.EA.ContainsKey(g.myID)) return Loc.T("Das Spiel war schon im Early Access.", "This game has already been in early access.");
            if (g.GetProzentGesamt() < 35) return Loc.T("Mindestens 35 % Entwicklungsfortschritt nötig.", "At least 35% development progress needed.");
            return null;
        }

        public static double EaBasePrice(gameScript g)
        {
            double[] f = { 0.3, 0.45, 0.65, 0.85, 1, 1, 1 };
            return Econ.RetailPrice(G.YearF) * f[G.Clamp(g.gameSize, 0, 6)];
        }

        public static double CommunityWeekly(int level) => level * 2 * Econ.AvgWage(G.YearF) / 52.0;

        public static string StartEa(gameScript g, double pricePct, int community)
        {
            string why = CanStartEa(g); if (why != null) return why;
            var ea = new EarlyAccess { GameId = g.myID, StartWeek = G.Now, PricePct = G.Clamp(pricePct, 0.3, 1), Community = G.Clamp(community, 0, 2), Name = g.GetNameSimple(), LastProg = g.GetProzentGesamt() };
            M.EA[g.myID] = ea;
            if (Fairs.On && !Fairs.IsAnnounced(g)) Fairs.Announce(g, 0, "Early Access", false);
            g.AddHype(SteamEa ? 6 : 3); if (g.hype > 100) g.hype = 100;
            string where = SteamEa ? "Steam Early Access" : Loc.T("die eigene Website", "its own website");
            News.Add(Loc.T($"„{g.GetNameSimple()}“ startet im Early Access über {where} ({G.Money0(EaBasePrice(g) * ea.PricePct)}).", $"\"{g.GetNameSimple()}\" launches in early access via {where} ({G.Money0(EaBasePrice(g) * ea.PricePct)})."), News.Own, G.PlayerId, true);
            return null;
        }

        public static void SetEa(EarlyAccess ea, double pricePct, int community)
        {
            if (ea == null || ea.Done) return;
            if (pricePct > ea.PricePct + 0.05) ea.Mood = G.Clamp(ea.Mood - 6, 0, 100);
            ea.PricePct = G.Clamp(pricePct, 0.3, 1);
            ea.Community = G.Clamp(community, 0, 2);
        }

        public static void StopEa(EarlyAccess ea)
        {
            if (ea == null || ea.Done) return;
            ea.Done = true; ea.EndWeek = G.Now;
            ea.Mood = G.Clamp(ea.Mood - 25, 0, 100);
            Reputation.Change(-3, Loc.T($"Early Access von „{ea.Name}“ abgebrochen", $"Early access of \"{ea.Name}\" cancelled"));
            News.Add(Loc.T($"Verkauf im Early Access von „{ea.Name}“ gestoppt. Bisherige Käufer sind verärgert.", $"Early-access sales of \"{ea.Name}\" stopped. Existing buyers are annoyed."), News.Own, G.PlayerId, true);
        }

        static void EaWeekly()
        {
            foreach (var ea in M.EA.Values.Where(e => !e.Done).ToList())
            {
                var g = G.Game(ea.GameId);
                if (!g) { ea.Done = true; continue; }
                if (!g.inDevelopment) { ea.Done = true; if (ea.EndWeek < 0) ea.EndWeek = G.Now; continue; }
                int weeks = G.Now - ea.StartWeek;
                double reach = SteamEa ? 1 : 0.25;
                double fans = GenreFans(g);
                double ipBonus = 0;
                try { if (g.mainIP >= 0 && g.mainIP != g.myID) { var m = G.Game(g.mainIP); if (m) ipBonus = m.ipPunkte * 4; } } catch { }
                double decay = weeks < 4 ? 1.6 : Math.Max(0.25, 1 - weeks / 150.0);
                double units = (fans * 0.004 + g.hype * 120 + ipBonus) * reach * (1.4 - ea.PricePct) * (0.5 + ea.Mood / 100.0) * decay * G.Rand(0.8, 1.2);
                units = Math.Max(0, Math.Round(units));
                double price = EaBasePrice(g) * ea.PricePct;
                double rev = units * price;
                if (rev > 0)
                {
                    G.EarnGame(rev, 3, "ea.sales");
                    double cut = rev * (SteamEa ? 0.3 : 0.05);
                    G.Pay(cut, Book.Fees, SteamEa ? "store.cut" : "store.direct");
                    ea.Units += units; ea.Revenue += rev; M.EaRevenueTotal += rev;
                }
                double cc = CommunityWeekly(ea.Community);
                if (cc > 0) G.Pay(cc, Book.MiscExpense, "ea.community");
                // Feedback der Spieler
                double cap = Math.Max(1, g.devPointsStart_Gesamt) * 0.15;
                if (ea.Points < cap)
                {
                    double pts = Math.Max(1, g.devPointsStart_Gesamt) * 0.0025 * (0.5 + ea.Community * 0.5) * (ea.Mood / 60.0) * Math.Min(1, units / 2000.0 + 0.3);
                    pts = Math.Min(pts, cap - ea.Points);
                    g.points_gameplay += (float)(pts * 0.4); g.points_grafik += (float)(pts * 0.2);
                    g.points_sound += (float)(pts * 0.1); g.points_technik += (float)(pts * 0.3);
                    ea.Points += pts;
                }
                float b = Mathf.Min(g.points_bugs, g.points_bugs * 0.03f * (1 + ea.Community));
                g.points_bugs -= b;
                ea.Feedback += units * 0.02;
                // Stimmung
                double prog = g.GetProzentGesamt();
                double dProg = prog - ea.LastProg; ea.LastProg = prog;
                double dm = (dProg > 0.4 ? 0.4 : dProg > 0.1 ? 0.1 : -0.3) + ea.Community * 0.15 - (ea.PricePct > 0.9 ? 0.15 : 0) - (weeks > 52 ? 0.15 : 0) - (weeks > 104 ? 0.4 : 0) + (60 - ea.Mood) * 0.01;
                ea.Mood = G.Clamp(ea.Mood + dm, 0, 100);
                g.AddHype((float)(ea.Community * 0.1 + (ea.Mood - 50) / 100.0));
                if (g.hype > 100) g.hype = 100; if (g.hype < 0) g.hype = 0;
                if (weeks >= 104 && !ea.Trap)
                {
                    ea.Trap = true;
                    Reputation.Change(-2, Loc.T($"„{ea.Name}“ hängt im Early Access fest", $"\"{ea.Name}\" stuck in early access"));
                    News.Add(Loc.T($"Seit zwei Jahren im Early Access: Spieler werfen dir vor, „{ea.Name}“ nie fertigzustellen.", $"Two years in early access: players accuse you of never finishing \"{ea.Name}\"."), News.Own, G.PlayerId, true);
                }
                else if (ea.Mood < 25 && G.Chance(0.03))
                    News.Add(Loc.T($"Early-Access-Spieler von „{ea.Name}“ werden ungeduldig (Stimmung {ea.Mood:0}).", $"Early-access players of \"{ea.Name}\" are getting impatient (mood {ea.Mood:0})."), News.Own, G.PlayerId);
            }
        }
    }
}
