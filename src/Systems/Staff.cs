using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Personal: Gehaltsniveau, Tarifverträge mit Betriebszugehörigkeit, Gehaltsverzicht,
    /// Besserungsschein, Boni, Kurzarbeit und Streiks.
    /// </summary>
    public static class Staff
    {
        static ModState S => State.S;
        static PersonnelState P => S.Staff;
        public static float WorkFactor = 1f;

        public static readonly string[] ProfNames =
        {
            "Game Designer|Game designers", "Programmierer|Programmers", "Grafiker|Graphics artists", "Sounddesigner|Sound artists",
            "Bürokräfte|Office workers", "Tester|Game testers", "Techniker|Technicians", "Forscher|Researchers",
        };

        public static void RegisterHandlers()
        {
            Decisions.Register("union_demand", OnUnionDemand);
            Decisions.Register("strike", (d, o) => { });
        }

        public static IEnumerable<characterScript> Workers => G.Employees.Where(c => c.perks == null || c.perks.Length == 0 || !c.perks[0]);

        public static double TenureYears(characterScript c)
        {
            if (!P.HireWeek.TryGetValue(c.myID, out int w)) return 0;
            return Math.Max(0, (G.Now - w) / 48.0);
        }

        public static double Seniority(characterScript c)
        {
            if (P.Tarif == null) return 1;
            return 1 + Math.Min(P.Tarif.SeniorityCap, Math.Floor(TenureYears(c)) * P.Tarif.SeniorityStep);
        }

        public static int ModifySalary(characterScript c, int salary)
        {
            if (c.perks != null && c.perks.Length > 0 && c.perks[0]) return salary;
            double f = P.Level * P.CumulativeRaise;
            int prof = Mathf.Clamp(c.beruf, 0, P.ProfAdj.Length - 1);
            f *= P.ProfAdj[prof];
            f *= Seniority(c);
            if (P.Waiver != null && P.Waiver.Accepted.Contains(c.myID)) f *= 1 - P.Waiver.Pct;
            if (P.Kurzarbeit) f *= 1 - P.KurzPct * 0.8;
            f *= Workforce.SalaryFactor;
            return Math.Max(1, (int)Math.Round(salary * f));
        }

        public static void AdjustMotivation(double delta, Func<characterScript, bool> filter = null)
        {
            foreach (var c in Workers)
            {
                if (filter != null && !filter(c)) continue;
                c.s_motivation = Mathf.Clamp(c.s_motivation + (float)delta, 0f, 100f);
            }
        }

        public static double AvgMotivation()
        {
            var w = Workers.ToList();
            return w.Count == 0 ? 50 : w.Average(c => c.s_motivation);
        }

        public static double MonthlyPayroll() => Workers.Sum(c => (double)c.GetGehalt());

        // ------------------------------------------------------------------ Gehaltsobergrenze (seit 1.12.8)
        static bool _noCap;
        public static bool IsStar(int legend, bool[] perks) => legend >= 0 || (perks != null && perks.Length > 1 && perks[1]);

        /// <summary>
        /// Deckelt ein Gehalt (Grundgehalt, Bewerberforderung und ausgezahltes Gehalt). Weil auch das Grundgehalt gedeckelt
        /// ist, fordert niemand über der Grenze eine Erhöhung; Motivation und Vertrauen hängen nur am Gehaltsniveau.
        /// </summary>
        public static int ApplyCap(int salary, int legend, bool[] perks)
        {
            if (_noCap || salary <= 0 || S?.Staff == null || !P.CapOn) return salary;
            if (!P.CapStars && IsStar(legend, perks)) return salary;
            return Math.Min(salary, (int)Math.Round(P.SalaryCap));
        }

        /// <summary>
        /// Neue Grenze übernehmen. Wer bisher an der Grenze hing oder jetzt darüber liegt, bekommt sein Grundgehalt direkt
        /// neu berechnet – so löst auch ein Anheben der Grenze keine Welle von Gehaltsverhandlungen aus.
        /// </summary>
        public static void SetCap(bool on, double cap, bool stars)
        {
            double oldCap = P.CapOn ? P.SalaryCap : double.MaxValue;
            P.CapOn = on; P.SalaryCap = G.Clamp(cap, 100, 1e8); P.CapStars = stars;
            foreach (var c in Workers)
            {
                try { if (c.gehalt >= oldCap - 1 || (on && c.gehalt > P.SalaryCap)) c.gehalt = c.CalcGehalt(); } catch { }
            }
        }

        /// <summary>Wie viele gerade gedeckelt sind und was das pro Monat spart.</summary>
        public static void CapEffect(out int capped, out double saved)
        {
            capped = 0; saved = 0;
            var w = Workers.ToList();
            var paid = w.Select(c => (double)c.GetGehalt()).ToList();
            _noCap = true;
            try
            {
                for (int i = 0; i < w.Count; i++)
                {
                    // ungedeckelt: Grundgehalt neu ohne Grenze, dazu Gehaltsniveau, Tarif usw.
                    double baseFull = w[i].CalcGehalt();
                    double full = Math.Max(w[i].GetGehalt(), Cfg.Personnel.Value ? ModifySalary(w[i], (int)baseFull) : baseFull);
                    if (full > paid[i] + 0.5) { capped++; saved += full - paid[i]; }
                }
            }
            finally { _noCap = false; }
        }

        /// <summary>
        /// Beim Laden: Passen die gespeicherten Grundgehälter nicht zum eingestellten Modell (Marktgehalt oder Spielformel),
        /// werden sie einmal neu berechnet – sonst behielten Leute aus alten Spielständen ihre Gehälter nach Können (seit 1.12.7).
        /// </summary>
        public static void AfterLoadWages()
        {
            int want = Cfg.MarketWages.Value ? 1 : 0;
            if (S?.X == null || S.X.WageModel == want) return;
            int n = 0;
            foreach (var c in Workers) { try { c.gehalt = c.CalcGehalt(); n++; } catch { } }
            S.X.WageModel = want;
            if (n > 0) Plugin.Log.LogInfo($"Gehälter von {n} Mitarbeitern neu berechnet ({(want == 1 ? "Marktgehalt" : "Formel des Spiels")}).");
        }

        static double MarginTTM()
        {
            double rev = Market.PlayerRevenueTTM();
            return rev > 0 ? Market.PlayerProfitTTM() / rev : 0;
        }

        static bool InCrisis => Market.PlayerProfitTTM() < 0 || G.Money < 0;

        // ------------------------------------------------------------------ Woche
        public static void Weekly()
        {
            if (!Cfg.Personnel.Value) { WorkFactor = 1; return; }
            foreach (var c in G.Employees)
                if (!P.HireWeek.ContainsKey(c.myID))
                    P.HireWeek[c.myID] = S.LastWeeklyTick < 0 || G.Now - S.CreatedWeek < 2 ? G.Now - UnityEngine.Random.Range(0, Math.Min(48 * 6, Math.Max(1, G.Now - 1976 * 48))) : G.Now;
            if (G.Now % 48 == 0)
            {
                var alive = new HashSet<int>(G.Employees.Select(c => c.myID));
                foreach (var k in P.HireWeek.Keys.ToList()) if (!alive.Contains(k)) P.HireWeek.Remove(k);
            }

            // Streiks
            if (P.StrikeWeeks > 0) { P.StrikeWeeks--; WorkFactor = 0.1f; if (P.StrikeWeeks == 0) News.Add(Loc.T("Der Streik ist beendet. Die Arbeit läuft wieder.", "The strike is over. Work resumes."), News.Staff, G.PlayerId, true); }
            else if (P.WarnStrikeWeeks > 0) { P.WarnStrikeWeeks--; WorkFactor = 0.5f; }
            else WorkFactor = P.Kurzarbeit ? (float)(1 - P.KurzPct) : 1f;

            // Kurzarbeit endet
            if (P.Kurzarbeit && G.Now >= P.KurzUntil) { P.Kurzarbeit = false; News.Add(Loc.T("Kurzarbeit beendet.", "Short-time work ended."), News.Staff, G.PlayerId, true); }

            // Gehaltsverzicht endet
            var w = P.Waiver;
            if (w != null && G.Now >= w.UntilWeek)
            {
                if (w.Promise && w.Saved > 0) P.Debts.Add(new WaiverDebt { Amount = w.Saved, SinceWeek = G.Now });
                News.Add(Loc.T($"Der Gehaltsverzicht ist ausgelaufen. Eingespart: {G.MoneyShort(w.Saved)}." + (w.Promise ? " Die Belegschaft erwartet die versprochene Nachzahlung, sobald es wieder gut läuft." : ""),
                               $"The salary waiver has ended. Saved: {G.MoneyShort(w.Saved)}." + (w.Promise ? " Staff expect the promised repayment once business recovers." : "")), News.Staff, G.PlayerId, true);
                P.Waiver = null;
            }

            // Tarifvertrag: kleine Motivationspflege
            if (P.Tarif != null)
            {
                double m = 0.05 + P.Tarif.Benefits * 0.06;
                AdjustMotivation(m);
                if (G.Now >= P.Tarif.EndWeek)
                {
                    News.Add(Loc.T("Der Tarifvertrag ist ausgelaufen. Die Gewerkschaft fordert neue Verhandlungen.", "The collective agreement has expired. The union demands new talks."), News.Staff, G.PlayerId, true);
                    P.Tarif = null; P.UnionPressure = Math.Max(P.UnionPressure, 60);
                }
            }

            // Gewerkschaftsdruck
            double motiv = AvgMotivation();
            double inflation = Econ.Cpi(G.YearF) / Econ.Cpi(G.YearF - 1) - 1;
            double target = 25 + (60 - motiv) * 0.6 + inflation * 400 + (P.Tarif == null ? 15 : -15) + (60 - P.Trust) * 0.3 + Math.Max(0, MarginTTM()) * 40;
            int workers = Workers.Count();
            if (workers < 15) target -= 30;
            P.UnionPressure = G.Clamp(P.UnionPressure + (target - P.UnionPressure) * 0.03, 0, 100);
            if (P.Tarif == null && workers >= 15 && P.UnionPressure > 65 && G.Now - P.LastNegotiationWeek > 24 && P.StrikeWeeks == 0 && !S.Decisions.Any(d => d.Type == "union_demand"))
                PushDemand();

            // Unbezahlte Besserungsscheine
            if (P.Debts.Any(d => !d.Paid) && Market.PlayerProfitTTM() > 0)
            {
                foreach (var d in P.Debts.Where(x => !x.Paid && G.Now - x.SinceWeek > 36))
                {
                    P.Trust = G.Clamp(P.Trust - 0.4, 0, 100);
                    P.UnionPressure = G.Clamp(P.UnionPressure + 0.5, 0, 100);
                }
            }
            P.Trust = G.Clamp(P.Trust + (55 - P.Trust) * 0.003, 0, 100);
        }

        // ------------------------------------------------------------------ Monat / Jahr
        public static void MonthPost()
        {
            if (!Cfg.Personnel.Value && !Cfg.PayrollTaxes.Value) return;
            double payroll = MonthlyPayroll();
            if (Cfg.PayrollTaxes.Value && Cfg.Taxes.Value)
            {
                double tax = payroll * Econ.PayrollTax(G.CountryId);
                if (tax > 0) { G.PayGame(tax, 9, "staff.payroll"); S.Tax.PayrollYear += tax; }
            }
            if (P.Waiver != null)
            {
                double full = 0;
                foreach (var c in Workers) if (P.Waiver.Accepted.Contains(c.myID)) full += c.GetGehalt() / Math.Max(0.01, 1 - P.Waiver.Pct);
                P.Waiver.Saved += full * P.Waiver.Pct;
            }
        }

        public static void YearEnd()
        {
            if (!Cfg.Personnel.Value || P.Tarif == null || P.Tarif.ProfitShare <= 0) return;
            double prof = Taxes.PreTaxYear(true);   // Erfolgsbeteiligung auf den Gewinn vor Steuern
            if (prof <= 0) return;
            double pool = prof * P.Tarif.ProfitShare;
            G.PayGame(pool, 9, "staff.profit");
            AdjustMotivation(Math.Min(15, 4 + P.Tarif.ProfitShare * 200));
            P.Trust = G.Clamp(P.Trust + 4, 0, 100);
            News.Add(Loc.T($"Gewinnbeteiligung laut Tarifvertrag: {G.MoneyShort(pool)} an die Belegschaft.", $"Profit sharing per collective agreement: {G.MoneyShort(pool)} paid to staff."), News.Staff, G.PlayerId, true);
        }

        public static void YearStart()
        {
            if (!Cfg.Personnel.Value || P.Tarif == null) return;
            if (P.Tarif.LastRaiseYear == G.Year) return;
            P.Tarif.LastRaiseYear = G.Year;
            P.CumulativeRaise *= 1 + P.Tarif.YearlyRaise;
            News.Add(Loc.T($"Tariferhöhung: Alle Gehälter steigen um {G.Pct(P.Tarif.YearlyRaise)}.", $"Collective raise: all salaries rise by {G.Pct(P.Tarif.YearlyRaise)}."), News.Staff, G.PlayerId);
        }

        // ------------------------------------------------------------------ Tarifverhandlung
        public static TarifDemand CurrentDemand()
        {
            if (P.Demand != null && P.Demand.ValidUntil >= G.Now) return P.Demand;
            double inflation = Math.Max(0, Econ.Cpi(G.YearF) / Econ.Cpi(G.YearF - 1) - 1);
            double margin = Math.Max(0, MarginTTM());
            var d = new TarifDemand
            {
                YearlyRaise = Math.Round(G.Clamp(inflation + 0.01 + margin * 0.05 + (60 - AvgMotivation()) * 0.0005, 0.01, 0.12), 3),
                SeniorityStep = margin > 0.1 ? 0.015 : 0.01,
                ProfitShare = margin > 0.05 ? Math.Round(Math.Min(0.05, margin * 0.1), 3) : 0,
                Benefits = 1,
                Years = 2,
                ValidUntil = G.Now + 12,
            };
            P.Demand = d;
            return d;
        }

        static void PushDemand()
        {
            var d = CurrentDemand();
            Decisions.Push("union_demand", Loc.T("Die Gewerkschaft fordert einen Tarifvertrag", "The union demands a collective agreement"),
                Loc.T($"Die Belegschaft ist unruhig (Gewerkschaftsdruck {P.UnionPressure:0}). Forderung: {G.Pct(d.YearlyRaise)} Gehaltsplus pro Jahr, {G.Pct(d.SeniorityStep)} pro Dienstjahr, {G.Pct(d.ProfitShare)} Gewinnbeteiligung, Laufzeit {d.Years} Jahre.\nVerhandeln kannst du im Fenster „Personal & Tarif“.",
                      $"Staff are restless (union pressure {P.UnionPressure:0}). Demand: {G.Pct(d.YearlyRaise)} raise per year, {G.Pct(d.SeniorityStep)} per year of service, {G.Pct(d.ProfitShare)} profit share, term {d.Years} years.\nYou can negotiate in the \"Staff & Wages\" window."),
                Loc.T("Forderung annehmen", "Accept demand"), Loc.T("Später verhandeln", "Negotiate later"), Loc.T("Ablehnen", "Reject"));
        }

        static void OnUnionDemand(Decision d, int opt)
        {
            var dem = CurrentDemand();
            if (opt == 0) Sign(new TarifContract { YearlyRaise = dem.YearlyRaise, SeniorityStep = dem.SeniorityStep, SeniorityCap = 0.15, ProfitShare = dem.ProfitShare, Benefits = dem.Benefits }, dem.Years);
            else if (opt == 2) { P.Trust = G.Clamp(P.Trust - 6, 0, 100); MaybeStrike(0.6); }
            P.LastNegotiationWeek = G.Now;
        }

        public static double AcceptChance(TarifContract offer, int years)
        {
            var d = CurrentDemand();
            double score = (offer.YearlyRaise - d.YearlyRaise) * 45 + (offer.SeniorityStep - d.SeniorityStep) * 40 + (offer.ProfitShare - d.ProfitShare) * 15
                         + (offer.Benefits - d.Benefits) * 0.35 + (offer.SeniorityCap - 0.1) * 3 + (P.Trust - 50) / 60.0 - (years - d.Years) * 0.1;
            return 1 / (1 + Math.Exp(-(score * 3 + 0.3)));
        }

        public static string Negotiate(TarifContract offer, int years, out bool accepted)
        {
            accepted = false;
            if (P.Tarif != null) return Loc.T("Es gilt bereits ein Tarifvertrag.", "A collective agreement is already in force.");
            if (P.StrikeWeeks > 0) return Loc.T("Während des Streiks wird nicht verhandelt.", "No talks during the strike.");
            if (G.Now - P.LastNegotiationWeek < 2) return Loc.T("Die nächste Verhandlungsrunde ist erst in ein paar Wochen möglich.", "The next round of talks is only possible in a few weeks.");
            P.LastNegotiationWeek = G.Now;
            double p = AcceptChance(offer, years);
            if (G.Chance(p)) { accepted = true; Sign(offer, years); return Loc.T("Einigung erzielt! Der Tarifvertrag gilt ab sofort.", "Agreement reached! The collective agreement is in force."); }
            P.Trust = G.Clamp(P.Trust - 2, 0, 100);
            if (p < 0.25) { MaybeStrike(0.5); return Loc.T("Die Gewerkschaft lehnt empört ab.", "The union angrily rejects the offer."); }
            P.Demand.YearlyRaise = Math.Max(offer.YearlyRaise, P.Demand.YearlyRaise - 0.003);
            return Loc.T("Abgelehnt – die Gewerkschaft zeigt sich aber gesprächsbereit und senkt ihre Forderung leicht.", "Rejected – but the union is open to talks and lowers its demand slightly.");
        }

        static void Sign(TarifContract t, int years)
        {
            t.StartWeek = G.Now; t.EndWeek = G.Now + Math.Max(1, years) * 48; t.LastRaiseYear = G.Year;
            P.Tarif = t;
            P.UnionPressure = 15;
            P.Trust = G.Clamp(P.Trust + 8, 0, 100);
            AdjustMotivation(5 + t.Benefits * 3);
            News.Add(Loc.T($"Tarifvertrag unterzeichnet: {G.Pct(t.YearlyRaise)} pro Jahr, {G.Pct(t.SeniorityStep)} je Dienstjahr (max. {G.Pct(t.SeniorityCap, 0)}), {G.Pct(t.ProfitShare)} Gewinnbeteiligung, {years} Jahre.",
                           $"Collective agreement signed: {G.Pct(t.YearlyRaise)} per year, {G.Pct(t.SeniorityStep)} per year of service (max {G.Pct(t.SeniorityCap, 0)}), {G.Pct(t.ProfitShare)} profit share, {years} years."), News.Staff, G.PlayerId, true);
        }

        static void MaybeStrike(double p)
        {
            if (Workers.Count() < 15) return;
            if (!G.Chance(p)) return;
            if (P.UnionPressure > 80 && G.Chance(0.5))
            {
                P.StrikeWeeks = UnityEngine.Random.Range(2, 5);
                News.Add(Loc.T($"STREIK! Die Belegschaft legt für {P.StrikeWeeks} Wochen die Arbeit nieder.", $"STRIKE! Staff walk out for {P.StrikeWeeks} weeks."), News.Staff, G.PlayerId, true);
                Reputation.Change(-2, Loc.T("Streik", "Strike"));
            }
            else
            {
                P.WarnStrikeWeeks = 1;
                News.Add(Loc.T("Warnstreik: Eine Woche läuft die Arbeit nur mit halber Kraft.", "Warning strike: work runs at half speed for a week."), News.Staff, G.PlayerId, true);
            }
        }

        // ------------------------------------------------------------------ Gehaltsverzicht
        public class WaiverPreview { public int Yes, No; public double Savings; }

        static double WaiverProb(characterScript c, double pct, int months, bool promise)
        {
            double crisis = InCrisis ? 1.0 : -0.8;
            double x = (c.s_motivation - 50) / 15.0 + (P.Trust - 50) / 20.0 + crisis + TenureYears(c) * 0.08 - pct * 8 - (months - 3) * 0.12 + (promise ? 0.6 : 0);
            x -= P.Debts.Count(d => !d.Paid) * 0.8;
            return 1 / (1 + Math.Exp(-x));
        }

        public static WaiverPreview PreviewWaiver(double pct, int months, bool promise)
        {
            var r = new WaiverPreview();
            foreach (var c in Workers)
            {
                double p = WaiverProb(c, pct, months, promise);
                if (p >= 0.5) { r.Yes++; r.Savings += c.GetGehalt() * pct * months; } else r.No++;
            }
            return r;
        }

        public static string RequestWaiver(double pct, int months, bool promise)
        {
            if (P.Waiver != null) return Loc.T("Es läuft bereits ein Gehaltsverzicht.", "A salary waiver is already running.");
            var w = new Waiver { Pct = G.Clamp(pct, 0.05, 0.5), StartWeek = G.Now, UntilWeek = G.Now + months * 4, Promise = promise };
            foreach (var c in Workers)
            {
                if (G.Chance(WaiverProb(c, w.Pct, months, promise))) w.Accepted.Add(c.myID); else w.Declined.Add(c.myID);
            }
            var acc = new HashSet<int>(w.Accepted);
            AdjustMotivation(promise ? -3 : -7, c => acc.Contains(c.myID));
            AdjustMotivation(-2, c => !acc.Contains(c.myID));
            P.Trust = G.Clamp(P.Trust + (InCrisis ? (promise ? 2 : -2) : -8), 0, 100);
            P.Waiver = w.Accepted.Count > 0 ? w : null;
            int total = w.Accepted.Count + w.Declined.Count;
            News.Add(Loc.T($"Gehaltsverzicht: {w.Accepted.Count} von {total} Mitarbeitenden verzichten {months} Monate auf {G.Pct(w.Pct, 0)} ihres Gehalts.", $"Salary waiver: {w.Accepted.Count} of {total} employees give up {G.Pct(w.Pct, 0)} of their pay for {months} months."), News.Staff, G.PlayerId, true);
            if (!InCrisis) News.Add(Loc.T("Die Belegschaft versteht nicht, warum sie verzichten soll, obwohl die Firma Gewinn macht.", "Staff don't understand why they should give up pay while the company makes a profit."), News.Staff, G.PlayerId);
            return null;
        }

        public static double OpenDebt => P.Debts.Where(d => !d.Paid).Sum(d => d.Amount);

        public static string RepayDebts()
        {
            double sum = OpenDebt;
            if (sum <= 0) return Loc.T("Keine offenen Nachzahlungen.", "No outstanding repayments.");
            if (!G.CanPay(sum)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(sum, 9, "staff.debt");
            foreach (var d in P.Debts) d.Paid = true;
            P.Trust = G.Clamp(P.Trust + 12, 0, 100);
            AdjustMotivation(10);
            News.Add(Loc.T($"Versprochene Nachzahlung geleistet: {G.MoneyShort(sum)}. Die Belegschaft ist erleichtert.", $"Promised repayment made: {G.MoneyShort(sum)}. Staff are relieved."), News.Staff, G.PlayerId, true);
            return null;
        }

        // ------------------------------------------------------------------ Boni & Kurzarbeit
        public static double BonusCost(double monthsOfSalary) => MonthlyPayroll() * monthsOfSalary;

        public static string PayBonus(double monthsOfSalary)
        {
            double cost = BonusCost(monthsOfSalary);
            if (cost <= 0) return Loc.T("Keine Mitarbeitenden.", "No employees.");
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(cost, 9, "staff.bonus");
            double recency = G.Now - P.LastBonusWeek < 24 ? 0.5 : 1;
            AdjustMotivation(Math.Min(25, monthsOfSalary * 18 * recency));
            P.Trust = G.Clamp(P.Trust + monthsOfSalary * 8 * recency, 0, 100);
            P.UnionPressure = G.Clamp(P.UnionPressure - monthsOfSalary * 10, 0, 100);
            P.LastBonusWeek = G.Now;
            News.Add(Loc.T($"Bonus ausgezahlt: {G.MoneyShort(cost)} an die Belegschaft.", $"Bonus paid: {G.MoneyShort(cost)} to staff."), News.Staff, G.PlayerId, true);
            return null;
        }

        public static string StartKurzarbeit(double pct, int months)
        {
            if (P.Kurzarbeit) return Loc.T("Kurzarbeit läuft bereits.", "Short-time work is already running.");
            if (!InCrisis) return Loc.T("Kurzarbeit ist nur in einer wirtschaftlichen Krise (Verlust) möglich.", "Short-time work is only possible in a crisis (losses).");
            P.Kurzarbeit = true; P.KurzPct = G.Clamp(pct, 0.1, 0.8); P.KurzUntil = G.Now + months * 4;
            P.Trust = G.Clamp(P.Trust - 2, 0, 100);
            AdjustMotivation(-4);
            News.Add(Loc.T($"Kurzarbeit: Arbeitszeit −{G.Pct(P.KurzPct, 0)} für {months} Monate. Der Staat übernimmt einen Teil der Lohnkosten.", $"Short-time work: hours −{G.Pct(P.KurzPct, 0)} for {months} months. The state covers part of the wages."), News.Staff, G.PlayerId, true);
            return null;
        }

        public static void SetLevel(double level)
        {
            double old = P.Level;
            P.Level = G.Clamp(level, 0.7, 1.6);
            double diff = P.Level - old;
            AdjustMotivation(diff * 60);
            P.Trust = G.Clamp(P.Trust + diff * 40, 0, 100);
        }

        public static void SetProfAdj(int prof, double v)
        {
            double old = P.ProfAdj[prof];
            P.ProfAdj[prof] = G.Clamp(v, 0.7, 1.6);
            AdjustMotivation((P.ProfAdj[prof] - old) * 60, c => c.beruf == prof);
        }
    }
}
