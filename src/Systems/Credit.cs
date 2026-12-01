using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Kreditrating (Skala wie bei den großen Agenturen) und Unternehmensanleihen.
    /// Das Rating folgt Verschuldung (Nettoschulden/EBITDA), Größe, Marge, Zinsdeckung und Flops.
    /// Zum Vergleich: EA und Activision lagen meist bei BBB+ bis A−, Take-Two bei BBB, Ubisoft 2023/24 bei BB+ bis BB−.
    /// </summary>
    public static class Credit
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static readonly string[] Names = { "AAA", "AA+", "AA", "AA-", "A+", "A", "A-", "BBB+", "BBB", "BBB-", "BB+", "BB", "BB-", "B+", "B", "B-", "CCC+", "CCC", "CCC-", "CC", "C", "D" };
        static readonly double[] Spreads = { 0.003, 0.004, 0.005, 0.006, 0.007, 0.008, 0.010, 0.012, 0.015, 0.019, 0.024, 0.029, 0.034, 0.040, 0.048, 0.058, 0.080, 0.100, 0.120, 0.150, 0.180, 0.250 };

        public static string Name(int n) => n < 0 ? "–" : Names[Math.Min(n, Names.Length - 1)];
        public static bool InvestmentGrade(int n) => n >= 0 && n <= 9;
        public static double Spread(int n) => Spreads[G.Clamp(n, 0, Spreads.Length - 1)];
        public static int Current => X.Notch >= 0 ? X.Notch : ComputePlayer(out _);

        public static IEnumerable<Bond> OpenBonds => S == null ? Enumerable.Empty<Bond>() : X.Bonds.Where(b => !b.Repaid);
        public static double BondDebt() => S == null ? 0 : OpenBonds.Sum(b => b.Principal);
        public static double BondInterestYear() => OpenBonds.Sum(b => b.Principal * b.Coupon);

        public static double FundingDebt() => S == null ? 0 : S.Contracts.Where(k => k.Active && !k.Converted && (k.Kind == Funding.Loan || k.Kind == Funding.Convertible) && k.Investee == G.PlayerId).Sum(k => k.Outstanding);
        public static double PlayerDebt() => (G.M ? G.M.kredit : 0) + BondDebt() + FundingDebt() + Bank.Debt();

        public static string Rationale = "";

        /// <summary>Rating aus Kennzahlen. Ergebnis 1 (AA+) bis 20 (C); D nur bei Zahlungsausfall.</summary>
        public static int Compute(double rev, double ebitda, double debt, double cash, double interest, int flops, double cfoSkill, out string why)
        {
            var w = new List<string>();
            double realRev = Math.Max(0, rev) / Math.Max(0.05, Econ.Cpi());
            double netDebt = debt - cash * 0.8;
            double n;
            if (netDebt <= 0) { n = 5; w.Add(Loc.T("Nettoliquidität", "net cash")); }
            else
            {
                double lev = ebitda > 0 ? netDebt / ebitda : 99;
                n = lev < 0.75 ? 6 : lev < 1.5 ? 7.5 : lev < 2.25 ? 9 : lev < 3 ? 10.5 : lev < 4 ? 12 : lev < 5 ? 13.5 : lev < 6.5 ? 15 : 17;
                w.Add(ebitda > 0 ? Loc.T($"Verschuldung {lev:0.0}× EBITDA", $"leverage {lev:0.0}× EBITDA") : Loc.T("Schulden ohne Gewinn", "debt without earnings"));
            }
            double size = realRev < 5e6 ? 4 : realRev < 25e6 ? 3 : realRev < 100e6 ? 2 : realRev < 500e6 ? 1 : realRev < 3e9 ? 0 : -1;
            n += size;
            if (size >= 3) w.Add(Loc.T("kleines Unternehmen", "small company"));
            else if (size < 0) w.Add(Loc.T("Branchenriese", "industry giant"));
            double margin = rev > 0 ? ebitda / rev : -1;
            if (ebitda <= 0) { n += 2.5; w.Add(Loc.T("Verluste", "losses")); }
            else if (margin < 0.05) { n += 1; w.Add(Loc.T("dünne Marge", "thin margin")); }
            else if (margin > 0.25) { n -= 1; w.Add(Loc.T("hohe Marge", "high margin")); }
            if (interest > 0 && ebitda > 0)
            {
                double cov = ebitda / interest;
                if (cov < 1.5) { n += 2; w.Add(Loc.T("Zinsen kaum gedeckt", "interest barely covered")); }
                else if (cov < 3) n += 1;
                else if (cov > 12) n -= 0.5;
            }
            if (flops > 0) { n += Math.Min(2, flops * 0.5); w.Add(Loc.T($"{flops} Flop(s) in zwei Jahren", $"{flops} flop(s) in two years")); }
            if (cfoSkill >= 75) { n -= 0.5; w.Add(Loc.T("starker Finanzvorstand", "strong CFO")); }
            why = string.Join(", ", w);
            return (int)Math.Round(G.Clamp(n, 1, 20));
        }

        public static int ComputePlayer(out string why)
        {
            double rev = Market.PlayerRevenueTTM(), prof = Market.PlayerPreTaxTTM();
            double interest = BondInterestYear() + (G.M ? G.M.kredit : 0) * Market.InterestRate(G.YearF) + Bank.InterestYear();
            double ebitda = prof + BondInterestYear();
            double cash = G.UnlimitedMoney ? 0 : Math.Max(0, G.Money);
            int flops = 0;
            try { flops = G.AllGames.Count(g => g.developerID == G.PlayerId && !g.inDevelopment && g.reviewTotal > 0 && g.reviewTotal < 50 && S.Tracks.TryGetValue(g.myID, out var t) && t.ReleaseWeek >= 0 && G.Now - t.ReleaseWeek < 96); } catch { }
            return Compute(rev, ebitda, PlayerDebt(), cash, interest, flops, Board.Skill(Board.CFO), out why);
        }

        public static int ComputeNpc(Company c)
        {
            double rate = Market.InterestRate(G.YearF);
            return Compute(c.RevTTM, c.ProfitTTM + c.Debt * rate, c.Debt, c.Cash, c.Debt * rate, Math.Min(4, c.Flops), 50, out _);
        }

        // ------------------------------------------------------------------ Takt
        public static void Quarter()
        {
            if (!Cfg.CapitalMarket.Value || S == null) return;
            int target = ComputePlayer(out Rationale);
            if (X.Notch < 0) { X.Notch = target; X.RatingWeek = G.Now; X.RatingLog.Add($"{G.Year}: {Name(target)} ({Loc.T("Erstrating", "initial rating")})"); return; }
            if (X.Notch == 21) { if (G.Money > 0 && G.Now - X.RatingWeek > 48) { X.Notch = 16; X.RatingWeek = G.Now; } return; }
            int diff = target - X.Notch;
            X.Outlook = Math.Sign(diff);
            if (diff == 0 || !G.Chance(0.55)) return;
            int step = Math.Abs(diff) >= 3 ? 2 : 1;
            int old = X.Notch;
            X.Notch += Math.Sign(diff) * step;
            X.RatingWeek = G.Now;
            bool down = X.Notch > old;
            string txt = down
                ? Loc.T($"Die Ratingagenturen stufen {G.CompanyName} von {Name(old)} auf {Name(X.Notch)} herab ({Rationale}).", $"Rating agencies downgrade {G.CompanyName} from {Name(old)} to {Name(X.Notch)} ({Rationale}).")
                : Loc.T($"Die Ratingagenturen stufen {G.CompanyName} von {Name(old)} auf {Name(X.Notch)} hoch ({Rationale}).", $"Rating agencies upgrade {G.CompanyName} from {Name(old)} to {Name(X.Notch)} ({Rationale}).");
            if (InvestmentGrade(old) && !InvestmentGrade(X.Notch)) txt += Loc.T(" Damit verlierst du den Investment-Grade-Status – viele Fonds dürfen deine Anleihen nicht mehr halten.", " You lose investment-grade status – many funds may no longer hold your bonds.");
            X.RatingLog.Add($"{G.Year}/{G.Month}: {Name(old)} → {Name(X.Notch)}");
            if (X.RatingLog.Count > 40) X.RatingLog.RemoveAt(0);
            News.Add(txt, News.Own, -1, true);
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock += down ? -0.025 * step : 0.012 * step;
        }

        public static void Monthly()
        {
            if (S == null) return;
            // Kupons laufen monatlich auf (vereinfachte Abgrenzung der halbjährlichen Zahlung)
            foreach (var b in OpenBonds.ToList())
            {
                double c = b.Principal * b.Coupon / 12.0;
                G.Pay(c, Book.Interest, "bond.coupon");
                b.InterestPaid += c;
                if (G.Now >= b.MaturityWeek) Mature(b);
            }
            if (G.Month % 3 == 1)
            {
                foreach (var c in Market.Listed.Take(400)) { try { X.NpcNotch[c.Id] = ComputeNpc(c); } catch { } }
            }
        }

        static void Mature(Bond b)
        {
            if (G.CanPay(b.Principal))
            {
                G.CapitalFlow(-b.Principal, Loc.T("Anleihe getilgt", "Bond repaid"));
                b.Repaid = true;
                News.Add(Loc.T($"Anleihe über {G.MoneyShort(b.Principal)} planmäßig zurückgezahlt.", $"Bond of {G.MoneyShort(b.Principal)} repaid at maturity."), News.Own);
                return;
            }
            int n = Current;
            if (n <= 16)
            {
                double coupon = Market.InterestRate(G.YearF) + Spread(n + 1) + 0.003;
                b.Repaid = true;
                var nb = new Bond { Id = X.NextBondId++, Principal = b.Principal, Coupon = coupon, IssueWeek = G.Now, MaturityWeek = G.Now + 3 * 48, RatingAtIssue = n };
                X.Bonds.Add(nb);
                G.Pay(b.Principal * 0.015, Book.Fees, "bond.refi");
                News.Add(Loc.T($"Anleihe über {G.MoneyShort(b.Principal)} fällig – mangels Liquidität zu {G.Pct(coupon, 2)} für drei Jahre refinanziert.", $"Bond of {G.MoneyShort(b.Principal)} due – refinanced for three years at {G.Pct(coupon, 2)} due to lack of cash."), News.Own, -1, true);
                return;
            }
            // Zahlungsausfall
            G.CapitalFlow(-b.Principal, Loc.T("Anleihe fällig (Ausfall)", "Bond due (default)"));
            b.Repaid = true;
            X.Notch = 21; X.RatingWeek = G.Now;
            Reputation.Change(-10, Loc.T("Anleiheausfall", "Bond default"));
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock -= 0.25;
            News.Add(Loc.T($"Zahlungsausfall: {G.CompanyName} kann die fällige Anleihe nicht bedienen. Rating D.", $"Default: {G.CompanyName} cannot repay its maturing bond. Rating D."), News.Own, -1, true);
        }

        // ------------------------------------------------------------------ Emission
        public class Quote { public double Amount, Coupon, Fee, Max; public int Notch; public string Error; }

        public static Quote QuoteBond(double amount, int years)
        {
            var q = new Quote { Amount = amount };
            if (!Cfg.CapitalMarket.Value) { q.Error = Loc.T("In der Konfiguration deaktiviert.", "Disabled in config."); return q; }
            if (G.Year < 1977) { q.Error = Loc.T("Zu früh für eine Anleihe.", "Too early for a bond."); return q; }
            int n = Current;
            double rev = Market.PlayerRevenueTTM(), prof = Market.PlayerPreTaxTTM();
            double ebitda = prof + BondInterestYear();
            double debt = PlayerDebt();
            q.Max = ebitda > 0 ? Math.Max(0, ebitda * 4.5 - debt) : Math.Max(0, rev * 0.25 - debt);
            q.Max = Math.Floor(q.Max / 1e5) * 1e5;
            double min = 2e6 * Econ.Cpi();
            if (n >= 17) { q.Error = Loc.T($"Mit einem Rating von {Name(n)} findet sich kein Käufer für eine Anleihe.", $"With a rating of {Name(n)} nobody buys your bonds."); return q; }
            if (q.Max < min) { q.Error = Loc.T($"Die Verschuldung ist schon zu hoch oder der Gewinn zu klein (Minimum {G.MoneyShort(min)}).", $"Debt already too high or earnings too small (minimum {G.MoneyShort(min)})."); return q; }
            if (amount < min) { q.Error = Loc.T($"Mindestvolumen {G.MoneyShort(min)}.", $"Minimum size {G.MoneyShort(min)}."); return q; }
            if (amount > q.Max) { q.Error = Loc.T($"Höchstens {G.MoneyShort(q.Max)} – mehr würde die Verschuldung über 4,5× EBITDA treiben.", $"At most {G.MoneyShort(q.Max)} – more would push debt above 4.5× EBITDA."); return q; }
            // Rating nach der Emission
            double cash = Math.Max(0, G.Money) + amount;
            int after = Compute(rev, ebitda, debt + amount, cash, BondInterestYear() + amount * 0.06, 0, Board.Skill(Board.CFO), out _);
            q.Notch = Math.Max(n, after);
            // Würde das Rating durch die Anleihe auf CCC oder schlechter fallen, findet sich kein seriöser Käufer (seit 1.10)
            if (q.Notch >= 17)
            {
                q.Error = ebitda <= 0
                    ? Loc.T($"Ohne Gewinn würde dein Rating mit dieser Anleihe auf {Name(q.Notch)} fallen – kein seriöser Käufer. Erst wieder Gewinn machen.", $"Without profit this bond would drop your rating to {Name(q.Notch)} – no serious buyer. Get back to profit first.")
                    : Loc.T($"Mit dieser Anleihe fiele dein Rating auf {Name(q.Notch)} – kein seriöser Käufer. Kleineres Volumen wählen.", $"This bond would drop your rating to {Name(q.Notch)} – no serious buyer. Choose a smaller amount.");
                return q;
            }
            double cfo = Board.Skill(Board.CFO);
            q.Coupon = Market.InterestRate(G.YearF) + Spread(q.Notch) * (1 - G.Clamp((cfo - 50) / 250.0, -0.1, 0.15)) + (years - 5) * 0.0012;
            q.Coupon = Math.Max(0.005, q.Coupon);
            q.Fee = Math.Max(5e4 * Econ.Cpi(), amount * (InvestmentGrade(q.Notch) ? 0.008 : 0.018));
            return q;
        }

        public static string Issue(double amount, int years)
        {
            var q = QuoteBond(amount, years);
            if (q.Error != null) return q.Error;
            var b = new Bond { Id = X.NextBondId++, Principal = amount, Coupon = q.Coupon, IssueWeek = G.Now, MaturityWeek = G.Now + years * 48, RatingAtIssue = q.Notch };
            X.Bonds.Add(b);
            G.CapitalFlow(amount, Loc.T("Anleihe begeben", "Bond issued"));
            G.Pay(q.Fee, Book.Fees, "bond.fee");
            if (X.Notch < 0 || q.Notch > X.Notch) X.Notch = q.Notch;
            News.Add(Loc.T($"{G.CompanyName} platziert eine {years}-jährige Anleihe über {G.MoneyShort(amount)} mit {G.Pct(q.Coupon, 2)} Kupon (Rating {Name(q.Notch)}).", $"{G.CompanyName} places a {years}-year bond of {G.MoneyShort(amount)} with a {G.Pct(q.Coupon, 2)} coupon (rating {Name(q.Notch)})."), News.Own, -1, true);
            return null;
        }

        public static double CallPrice(Bond b) => b.Principal * (G.Now >= b.MaturityWeek - 48 ? 1.0 : 1.02);

        public static string Redeem(Bond b)
        {
            if (b == null || b.Repaid) return Loc.T("Anleihe nicht gefunden.", "Bond not found.");
            double px = CallPrice(b);
            if (!G.CanPay(px)) return Loc.T("Nicht genug Geld für die vorzeitige Rückzahlung.", "Not enough money for early redemption.");
            G.CapitalFlow(-b.Principal, Loc.T("Anleihe vorzeitig getilgt", "Bond redeemed early"));
            if (px > b.Principal) G.Pay(px - b.Principal, Book.Interest, "bond.call");
            b.Repaid = true;
            return null;
        }
    }
}
