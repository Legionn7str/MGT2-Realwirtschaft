using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Unternehmenssteuern nach Firmensitz und Jahr: Vorauszahlungen, Jahresabrechnung, Verlustvortrag,
    /// Forschungszulage, Spieleförderung, Steuerberater, IP-Holding und Betriebsprüfungen.
    /// </summary>
    public static class Taxes
    {
        static ModState S => State.S;
        static TaxState T => S.Tax;

        public static void RegisterHandlers()
        {
            Decisions.Register("tax_audit", OnAudit);
        }

        public static void AddGain(double gain)
        {
            if (S == null) return;
            T.RealizedGains += gain;
        }

        public static double StatutoryRate => Econ.CorporateTax(G.CountryId, G.YearF);

        public static double HoldingFactor()
        {
            if (!T.Holding) return 1;
            double y = G.YearF;
            if (y < 1990) return 0.85;
            if (y < 2020) return 0.6;
            if (y < 2024) return 0.8;
            return Math.Max(0.15 / Math.Max(0.01, StatutoryRate), 0.9);
        }

        public static double AdvisorReduction => T.Advisor == 1 ? 0.015 : T.Advisor == 2 ? 0.03 : 0;

        public static double EffectiveRate => Math.Max(0, StatutoryRate * HoldingFactor() - AdvisorReduction - Board.TaxBonus());

        public static double AdvisorFeeMonthly()
        {
            double rev = Market.PlayerRevenueTTM();
            if (T.Advisor == 1) return Math.Max(5000 * Econ.Cpi(), rev * 0.0005 / 12);
            if (T.Advisor == 2) return Math.Max(50000 * Econ.Cpi(), rev * 0.0015 / 12);
            return 0;
        }

        public static double HoldingSetupCost() => Math.Max(500000 * Econ.Cpi(), Market.PlayerRevenueTTM() * 0.002);
        public static double HoldingYearlyCost() => Math.Max(200000 * Econ.Cpi(), Market.PlayerRevenueTTM() * 0.0008);

        public static string SetHolding(bool on)
        {
            if (on == T.Holding) return null;
            if (on)
            {
                if (G.Year < 1985) return Loc.T("Solche Konstruktionen sind erst ab Mitte der 80er üblich.", "Such structures only become common in the mid-80s.");
                double c = HoldingSetupCost();
                if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
                G.Pay(c, Book.Fees, "tax.holding");
                T.Holding = true; T.HoldingSince = G.Year;
                News.Add(Loc.T("Lizenz-Holding im Niedrigsteuerland gegründet. Die Steuerlast sinkt – das Prüfungsrisiko steigt.", "Licensing holding founded in a low-tax country. Tax burden falls – audit risk rises."), News.Tax, G.PlayerId, true);
            }
            else
            {
                T.Holding = false;
                News.Add(Loc.T("Lizenz-Holding aufgelöst.", "Licensing holding dissolved."), News.Tax, G.PlayerId, true);
            }
            return null;
        }

        // ------------------------------------------------------------------ Gewinn ohne Steuerzahlungen (seit 1.10)
        // Vorauszahlungen und Nachzahlungen betreffen meist ein anderes Jahr (Vorauszahlung nach Vorjahressteuer,
        // Nachzahlung im Januar für das Vorjahr). Für Bewertung, Rating, Börsengang und Dividende zählt deshalb der
        // Gewinn ohne diese Zahlungen, belastet mit der normalen Steuer auf eben diesen Gewinn.

        /// <summary>Steuerzahlungen minus Steuererstattungen in einem Bilanz-Array des Spiels.</summary>
        public static double TaxFlows(long[] a) { try { return a[(int)Book.Taxes] - a[(int)Book.TaxRefund]; } catch { return 0; } }

        /// <summary>Gewinn laut Spielbilanz ohne Steuerzahlungen (laufendes Jahr oder Vorjahr).</summary>
        public static double PreTaxYear(bool lastYear)
        {
            try
            {
                long p = lastYear ? G.M.finanzenJahrLast_GetGewinn() : G.M.finanzenJahr_GetGewinn();
                return p + TaxFlows(lastYear ? G.M.finanzenJahrLast : G.M.finanzenJahr);
            }
            catch { return 0; }
        }

        /// <summary>Satz für die normalisierte Steuer (0, wenn Steuern aus sind).</summary>
        public static double NormRate { get { try { return S != null && Cfg.Taxes.Value ? EffectiveRate : 0; } catch { return 0; } } }

        /// <summary>Gewinn nach normaler Steuer; Verluste werden ebenso gemindert (künftige Steuerersparnis).</summary>
        public static double AfterTax(double preTax) => preTax * (1 - NormRate);

        /// <summary>Jahresgewinn nach normaler Steuer, ohne die tatsächlichen Steuerzahlungen.</summary>
        public static double NetYear(bool lastYear) => AfterTax(PreTaxYear(lastYear));

        // ------------------------------------------------------------------ Vorauszahlungen herabsetzen (seit 1.10)
        static readonly int[] PrepayMonths = { 3, 6, 9, 12 };

        /// <summary>Nächste Vorauszahlung je Quartal (herabgesetzt oder ein Viertel der Vorjahressteuer).</summary>
        public static double PrepayQuarterNow => S == null ? 0 : T.PrepayYear == G.Year && T.PrepayQuarter >= 0 ? T.PrepayQuarter : T.LastYearTax / 4.0;

        /// <summary>Noch ausstehende Vorauszahlungstermine in diesem Jahr.</summary>
        public static int PrepaymentsLeft => PrepayMonths.Count(m => m > G.Month);

        public static bool PrepayAdjusted => S != null && T.PrepayYear == G.Year && T.PrepayQuarter >= 0;

        /// <summary>
        /// Antrag auf Herabsetzung beim Finanzamt: Läuft das Jahr schlechter als das Vorjahr, werden die Vorauszahlungen
        /// an die hochgerechnete Steuer angepasst; zu viel Gezahltes kommt sofort zurück. Höchstens alle drei Monate.
        /// Fällt die Steuer am Jahresende doch höher aus, kostet die Nachzahlung 3 % Zinsen.
        /// </summary>
        public static string AdjustPrepayments()
        {
            if (S == null || !Cfg.Taxes.Value) return Loc.T("Steuern sind deaktiviert.", "Taxes are disabled.");
            int since = G.Now - T.PrepayAdjustWeek;
            if (since >= 0 && since < 12) return Loc.T("Ein neuer Antrag ist erst drei Monate nach dem letzten möglich.", "A new request is only possible three months after the last one.");
            double est = Math.Max(0, EstimateYearTax(out _, out _, out _));
            int left = PrepaymentsLeft;
            double refund = Math.Max(0, T.Prepaid - est);
            double perQ = left > 0 ? Math.Max(0, est - T.Prepaid) / left : 0;
            double cur = PrepayQuarterNow;
            if (refund < 1 && (left == 0 || perQ >= cur - 1))
                return Loc.T("Die hochgerechnete Steuer liegt nicht unter deinen Vorauszahlungen – das Finanzamt sieht keinen Grund zur Herabsetzung.", "The projected tax isn't below your prepayments – the tax office sees no reason to reduce them.");
            T.PrepayYear = G.Year; T.PrepayQuarter = perQ; T.PrepayAdjustWeek = G.Now;
            if (refund >= 1) { G.Earn(refund, Book.TaxRefund, "tax.prepay.refund"); T.Prepaid -= refund; }
            News.Add(Loc.T($"Finanzamt setzt die Vorauszahlungen {G.Year} herab: künftig {G.MoneyShort(perQ)} pro Quartal" + (refund >= 1 ? $", Erstattung {G.MoneyShort(refund)}." : "."),
                           $"Tax office reduces the {G.Year} prepayments: {G.MoneyShort(perQ)} per quarter from now on" + (refund >= 1 ? $", refund {G.MoneyShort(refund)}." : ".")), News.Tax, G.PlayerId, true);
            return null;
        }

        /// <summary>Gewinn vor Steuern (ohne Kapitalbewegungen) – laufendes Jahr oder abgeschlossenes Vorjahr.</summary>
        public static double ProfitBeforeTax(bool lastYear = false)
        {
            long p = 0; try { p = lastYear ? G.M.finanzenJahrLast_GetGewinn() : G.M.finanzenJahr_GetGewinn(); } catch { }
            var arr = lastYear ? G.M.finanzenJahrLast : G.M.finanzenJahr;
            double taxesBooked = arr[(int)Book.Taxes];
            double refunds = arr[(int)Book.TaxRefund];
            return p + taxesBooked - refunds + T.RealizedGains;
        }

        public static double EstimateYearTax(out double taxable, out double credits, out double lossUse)
        {
            double profit = ProfitBeforeTax() * 12.0 / Math.Max(1, G.Month);
            return Compute(profit, out taxable, out credits, out lossUse, false, G.M.finanzenJahr[3] * 12.0 / Math.Max(1, G.Month));
        }

        static double Compute(double profit, out double taxable, out double credits, out double lossUse, bool apply, double research)
        {
            taxable = profit; lossUse = 0; credits = 0;
            if (profit > 0 && T.LossCarry > 0)
            {
                double basic = 1e6 * Econ.Cpi();
                double maxUse = G.CountryId == 5 ? Math.Min(profit, basic + Math.Max(0, profit - basic) * 0.6) : profit;
                lossUse = Math.Min(T.LossCarry, maxUse);
                taxable -= lossUse;
            }
            credits = research * Econ.ResearchCredit(G.CountryId, G.YearF);
            double tax = Math.Max(0, taxable) * EffectiveRate - credits;
            if (apply)
            {
                if (lossUse > 0) T.LossCarry -= lossUse;
                if (profit < 0) T.LossCarry += -profit;
            }
            return Math.Max(0, tax);
        }

        // ------------------------------------------------------------------ Ablauf
        public static void MonthPost()
        {
            if (!Cfg.Taxes.Value) return;
            double fee = AdvisorFeeMonthly();
            if (fee > 0) G.Pay(fee, Book.Fees, "tax.advisor");
            if (T.Holding && G.Month == 1) G.Pay(HoldingYearlyCost(), Book.Fees, "tax.holding");
            // Vorauszahlungen im März, Juni, September, Dezember
            if (G.Month == 3 || G.Month == 6 || G.Month == 9 || G.Month == 12)
            {
                double q = PrepayQuarterNow;
                if (q > 0) { G.Pay(q, Book.Taxes, "tax.prepay"); T.Prepaid += q; }
            }
        }

        /// <summary>Jahresabrechnung für das abgeschlossene Vorjahr (im Januar, Zahlung im neuen Jahr).</summary>
        public static void YearEnd()
        {
            if (!Cfg.Taxes.Value) { T.RealizedGains = 0; return; }
            double profit = ProfitBeforeTax(true);
            double baseRateTax = Math.Max(0, profit) * StatutoryRate;
            double tax = Compute(profit, out double taxable, out double credits, out double lossUse, true, G.M.finanzenJahrLast[3]);
            double settle = tax - T.Prepaid;
            if (settle > 0) G.Pay(settle, Book.Taxes, "tax.settle");
            // Herabgesetzte Vorauszahlungen, aber doch Nachzahlung: Zinsen wie beim Finanzamt
            if (settle > 0 && T.PrepayYear == G.Year - 1 && T.PrepayQuarter >= 0) G.Pay(settle * 0.03, Book.Fees, "tax.interest");
            else if (settle < 0) G.Earn(-settle, Book.TaxRefund, "tax.refund");
            if (T.Holding) T.AggressiveSavings += Math.Max(0, baseRateTax * (1 - HoldingFactor()));
            var y = new TaxYear
            {
                Year = G.Year - 1, Profit = profit, Taxable = taxable, LossUsed = lossUse, Rate = EffectiveRate, Tax = tax, Credits = credits,
                Prepaid = T.Prepaid, Settlement = settle, Payroll = T.PayrollYear,
            };
            T.History.Add(y);
            if (T.History.Count > 60) T.History.RemoveAt(0);
            T.LastYearTax = tax; T.Prepaid = 0; T.RealizedGains = 0; T.PayrollYear = 0; T.PrepayQuarter = -1;
            string msg = settle >= 0
                ? Loc.T($"Steuerbescheid {G.Year - 1}: {G.MoneyShort(tax)} Steuern ({G.Pct(EffectiveRate)} effektiv), Nachzahlung {G.MoneyShort(settle)}.", $"Tax assessment {G.Year - 1}: {G.MoneyShort(tax)} tax ({G.Pct(EffectiveRate)} effective), additional payment {G.MoneyShort(settle)}.")
                : Loc.T($"Steuerbescheid {G.Year - 1}: {G.MoneyShort(tax)} Steuern, Erstattung {G.MoneyShort(-settle)}.", $"Tax assessment {G.Year - 1}: {G.MoneyShort(tax)} tax, refund {G.MoneyShort(-settle)}.");
            News.Add(msg, News.Tax, G.PlayerId, true);
        }

        public static void YearStart()
        {
            if (!Cfg.Taxes.Value) return;
            // Steuerreformen ankündigen
            double prev = Econ.CorporateTax(G.CountryId, G.Year - 1), now = Econ.CorporateTax(G.CountryId, G.Year);
            if (Math.Abs(prev - now) >= 0.02)
                News.Add(Loc.T($"Steuerreform in {Econ.CountryName(G.CountryId)}: Unternehmenssteuer jetzt {G.Pct(now)} (vorher {G.Pct(prev)}).", $"Tax reform in {Econ.CountryName(G.CountryId)}: corporate tax now {G.Pct(now)} (was {G.Pct(prev)})."), News.Tax, G.PlayerId, true);
            if (G.Year == 2024 && T.Holding) News.Add(Loc.T("Globale Mindeststeuer (15 %) tritt in Kraft – die Lizenz-Holding lohnt sich kaum noch.", "Global minimum tax (15%) takes effect – the licensing holding barely pays off anymore."), News.Tax, G.PlayerId, true);
            // Betriebsprüfung
            double rev = Market.PlayerRevenueTTM();
            double p = 0.04 + (T.Holding ? 0.1 : 0) + Math.Min(0.08, rev / (1e9 * Econ.Cpi()) * 0.02) - T.Advisor * 0.015;
            if (G.Year - T.LastAuditYear >= 3 && G.Chance(p))
            {
                T.LastAuditYear = G.Year;
                double findings = T.AggressiveSavings * (T.Holding ? G.Rand(0.2, 0.6) : G.Rand(0, 0.15));
                double last = T.History.Count > 0 ? T.History[T.History.Count - 1].Taxable : 0;
                findings += Math.Max(0, last) * G.Rand(0, 0.015) * StatutoryRate;
                findings *= T.Advisor == 2 ? 0.5 : T.Advisor == 1 ? 0.7 : 1;
                double interest = findings * 0.06 * 2;
                double total = findings + interest;
                T.AggressiveSavings *= 0.3;
                var d = Decisions.Push("tax_audit", Loc.T("Betriebsprüfung", "Tax audit"),
                    total > 1 ? Loc.T($"Das Finanzamt hat die letzten Jahre geprüft und fordert {G.MoneyShort(findings)} Steuern plus {G.MoneyShort(interest)} Zinsen nach." + (T.Holding ? " Die Presse berichtet über deine Steuerkonstruktion." : ""),
                                      $"The tax office audited the past years and demands {G.MoneyShort(findings)} in back taxes plus {G.MoneyShort(interest)} interest." + (T.Holding ? " The press reports on your tax structure." : ""))
                              : Loc.T("Das Finanzamt hat die letzten Jahre geprüft – ohne Beanstandungen.", "The tax office audited the past years – no findings."),
                    total > 1 ? Loc.T($"Zahlen ({G.MoneyShort(total)})", $"Pay ({G.MoneyShort(total)})") : Loc.T("OK", "OK"),
                    total > 1 ? Loc.T("Einspruch einlegen (Ausgang ungewiss)", "Appeal (uncertain outcome)") : Loc.T("OK", "OK"));
                d.X = total;
            }
        }

        static void OnAudit(Decision d, int opt)
        {
            double total = d.X;
            if (total <= 1) return;
            if (opt == 1)
            {
                double fee = total * 0.08 + 50000 * Econ.Cpi();
                G.Pay(fee, Book.Fees, "tax.auditfee");
                if (G.Chance(0.4 + T.Advisor * 0.1)) { News.Add(Loc.T("Einspruch erfolgreich – die Nachforderung wurde halbiert.", "Appeal successful – the claim was halved."), News.Tax, G.PlayerId, true); total *= 0.5; }
                else { News.Add(Loc.T("Einspruch abgewiesen.", "Appeal rejected."), News.Tax, G.PlayerId, true); total *= 1.05; }
            }
            G.Pay(total, Book.Taxes, "tax.audit");
            if (T.Holding) { Reputation.Change(-4, Loc.T("Steuerskandal", "Tax scandal")); Market.Player.PendingShock -= 0.03; }
        }

        // ------------------------------------------------------------------ Spieleförderung
        public static string ApplyGrant(double projectBudget)
        {
            double rate = Econ.GamesFunding(G.CountryId, G.YearF, out double cap, out string name);
            if (rate <= 0) return Loc.T("In deinem Land gibt es (noch) keine Spieleförderung.", "There is no games funding in your country (yet).");
            if (T.GrantYear == G.Year) return Loc.T("Du hast dieses Jahr schon einen Antrag gestellt.", "You already applied this year.");
            T.GrantYear = G.Year;
            G.Pay(15000 * Econ.Cpi(), Book.Fees, "grant.fee");
            double chance = 0.55 + (S.Rep.Trust - 50) / 200.0;
            if (!G.Chance(chance)) return Loc.T($"{name}: Antrag abgelehnt. Nächstes Jahr erneut versuchen.", $"{name}: application rejected. Try again next year.");
            double amount = Math.Min(cap, projectBudget * rate);
            G.Earn(amount, Book.MiscIncome, "grant");
            T.GrantClaim += amount;
            News.Add(Loc.T($"{name}: {G.MoneyShort(amount)} Förderung bewilligt.", $"{name}: {G.MoneyShort(amount)} funding approved."), News.Tax, G.PlayerId, true);
            return Loc.T($"Bewilligt: {G.MoneyShort(amount)}", $"Approved: {G.MoneyShort(amount)}");
        }
    }
}
