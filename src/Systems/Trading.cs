using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>Handel, Kontrolle, Übernahmen und Abstimmungen.</summary>
    public static partial class Market
    {
        public static double Fee(double amount) => Math.Abs(amount) * 0.0015 + 20 * Econ.Cpi();

        public static long Available(Company c) => c.Held(Holders.FreeFloat) + c.Held(Holders.Institutions) / 3;

        public static double Impact(Company c, long shares)
        {
            double liquid = Math.Max(1.0, c.Held(Holders.FreeFloat) + c.Held(Holders.Institutions));
            return G.Clamp(0.8 * shares / liquid, 0, 0.6);
        }

        public static double QuoteBuy(Company c, long shares, out double fee)
        {
            double cost = shares * c.Price * (1 + Impact(c, shares) / 2);
            fee = Fee(cost);
            return cost;
        }

        public static double QuoteSell(Company c, long shares, out double fee)
        {
            double proceeds = shares * c.Price * (1 - Impact(c, shares) / 2);
            fee = Fee(proceeds);
            return proceeds;
        }

        /// <summary>Gibt die Pflichtangebots-Regel für die Firma (USA: keine).</summary>
        public static bool MandatoryOfferRule(Company c) => c.Country != 0;

        public static bool NeedsMandatoryOffer(Company c, long buyShares)
        {
            if (!MandatoryOfferRule(c)) return false;
            double before = c.Stake(G.PlayerId);
            double after = (c.Held(G.PlayerId) + buyShares) / (double)Math.Max(1, c.Shares);
            var p = G.Pub(c.Id);
            return before < 0.30 && after >= 0.30 && !(p && G.IsMySub(p));
        }

        public static double MandatoryMinPrice(Company c)
        {
            double avg = c.HistW.Count > 0 ? c.HistW.Skip(Math.Max(0, c.HistW.Count - 12)).Average() : c.Price;
            return Math.Max(c.Price, avg);
        }

        /// <summary>Kauft Aktien über die Börse. Rückgabe: Fehlermeldung oder null.</summary>
        public static string Buy(Company c, long shares)
        {
            if (c == null || !c.Listed || c.Delisted) return Loc.T("Diese Firma ist nicht börsennotiert.", "This company is not listed.");
            if (c.IsPlayer) return Loc.T("Eigene Aktien kaufst du über Rückkäufe.", "Use buybacks for your own shares.");
            shares = Math.Min(shares, Available(c));
            if (shares <= 0) return Loc.T("Keine Aktien verfügbar.", "No shares available.");
            if (NeedsMandatoryOffer(c, shares)) return "MANDATORY";
            double cost = QuoteBuy(c, shares, out double fee);
            if (!G.CanPay(cost + fee)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            double before = c.Stake(G.PlayerId);
            double impact = Impact(c, shares);
            G.CapitalFlow(-cost, "Aktienkauf");
            G.Pay(fee, Book.Fees, "trade.fee");
            long fromFloat = Math.Min(shares, c.Held(Holders.FreeFloat));
            c.AddHolding(Holders.FreeFloat, -fromFloat);
            c.AddHolding(Holders.Institutions, -(shares - fromFloat));
            c.AddHolding(G.PlayerId, shares);
            c.MyCost += cost;
            c.Price *= 1 + impact * 0.5;
            c.PendingShock -= impact * 0.2;
            CheckThresholds(c, before, c.Stake(G.PlayerId));
            return null;
        }

        public static string Sell(Company c, long shares)
        {
            if (c == null || !c.Listed || c.Delisted) return Loc.T("Diese Firma ist nicht börsennotiert.", "This company is not listed.");
            long held = c.Held(G.PlayerId);
            shares = Math.Min(shares, held);
            if (shares <= 0) return Loc.T("Du hältst keine Aktien.", "You hold no shares.");
            double before = c.Stake(G.PlayerId);
            double impact = Impact(c, shares);
            double proceeds = QuoteSell(c, shares, out double fee);
            double costPart = c.MyCost * shares / Math.Max(1, held);
            c.MyCost -= costPart;
            G.CapitalFlow(proceeds, "Aktienverkauf");
            G.Pay(fee, Book.Fees, "trade.fee");
            Taxes.AddGain(proceeds - costPart);
            c.AddHolding(G.PlayerId, -shares);
            c.AddHolding(Holders.FreeFloat, shares);
            c.Price *= 1 - impact * 0.5;
            c.PendingShock += impact * 0.2;
            CheckThresholds(c, before, c.Stake(G.PlayerId));
            return null;
        }

        static readonly int[] Thresholds = { 3, 5, 10, 15, 20, 25, 30, 50, 75, 90 };

        public static void CheckThresholds(Company c, double before, double after)
        {
            int b = (int)Math.Floor(before * 100 + 1e-6), a = (int)Math.Floor(after * 100 + 1e-6);
            foreach (int t in Thresholds)
            {
                if (b < t && a >= t)
                {
                    News.Add(Loc.T($"Stimmrechtsmitteilung: {G.CompanyName} hält jetzt über {t} % an {NameOf(c)}.", $"Voting rights notice: {G.CompanyName} now holds over {t}% of {NameOf(c)}."), News.Market, c.Id, t >= 10);
                    if (t >= 5) c.PendingShock += 0.01;
                }
                else if (b >= t && a < t)
                    News.Add(Loc.T($"Stimmrechtsmitteilung: {G.CompanyName} hält jetzt unter {t} % an {NameOf(c)}.", $"Voting rights notice: {G.CompanyName} now holds below {t}% of {NameOf(c)}."), News.Market, c.Id);
            }
            var p = G.Pub(c.Id);
            if (!p) return;
            if (after >= 0.5 && !G.IsMySub(p) && !p.IsTochterfirma())
            {
                MakeSubsidiary(p);
                c.ViaStock = true;
                News.Add(Loc.T($"Kontrollwechsel: {NameOf(c)} ist jetzt eine Tochterfirma von {G.CompanyName}.", $"Change of control: {NameOf(c)} is now a subsidiary of {G.CompanyName}."), News.Own, c.Id, true);
                G.Sound(40);
            }
            else if (after < 0.5 && before >= 0.5 && G.IsMySub(p) && c.ViaStock)
            {
                p.ownerID = -1;
                c.ViaStock = false;
                News.Add(Loc.T($"Du hast die Mehrheit an {NameOf(c)} abgegeben – die Firma ist wieder eigenständig.", $"You gave up the majority of {NameOf(c)} – the company is independent again."), News.Own, c.Id, true);
            }
        }

        /// <summary>Macht eine Firma zur Tochterfirma (wie der Kauf im Spiel, aber ohne Kaufpreis).</summary>
        public static void MakeSubsidiary(publisherScript pS)
        {
            var mS = G.M;
            if (!mS.sandbox_tochterfirmaKonsole && pS.ownPlatform)
            {
                foreach (var plat in mS.arrayPlatformsScripts)
                {
                    if (!plat || !plat.OwnerIsNPC() || !plat.isUnlocked || plat.vomMarktGenommen || plat.ownerID != pS.myID) continue;
                    try { plat.RemoveFromMarket(); } catch { }
                }
            }
            pS.SetAsTochterfirma(mS.myID);
            pS.exklusive = false; pS.onlyMobile = false; pS.relation = 100f; pS.tf_geschlossen = false;
            pS.tf_autoRelease = false; pS.tf_onlyPlayerConsole = false; pS.tf_allowMMO = true; pS.tf_allowF2P = true;
            pS.tf_allowAddon = true; pS.tf_noArcade = false; pS.tf_noHandy = false; pS.tf_noRetro = false; pS.tf_noPorts = false;
            pS.tf_noBudget = false; pS.tf_noGOTY = false; pS.tf_noBundles = false; pS.tf_noAddonBundles = false;
            pS.tf_noRemaster = false; pS.tf_noSpinoffs = false; pS.tf_autoGamePass = false; pS.tf_gameGenre = 0; pS.tf_gameSize = 0;
            pS.tf_entwicklungsdauer = 1; pS.tf_publisher = pS.publisher; pS.tf_developer = pS.developer; pS.tf_ownPublisher = true;
            pS.tf_gameTopic = -1; pS.tf_autoReleaseVal = 0; pS.tf_ownPublisherPriority = -1; pS.tf_umsatz_allTime = 0L;
            if (pS.tf_ipFocus != null) for (int j = 0; j < pS.tf_ipFocus.Length; j++) pS.tf_ipFocus[j] = -1;
            pS.tf_engine = -1;
            if (pS.tf_platformFocus != null) for (int k = 0; k < pS.tf_platformFocus.Length; k++) pS.tf_platformFocus[k] = -1;
            if (pS.tf_umsatz != null) for (int l = 0; l < pS.tf_umsatz.Length; l++) pS.tf_umsatz[l] = 0L;
            G.InvalidateCaches();
        }

        /// <summary>Wird aufgerufen, wenn das Spiel den Besitzer einer Firma ändert (Kauf/Verkauf im Spielmenü).</summary>
        public static void OnOwnerChanged(publisherScript p)
        {
            var c = Get(p.myID); if (c == null) return;
            if (p.IsMyTochterfirma())
            {
                // Kauf über das Spielmenü (nicht börsennotiert): 100 % an den Spieler
                if (c.Stake(G.PlayerId) < 0.5)
                {
                    double value = c.Shares * c.Price;
                    foreach (var h in c.Holders.Keys.ToList())
                    {
                        if (h == G.PlayerId) continue;
                        if (h <= -100 || h >= 0) Funding.PayoutHolder(h, c.Holders[h] * c.Price, c);
                    }
                    c.Holders.Clear(); c.Holders[G.PlayerId] = c.Shares;
                    c.MyCost = value;
                }
                Subsidiaries.EnsureSub(p.myID);
            }
            else if (p.ownerID == -1 && c.Stake(G.PlayerId) >= 0.5 && !c.ViaStock)
            {
                // Verkauf im Spielmenü
                long mine = c.Held(G.PlayerId);
                c.AddHolding(G.PlayerId, -mine); c.AddHolding(Holders.Insiders, mine);
                c.MyCost = 0;
            }
        }

        // =================================================================== Übernahmeangebote
        public class TenderResult
        {
            public long Tendered;
            public double Cost, Fee, StakeAfter, Premium;
            public bool Success;
            public string Msg = "";
            public Dictionary<int, long> PerHolder = new Dictionary<int, long>();
        }

        static double Sig(double x) => 1.0 / (1.0 + Math.Exp(-x));

        public static double AcceptRate(Company c, int holder, double premium)
        {
            double adj = (c.Pressure / 100.0) * 0.08 - S.Market.Mood * 0.04;
            if (holder == Holders.FreeFloat) return Sig((premium + adj - 0.12) / 0.07);
            if (holder == Holders.Institutions) return Sig((premium + adj - 0.18) / 0.07);
            if (holder == Holders.Insiders)
            {
                var ceo = Ceos.Of(c);
                double founder = c.FounderLed && ceo != null && ceo.Real ? 0.08 : 0;
                return Sig((premium + adj - 0.30 - founder) / 0.10);
            }
            return Sig((premium + adj - 0.22) / 0.08);
        }

        public static TenderResult Tender(Company c, double price, bool requireMajority, bool execute)
        {
            var r = new TenderResult();
            if (c == null || c.Closed) { r.Msg = "?"; return r; }
            double refPrice = c.Listed ? c.Price : c.Fair;
            r.Premium = price / Math.Max(0.0001, refPrice) - 1;
            foreach (var kv in c.Holders.ToList())
            {
                if (kv.Key == G.PlayerId || kv.Key == Holders.Treasury) continue;
                double rate = AcceptRate(c, kv.Key, r.Premium);
                if (execute) rate = G.Clamp(rate + G.Rand(-0.08, 0.08), 0, 1);
                long n = (long)(kv.Value * rate);
                if (n > 0) { r.PerHolder[kv.Key] = n; r.Tendered += n; }
            }
            r.StakeAfter = (c.Held(G.PlayerId) + r.Tendered) / (double)Math.Max(1, c.Shares);
            r.Cost = r.Tendered * price;
            r.Fee = r.Cost * 0.01 + 50000 * Econ.Cpi();
            if (requireMajority && r.StakeAfter < 0.5)
            {
                r.Success = false;
                r.Msg = Loc.T($"Nur {G.Pct(r.StakeAfter)} würden erreicht – Mindestannahme 50 % verfehlt.", $"Only {G.Pct(r.StakeAfter)} would be reached – 50% minimum acceptance missed.");
                if (execute) { G.Pay(r.Fee * 0.3, Book.Fees, "trade.tender"); News.Add(Loc.T($"Übernahmeangebot für {NameOf(c)} gescheitert.", $"Takeover offer for {NameOf(c)} failed."), News.Own, c.Id, true); c.PendingShock -= 0.05; }
                return r;
            }
            if (!execute) { r.Success = true; return r; }
            if (!G.CanPay(r.Cost + r.Fee)) { r.Success = false; r.Msg = Loc.T("Nicht genug Geld für das Angebot.", "Not enough money for the offer."); return r; }
            double before = c.Stake(G.PlayerId);
            G.CapitalFlow(-r.Cost, "Übernahmeangebot");
            G.Pay(r.Fee, Book.Fees, "trade.tender");
            foreach (var kv in r.PerHolder)
            {
                c.AddHolding(kv.Key, -kv.Value);
                if (kv.Key <= -100 || kv.Key >= 0) Funding.PayoutHolder(kv.Key, kv.Value * price, c);
            }
            c.AddHolding(G.PlayerId, r.Tendered);
            c.MyCost += r.Cost;
            if (c.Listed) c.Price = Math.Max(c.Price, price * 0.97);
            r.Success = true;
            r.Msg = Loc.T($"{G.Num(r.Tendered)} Aktien angedient – du hältst jetzt {G.Pct(c.Stake(G.PlayerId))}.", $"{G.Num(r.Tendered)} shares tendered – you now hold {G.Pct(c.Stake(G.PlayerId))}.");
            News.Add(Loc.T($"Übernahmeangebot für {NameOf(c)}: {G.Pct(r.Premium, 0)} Prämie, Annahmequote führt zu {G.Pct(c.Stake(G.PlayerId))} Anteil.",
                           $"Tender offer for {NameOf(c)}: {G.Pct(r.Premium, 0)} premium, acceptance leads to {G.Pct(c.Stake(G.PlayerId))} stake."), News.Own, c.Id, true);
            CheckThresholds(c, before, c.Stake(G.PlayerId));
            return r;
        }

        public static double SqueezeOutCost(Company c)
        {
            long rest = c.Shares - c.Held(G.PlayerId);
            return rest * Math.Max(c.Price, c.Fair) * 1.05;
        }

        public static string SqueezeOut(Company c)
        {
            if (c.Stake(G.PlayerId) < 0.9) return Loc.T("Für einen Squeeze-out brauchst du mindestens 90 %.", "A squeeze-out needs at least 90%.");
            double cost = SqueezeOutCost(c);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            double px = cost / Math.Max(1, c.Shares - c.Held(G.PlayerId));
            G.CapitalFlow(-cost, "Squeeze-out");
            foreach (var kv in c.Holders.ToList()) if (kv.Key != G.PlayerId && (kv.Key <= -100 || kv.Key >= 0)) Funding.PayoutHolder(kv.Key, kv.Value * px, c);
            c.MyCost += cost;
            c.Holders.Clear(); c.Holders[G.PlayerId] = c.Shares;
            if (c.Listed)
            {
                c.Listed = false; c.Delisted = true; c.DelistedWeek = G.Now; c.DelistReason = "squeeze-out";
                News.Add(Loc.T($"Squeeze-out abgeschlossen: {NameOf(c)} gehört dir zu 100 % und wurde von der Börse genommen.", $"Squeeze-out complete: you own 100% of {NameOf(c)} and it was delisted."), News.Own, c.Id, true);
            }
            var p = G.Pub(c.Id); if (p && !G.IsMySub(p)) MakeSubsidiary(p);
            return null;
        }

        // =================================================================== Hauptversammlung
        public class VoteResult
        {
            public double Yes, No, Turnout, YesPct;
            public bool Passed;
            public double Cost;
            public Dictionary<int, double> YesBy = new Dictionary<int, double>();
        }

        public static double EgmCost(Company c) => Math.Max(25000 * Econ.Cpi(), (c.Listed ? c.MarketCap : c.PrivateValue) * 0.0003);
        public static double LobbyBonus(Company c, double lobby) => Math.Min(0.25, lobby / Math.Max(1, (c.Listed ? c.MarketCap : c.PrivateValue) * 0.003));

        public static VoteResult PredictFireVote(Company c, double lobby)
        {
            var r = new VoteResult();
            double press = c.Pressure / 100.0;
            double lb = LobbyBonus(c, lobby);
            var ceo = Ceos.Of(c);
            double ceoRep = ceo != null ? (ceo.Reputation - 50) / 200.0 : 0;
            foreach (var kv in c.Holders)
            {
                double w = kv.Value, turnout, support;
                if (kv.Key == G.PlayerId) { turnout = 1; support = 1; }
                else if (kv.Key == Holders.FreeFloat) { turnout = 0.5; support = 0.10 + press * 0.65 + lb * 0.7 - ceoRep; }
                else if (kv.Key == Holders.Institutions) { turnout = 0.85; support = 0.15 + press * 0.75 + lb - ceoRep; }
                else if (kv.Key == Holders.Insiders) { turnout = 0.95; support = c.FounderLed ? 0.03 + (press > 0.8 ? 0.25 : 0) : 0.1 + press * 0.5; }
                else if (kv.Key == Holders.Treasury) continue;
                else if (kv.Key <= -100) { var inv = S.Investors.TryGetValue(kv.Key, out var iv) ? iv : null; turnout = 0.95; support = 0.15 + (inv != null ? inv.Activism * 0.5 : 0.2) + press * 0.3 + lb * 0.5; }
                else { turnout = 0.9; support = 0.2 + press * 0.5 + lb * 0.5; }
                support = G.Clamp(support, 0, 1);
                double cast = w * turnout;
                r.Yes += cast * support; r.No += cast * (1 - support);
                r.YesBy[kv.Key] = support;
            }
            r.Turnout = (r.Yes + r.No) / Math.Max(1, c.Shares);
            r.YesPct = r.Yes / Math.Max(1, r.Yes + r.No);
            r.Passed = r.YesPct > 0.5;
            r.Cost = EgmCost(c) + lobby;
            return r;
        }

        public static VoteResult ExecuteFireVote(Company c, double lobby, int candidateId)
        {
            var r = PredictFireVote(c, lobby);
            r.YesPct = G.Clamp(r.YesPct + G.Rand(-0.04, 0.04), 0, 1);
            r.Passed = r.YesPct > 0.5;
            G.Pay(EgmCost(c), Book.Fees, "trade.egm");
            if (lobby > 0) G.Pay(lobby, Book.Fees, "trade.lobby");
            var ceo = Ceos.Of(c);
            if (r.Passed && ceo != null)
            {
                double sev = ceo.SalaryYear * 2;
                c.Cash -= sev;
                c.PendingShock += c.Pressure > 60 ? G.Rand(0.03, 0.08) : -G.Rand(0.03, 0.07);
                Ceos.Dismiss(c, ceo, true);
                Ceos.Appoint(c, candidateId >= 0 ? Ceos.Get(candidateId) : Ceos.BoardPick(c), true);
                c.Pressure = 15;
                News.Add(Loc.T($"Außerordentliche Hauptversammlung: {ceo.Name} als CEO von {NameOf(c)} abberufen ({G.Pct(r.YesPct, 0)} Zustimmung).",
                               $"Extraordinary general meeting: {ceo.Name} removed as CEO of {NameOf(c)} ({G.Pct(r.YesPct, 0)} in favour)."), News.Company, c.Id, true);
            }
            else
            {
                c.Pressure = G.Clamp(c.Pressure + 5, 0, 100);
                News.Add(Loc.T($"Hauptversammlung von {NameOf(c)}: Antrag auf Abberufung von {ceo?.Name} gescheitert ({G.Pct(r.YesPct, 0)} Zustimmung).",
                               $"{NameOf(c)} meeting: motion to remove {ceo?.Name} failed ({G.Pct(r.YesPct, 0)} in favour)."), News.Company, c.Id, true);
            }
            return r;
        }
    }
}
