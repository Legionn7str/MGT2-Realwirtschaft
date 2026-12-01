using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Erweiterte Bank (seit 1.11). Das Spiel kennt nur einen Kontokorrent: Rahmen wächst mit den Jahren,
    /// pauschal etwa 10 % Zinsen. Die Mod macht daraus:
    /// • Kontokorrent-Zins = Leitzins + Risikoaufschlag nach Rating + 2 % (Bankenkrise: ×1,5 statt ×3),
    ///   Rahmen nach Zahlen: kleinerer Wert aus Umsatz- und Firmenwert-Anteil nach Rating, Grundrahmen für kleine Firmen.
    /// • Kredite mit Laufzeit: Betriebsmittelkredit, Investitionskredit, Förderkredit (kleine Firmen, ein Jahr
    ///   tilgungsfrei) und Überbrückungskredit (nur bei Konto im Minus). Monatliche Annuität, Marken als
    ///   Sicherheit senken den Zins, Sondertilgung mit Vorfälligkeitsentschädigung, Auflagen bei schlechtem Rating.
    /// </summary>
    public static class Bank
    {
        public static bool On { get { try { return Cfg.BankPlus.Value && G.M && !G.M.multiplayer && State.S?.X?.Bank != null; } catch { return false; } } }
        static BankState B => State.S.X.Bank;

        public const int Working = 0, Invest = 1, Promo = 2, Bridge = 3;

        public static string KindName(int k)
        {
            switch (k)
            {
                case Working: return Loc.T("Betriebsmittelkredit", "Working capital loan");
                case Invest: return Loc.T("Investitionskredit", "Investment loan");
                case Promo: return Loc.T("Förderkredit", "Development bank loan");
                default: return Loc.T("Überbrückungskredit", "Bridge loan");
            }
        }

        public static string KindInfo(int k)
        {
            switch (k)
            {
                case Working: return Loc.T("Für laufende Kosten und Engpässe, 1–3 Jahre. Teurer als ein Investitionskredit, aber schnell.", "For running costs and bottlenecks, 1–3 years. Pricier than an investment loan, but quick.");
                case Invest: return Loc.T("Für Studio, Räume, Technik, Hardware und große Projekte, 3–10 Jahre. Der Klassiker für Investitionen.", "For studio, rooms, tech, hardware and big projects, 3–10 years. The classic for investments.");
                case Promo: return Loc.T("Staatliche Förderbank (wie die KfW): niedriger Zins, das erste Jahr tilgungsfrei, 5–10 Jahre. Nur für kleine und mittlere Firmen, Betrag begrenzt.", "State development bank (like KfW): low rate, first year repayment-free, 5–10 years. Small and medium companies only, amount capped.");
                default: return Loc.T("Nur wenn das Konto im Minus ist: 12 Monate, hoher Zins, Rückzahlung am Ende in einem Betrag. Verschafft Zeit, löst aber kein Problem.", "Only when the account is overdrawn: 12 months, high rate, repaid in one sum at the end. Buys time but solves nothing.");
            }
        }

        public static int[] Terms(int k)
        {
            switch (k)
            {
                case Working: return new[] { 1, 2, 3 };
                case Invest: return new[] { 3, 5, 7, 10 };
                case Promo: return new[] { 5, 7, 10 };
                default: return new[] { 1 };
            }
        }

        // ------------------------------------------------------------------ Kennzahlen
        public static IEnumerable<BankLoan> Open => State.S?.X?.Bank == null ? Enumerable.Empty<BankLoan>() : B.Loans.Where(l => !l.Repaid);
        public static double Debt() => Open.Sum(l => l.Outstanding);
        public static double InterestYear() => Open.Sum(l => l.Outstanding * l.Rate);
        public static double MonthlyPayment() => Open.Sum(Payment);

        static double Cpi => Econ.Cpi();
        static double Leitzins => Market.InterestRate(G.YearF);
        public static int Notch => Credit.Current;

        /// <summary>Bankbeziehung: ±0,5 Prozentpunkte.</summary>
        static double RelAdj => S0 ? -(B.Relationship - 50) / 50.0 * 0.005 : 0;
        static bool S0 => State.S?.X?.Bank != null;

        /// <summary>Wert der eigenen Marken (IP) als Sicherheit: 30 % des IP-Werts.</summary>
        public static double CollateralValue()
        {
            double ip = 0;
            foreach (var g in G.AllGames)
            {
                try { if (g.ownerID == G.PlayerId && g.mainIP == g.myID && g.sellsTotal > 0) ip += g.GetIpWert(); } catch { }
            }
            return ip * 0.3;
        }

        // ------------------------------------------------------------------ Kontokorrent des Spiels
        public static double OverdraftRate() => Math.Max(0.01, Leitzins + Credit.Spread(Math.Min(Notch, 20)) + 0.02 + RelAdj);

        /// <summary>Bestandteile des Kontokorrent-Rahmens (seit 1.12.1).</summary>
        public class LimitInfo { public double RevLine, ValueLine, Floor, Value, RevPct, ValPct; public long Limit; }

        static LimitInfo _lim; static int _limWeek = -99;
        public static void ResetCaches() { _lim = null; _limWeek = -99; _diagDone = false; }

        /// <summary>Rahmen, den die Mod vorgibt (ohne Umweg über die Spielfunktion); mit ausgeschalteter Bank der des Spiels.</summary>
        public static long CurrentLimit()
        {
            if (On) return LimitParts().Limit;
            try { return G.M ? G.M.GetKreditlimit() : 0; } catch { return 0; }
        }

        /// <summary>Formel des Spiels (Realism-Werte je Schwierigkeit), nur für die Diagnose nachgerechnet.</summary>
        public static long GameFormula()
        {
            var m = G.M; if (!m) return 0;
            int[,] k = { { 300000, 80000 }, { 250000, 70000 }, { 200000, 60000 }, { 150000, 40000 }, { 100000, 20000 }, { 50000, 15000 }, { 30000, 10000 } };
            int d = m.difficulty;
            if (d < 0 || d > 6) return 250000L * (m.year - 1975);
            return (long)k[d, 0] * (m.year - 1975) + (long)k[d, 1] * m.studioPoints + (long)k[d, 1] * (long)Math.Round(m.auftragsAnsehen);
        }

        static bool _diagDone;
        /// <summary>Einmal pro geladenem Spielstand ins Log: Was liefert die (gepatchte) Spielfunktion, was rechnet die Mod?</summary>
        public static void Diagnose()
        {
            if (_diagDone || !On || !G.M) return;
            _diagDone = true;
            try
            {
                var m = G.M;
                long viaGame = m.GetKreditlimit(), mod = LimitParts().Limit;
                Plugin.Log.LogInfo($"Kreditrahmen-Check: Spielfunktion {viaGame}, Mod {mod}, Spielformel {GameFormula()} (Jahr {m.year}, Schwierigkeit {m.difficulty}, Studiopunkte {m.studioPoints}, Auftragsansehen {m.auftragsAnsehen:0.##}).");
                if (viaGame != mod) Plugin.Log.LogWarning("Kreditrahmen: Der Patch auf GetKreditlimit wirkt nicht – Bankfenster, Spielbank und Kaufprüfung nutzen deshalb direkt den Rahmen der Mod.");
            }
            catch (Exception e) { Plugin.Err("Bank.Diagnose", e); }
        }

        /// <summary>
        /// Rahmen nach Zahlen statt nach Spieljahr und Studiopunkten (die Formel des Spiels gibt pro Studiopunkt
        /// 70.000 $ und kommt so schon früh auf Milliarden). Die Bank gibt den kleineren Wert aus Umsatz- und
        /// Firmenwert-Anteil, beide nach Rating; kleine Firmen bekommen einen Grundrahmen von 1 Mio. $ von heute.
        /// </summary>
        public static LimitInfo LimitParts()
        {
            if (_lim != null && _limWeek == G.Now) return _lim;
            var r = new LimitInfo();
            int n = Notch;
            r.RevPct = n <= 9 ? 0.25 : n <= 12 ? 0.2 : n <= 15 ? 0.12 : n <= 18 ? 0.05 : 0;
            r.ValPct = n <= 9 ? 0.3 : n <= 12 ? 0.25 : n <= 15 ? 0.15 : n <= 18 ? 0.05 : 0;
            r.RevLine = Math.Max(0, Market.PlayerRevenueTTM()) * r.RevPct;
            try { r.Value = Market.PlayerValuation(); } catch { r.Value = 0; }
            r.ValueLine = Math.Max(0, r.Value) * r.ValPct;
            r.Floor = 1e6 * Cpi * (n <= 15 ? 1 : n <= 18 ? 0.5 : 0);
            double lim = Math.Max(r.Floor, Math.Min(r.RevLine, r.ValueLine));
            r.Limit = (long)(Math.Floor(lim / 1e4) * 1e4);
            _lim = r; _limWeek = G.Now;
            return r;
        }

        /// <summary>Postfix von GetKreditlimit: ersetzt den Rahmen des Spiels.</summary>
        public static long Limit(long vanilla) => LimitParts().Limit;

        // ------------------------------------------------------------------ Angebot
        public class Quote { public double Max, Rate, Payment, Fee, TotalInterest; public string Error; }

        static bool SmallCompany()
        {
            double realRev = Market.PlayerRevenueTTM() / Math.Max(0.05, Cpi);
            int staff = 0; try { staff = G.Employees.Count(); } catch { }
            return realRev < 50e6 && staff < 250;
        }

        public static bool BridgeAvailable => G.Money < 0 || G.MonthsToBankruptcy >= 0;

        public static double MaxAmount(int kind, bool collateral)
        {
            double rev = Market.PlayerRevenueTTM(), ebitda = Market.PlayerPreTaxTTM() + Credit.BondInterestYear() + InterestYear();
            double debt = Credit.PlayerDebt();
            double coll = collateral ? CollateralValue() : 0;
            double cap;
            switch (kind)
            {
                case Bridge:
                    double costs = 0; try { long e = 0; for (int i = 0; i < 50; i++) e += G.M.finanzenMonatLast[i]; costs = e; } catch { }
                    cap = Math.Max(rev * 0.1, costs * 3) + coll * 0.5;
                    break;
                case Promo:
                    cap = Math.Min(2.5e6 * Cpi, Math.Max(0, (ebitda > 0 ? ebitda * 3.5 : rev * 0.15) - debt) + coll);
                    break;
                case Working:
                    cap = Math.Max(0, (ebitda > 0 ? ebitda * 1.5 : rev * 0.08) - debt * 0.5) + coll * 0.5;
                    break;
                default:
                    cap = Math.Max(0, (ebitda > 0 ? ebitda * 3.5 : rev * 0.15) - debt) + coll;
                    break;
            }
            return Math.Floor(Math.Max(0, cap) / 1e4) * 1e4;
        }

        public static double RateFor(int kind, int years, bool collateral)
        {
            double r;
            switch (kind)
            {
                case Promo: r = Math.Max(0.005, Leitzins - 0.015); break;
                case Bridge: r = Leitzins + Credit.Spread(Math.Min(Notch, 20)) + 0.06 - (collateral ? 0.02 : 0); break;
                case Working: r = Leitzins + Credit.Spread(Math.Min(Notch, 20)) + 0.02 - (collateral ? 0.0075 : 0); break;
                default: r = Leitzins + Credit.Spread(Math.Min(Notch, 20)) + 0.0125 + (years - 5) * 0.001 - (collateral ? 0.0075 : 0); break;
            }
            if (kind != Promo) r += RelAdj;
            return Math.Max(0.005, r);
        }

        static double Annuity(double p, double rate, int months)
        {
            double i = rate / 12.0;
            if (months <= 0) return p;
            if (i < 1e-9) return p / months;
            return p * i / (1 - Math.Pow(1 + i, -months));
        }

        public static Quote QuoteLoan(int kind, double amount, int years, bool collateral)
        {
            var q = new Quote();
            if (!On) { q.Error = Loc.T("Die erweiterte Bank ist ausgeschaltet.", "The extended bank is switched off."); return q; }
            int n = Notch;
            q.Max = MaxAmount(kind, collateral);
            double min = 100000 * Cpi;
            if (kind == Bridge && !BridgeAvailable) q.Error = Loc.T("Einen Überbrückungskredit gibt es nur, wenn dein Konto im Minus ist.", "A bridge loan is only available while your account is overdrawn.");
            else if (kind == Bridge && n >= 21) q.Error = Loc.T("Nach einem Zahlungsausfall gibt keine Bank mehr Geld.", "After a default no bank lends any more.");
            else if (kind != Bridge && n >= 16) q.Error = Loc.T($"Mit einem Rating von {Credit.Name(n)} lehnt die Bank ab. Nur ein Überbrückungskredit ist möglich, wenn das Konto im Minus ist.", $"With a rating of {Credit.Name(n)} the bank declines. Only a bridge loan is possible while the account is overdrawn.");
            else if (kind == Promo && !SmallCompany()) q.Error = Loc.T("Förderkredite gibt es nur für kleine und mittlere Firmen (unter 250 Mitarbeitern und rund 50 Mio. $ Umsatz von heute).", "Development bank loans are only for small and medium companies (under 250 staff and about $50M revenue in today's money).");
            else if (kind == Promo && n >= 14) q.Error = Loc.T($"Die Förderbank verlangt mindestens ein Rating von B+ (aktuell {Credit.Name(n)}).", $"The development bank requires at least a B+ rating (currently {Credit.Name(n)}).");
            else if (q.Max < min) q.Error = Loc.T($"Die Bank sieht keinen Spielraum: Verschuldung zu hoch oder Gewinn zu klein (Minimum {G.MoneyShort(min)}). Marken als Sicherheit erhöhen den Rahmen.", $"The bank sees no room: debt too high or earnings too small (minimum {G.MoneyShort(min)}). Pledging brands raises the limit.");
            else if (amount < min) q.Error = Loc.T($"Mindestbetrag {G.MoneyShort(min)}.", $"Minimum amount {G.MoneyShort(min)}.");
            else if (amount > q.Max + 1) q.Error = Loc.T($"Höchstens {G.MoneyShort(q.Max)}.", $"At most {G.MoneyShort(q.Max)}.");
            q.Rate = RateFor(kind, years, collateral);
            int months = years * 12;
            if (kind == Bridge) { q.Payment = amount * q.Rate / 12; q.TotalInterest = q.Payment * months; }
            else
            {
                int grace = kind == Promo ? 12 : 0;
                q.Payment = Annuity(amount, q.Rate, months - grace);
                q.TotalInterest = amount * q.Rate / 12 * grace + q.Payment * (months - grace) - amount;
            }
            double feePct = kind == Working ? 0.005 : kind == Promo ? 0.0025 : kind == Bridge ? 0.02 : 0.01;
            q.Fee = Math.Max(5000 * Cpi, amount * feePct);
            return q;
        }

        public static string Take(int kind, double amount, int years, bool collateral)
        {
            var q = QuoteLoan(kind, amount, years, collateral);
            if (q.Error != null) return q.Error;
            var l = new BankLoan
            {
                Id = B.NextId++, Kind = kind, Principal = amount, Outstanding = amount, Rate = q.Rate, Months = years * 12, MonthsLeft = years * 12,
                GraceLeft = kind == Promo ? 12 : 0, Bullet = kind == Bridge, Collateral = collateral, StartWeek = G.Now,
            };
            B.Loans.Add(l);
            G.CapitalFlow(amount, Loc.T("Bankkredit", "Bank loan"));
            G.Pay(q.Fee, Book.Fees, "bank.fee");
            News.Add(Loc.T($"{KindName(kind)} über {G.MoneyShort(amount)} aufgenommen: {G.Pct(q.Rate, 2)} Zins, {years} Jahr(e)" + (collateral ? ", Marken als Sicherheit." : "."),
                           $"{KindName(kind)} of {G.MoneyShort(amount)} taken: {G.Pct(q.Rate, 2)} rate, {years} year(s)" + (collateral ? ", brands pledged." : ".")), News.Own, G.PlayerId, true);
            return null;
        }

        /// <summary>Aktuelle Monatsrate (Zins + Tilgung).</summary>
        public static double Payment(BankLoan l)
        {
            if (l.Repaid) return 0;
            double interest = l.Outstanding * l.Rate / 12;
            if (l.Bullet || l.GraceLeft > 0) return interest + (l.Bullet && l.MonthsLeft <= 1 ? l.Outstanding : 0);
            int left = Math.Max(1, l.MonthsLeft);
            return Annuity(l.Outstanding, l.Rate, left);
        }

        /// <summary>Vorfälligkeitsentschädigung bei Sondertilgung: 1 % (Förderkredit 0,5 %, Überbrückung keine).</summary>
        public static double EarlyFee(BankLoan l) => l.Kind == Bridge ? 0 : l.Outstanding * (l.Kind == Promo ? 0.005 : 0.01);

        public static string Repay(BankLoan l)
        {
            if (l == null || l.Repaid) return Loc.T("Kredit nicht gefunden.", "Loan not found.");
            double fee = EarlyFee(l), total = l.Outstanding + fee;
            if (!G.CanPay(total)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(total)}).", $"Not enough money ({G.MoneyShort(total)}).");
            G.CapitalFlow(-l.Outstanding, Loc.T("Kredit vorzeitig getilgt", "Loan repaid early"));
            if (fee > 0) G.Pay(fee, Book.Fees, "bank.early");
            l.Outstanding = 0; l.Repaid = true; l.MonthsLeft = 0;
            B.Relationship = Math.Min(100, B.Relationship + 3);
            return null;
        }

        // ------------------------------------------------------------------ Monatlich
        public static void Monthly()
        {
            if (!On) return;
            foreach (var l in Open.ToList())
            {
                double interest = l.Outstanding * l.Rate / 12;
                G.Pay(interest, Book.Interest, "bank.interest");
                l.InterestPaid += interest;
                double principal;
                if (l.Bullet) principal = l.MonthsLeft <= 1 ? l.Outstanding : 0;
                else if (l.GraceLeft > 0) { principal = 0; l.GraceLeft--; }
                else principal = Math.Min(l.Outstanding, Annuity(l.Outstanding, l.Rate, Math.Max(1, l.MonthsLeft)) - interest);
                if (principal > 0) { G.CapitalFlow(-principal, Loc.T("Kredittilgung", "Loan repayment")); l.Outstanding -= principal; }
                l.MonthsLeft--;
                if (l.MonthsLeft <= 0 || l.Outstanding < 1)
                {
                    if (l.Outstanding >= 1) { G.CapitalFlow(-l.Outstanding, Loc.T("Kredittilgung", "Loan repayment")); l.Outstanding = 0; }
                    l.Repaid = true;
                    News.Add(Loc.T($"{KindName(l.Kind)} über {G.MoneyShort(l.Principal)} vollständig zurückgezahlt.", $"{KindName(l.Kind)} of {G.MoneyShort(l.Principal)} fully repaid."), News.Own, G.PlayerId);
                }
                // Auflagen (Covenants): Rating unter B– → Zinsaufschlag 2 Punkte
                if (!l.Repaid && !l.Penalty && l.Kind != Bridge && Notch >= 16)
                {
                    l.Penalty = true; l.Rate += 0.02;
                    News.Add(Loc.T($"Auflagen verletzt: Die Bank erhöht den Zins des {KindName(l.Kind)}s auf {G.Pct(l.Rate, 2)} (Rating {Credit.Name(Notch)}).", $"Covenants breached: the bank raises the rate of the {KindName(l.Kind)} to {G.Pct(l.Rate, 2)} (rating {Credit.Name(Notch)})."), News.Own, G.PlayerId, true);
                }
                else if (l.Penalty && Notch <= 13)
                {
                    l.Penalty = false; l.Rate = Math.Max(0.005, l.Rate - 0.02);
                    News.Add(Loc.T($"Rating erholt: Die Bank nimmt den Zinsaufschlag des {KindName(l.Kind)}s zurück.", $"Rating recovered: the bank removes the rate surcharge on the {KindName(l.Kind)}."), News.Own, G.PlayerId);
                }
            }
            // Bankbeziehung
            if (G.Money < 0) B.Relationship = Math.Max(0, B.Relationship - 3);
            else if (Open.Any() || (G.M && G.M.kredit > 0)) B.Relationship = Math.Min(100, B.Relationship + 1);
            else B.Relationship += (50 - B.Relationship) * 0.02;
        }

        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!On) yield break;
            int broke = G.MonthsToBankruptcy;
            if (broke >= 0 && broke <= 12 && QuoteLoan(Bridge, MaxAmount(Bridge, false), 1, false).Error == null)
                yield return new Reports.Alert { Level = 2, Bar = "fin", Link = "w:BankWin:1", Text = Loc.T($"Überbrückungskredit möglich (bis {G.MoneyShort(MaxAmount(Bridge, CollateralValue() > 0))}) – verschafft Zeit bis zur Pleite", $"Bridge loan available (up to {G.MoneyShort(MaxAmount(Bridge, CollateralValue() > 0))}) – buys time before bankruptcy") };
            if (G.M && G.M.kredit > 0)
            {
                long lim = LimitParts().Limit;
                if (G.M.kredit > lim)
                    yield return new Reports.Alert { Level = 1, Bar = "fin", Link = "w:BankWin:0", Text = Loc.T($"Kontokorrent {G.MoneyShort(G.M.kredit - lim)} über dem Rahmen – keine weiteren Ziehungen", $"Overdraft {G.MoneyShort(G.M.kredit - lim)} above the limit – no further draws") };
            }
            foreach (var l in Open.Where(x => x.Penalty))
                yield return new Reports.Alert { Level = 1, Bar = "fin", Link = "w:BankWin:2", Text = Loc.T($"{KindName(l.Kind)}: Auflagen verletzt, +2 % Zins bis das Rating wieder B+ erreicht", $"{KindName(l.Kind)}: covenants breached, +2% rate until the rating is back at B+") };
        }
    }
}
