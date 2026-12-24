using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Belegschaft: Entlassungen mit Abfindung nach dem Recht des Firmensitzes, Remote-Arbeit ab 2020
    /// und Mitarbeiterbeteiligung (Aktienoptionen/RSU an der Börse, virtuelle Anteile davor).
    /// </summary>
    public static class Workforce
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        /// <summary>Wöchentlich gecacht, weil GetWorkSpeed sehr oft aufgerufen wird.</summary>
        public static float SpeedFactor = 1f;
        public static float SalaryFactor = 1f;
        public static int Generosity = 1;      // 0 gesetzliches Minimum, 1 branchenüblich, 2 großzügig

        static int _weekFired; static double _weekSeverance; static int _weekFiredWeek = -1;

        // ================================================================== Entlassungen
        static double NoticeDE(double t) => t < 2 ? 1 : t < 5 ? 1 : t < 8 ? 2 : t < 10 ? 3 : t < 12 ? 4 : t < 15 ? 5 : t < 20 ? 6 : 7;

        /// <summary>Abfindung plus bezahlte Kündigungsfrist in Monatsgehältern.</summary>
        public static double SeveranceMonths(int country, double tenure, bool mass, int generosity, out string rule)
        {
            double m;
            switch (country)
            {
                case 5: // Deutschland
                    if (tenure < 0.5) { m = 0.5; rule = Loc.T("Probezeit: zwei Wochen Frist", "Probation: two weeks' notice"); break; }
                    if (!KSchGApplies()) { m = NoticeDE(tenure); rule = Loc.T($"Kleinbetrieb (bis {KSchGThreshold()} Beschäftigte): kein Kündigungsschutzgesetz, nur Frist nach § 622 BGB", $"Small business (up to {KSchGThreshold()} staff): no dismissal protection act, statutory notice only"); break; }
                    m = NoticeDE(tenure) + (mass ? 0.75 : 0.5) * tenure;
                    rule = Loc.T("Kündigungsschutzgesetz: Frist nach § 622 BGB plus 0,5 Monatsgehälter je Jahr" + (mass ? " (Sozialplan: 0,75)" : ""), "Protection against dismissal: statutory notice plus 0.5 months' pay per year" + (mass ? " (social plan: 0.75)" : ""));
                    break;
                case 14: // Österreich
                    m = tenure < 2 ? 1.5 : tenure < 5 ? 2 : tenure < 15 ? 3 : tenure < 25 ? 4 : 5;
                    if (G.Year < 2003) m += tenure >= 25 ? 12 : tenure >= 20 ? 9 : tenure >= 15 ? 6 : tenure >= 10 ? 4 : tenure >= 5 ? 3 : tenure >= 3 ? 2 : 0;
                    rule = G.Year < 2003 ? Loc.T("Kündigungsfrist plus Abfertigung alt", "Notice plus old-style severance") : Loc.T("Kündigungsfrist (Abfertigung neu läuft über die Vorsorgekasse)", "Notice (new-style severance is paid via the fund)");
                    break;
                case 6: // Frankreich
                    m = (tenure < 2 ? 1 : 2) + (G.Year >= 2017 ? (Math.Min(tenure, 10) * 0.25 + Math.Max(0, tenure - 10) / 3.0) : tenure * 0.2);
                    if (mass) m *= 1.5;
                    rule = Loc.T("Préavis plus indemnité légale" + (mass ? " (Sozialplan PSE)" : ""), "Notice plus statutory indemnity" + (mass ? " (PSE plan)" : ""));
                    break;
                case 2: // Großbritannien
                    m = Math.Min(12, Math.Max(1, tenure)) / 4.33 + (tenure >= 2 ? Math.Min(20, tenure) * 0.15 : 0);
                    rule = Loc.T("Kündigungsfrist eine Woche je Jahr, gesetzliche Redundancy Pay (gedeckelt)", "One week's notice per year, capped statutory redundancy pay");
                    break;
                case 0: // USA
                    m = mass && G.Year >= 1989 ? 2 : 0;
                    rule = Loc.T("„At will“: keine gesetzliche Abfindung" + (mass && G.Year >= 1989 ? ", WARN Act: 60 Tage bei Massenentlassung" : ""), "\"At will\": no statutory severance" + (mass && G.Year >= 1989 ? ", WARN Act: 60 days for mass layoffs" : ""));
                    break;
                case 7: // Kanada
                    m = Math.Min(8, Math.Max(1, tenure)) / 4.33 + Math.Min(26, tenure) / 4.33;
                    rule = Loc.T("Kündigungsfrist plus Severance Pay (eine Woche je Jahr)", "Notice plus severance pay (one week per year)");
                    break;
                case 1: // Japan
                    m = 1 + tenure * 0.6 + (mass ? 2 : 0);
                    rule = Loc.T("Strenge Rechtsprechung zur Kündigung: Abfindung über „freiwilliges Ausscheiden“", "Strict dismissal case law: paid via \"voluntary retirement\"");
                    break;
                case 12: // Schweden
                case 15: // Finnland
                    m = tenure < 2 ? 1 : tenure < 4 ? 2 : tenure < 6 ? 3 : tenure < 8 ? 4 : tenure < 10 ? 5 : 6;
                    rule = Loc.T("Lange Kündigungsfristen, keine gesetzliche Abfindung", "Long notice periods, no statutory severance");
                    break;
                case 16: // Schweiz
                    m = tenure < 1 ? 1 : tenure < 10 ? 2 : 3;
                    rule = Loc.T("Kündigungsfrist nach OR, Abfindung nur freiwillig", "Notice under the Code of Obligations, severance voluntary");
                    break;
                case 18: // Niederlande
                    m = (tenure < 5 ? 1 : tenure < 10 ? 2 : tenure < 15 ? 3 : 4) + (G.Year >= 2015 ? tenure / 3.0 : tenure * 0.5);
                    rule = Loc.T("Kündigungsfrist plus Transitievergoeding", "Notice plus transition payment");
                    break;
                case 11: // Polen
                    m = (tenure < 0.5 ? 0.5 : tenure < 3 ? 1 : 3) + (mass ? (tenure < 2 ? 1 : tenure < 8 ? 2 : 3) : 0);
                    rule = Loc.T("Kündigungsfrist, Abfindung bei Massenentlassung", "Notice, severance for mass layoffs");
                    break;
                default:
                    m = 1 + tenure * 0.3;
                    rule = Loc.T("Kündigungsfrist plus übliche Abfindung", "Notice plus customary severance");
                    break;
            }
            if (generosity == 1) m += country == 0 ? 1 + tenure * 0.5 : 0.5;   // USA: üblich zwei Wochen je Jahr
            if (generosity == 2) m += country == 0 ? 3.5 + tenure * 0.5 : 1 + tenure * 0.25;
            return Math.Max(0, m);
        }

        /// <summary>Schwellenwert des Kündigungsschutzgesetzes (Kleinbetriebsklausel).</summary>
        public static int KSchGThreshold() => (G.YearF >= 1996.75 && G.YearF < 1999) || G.YearF >= 2004 ? 10 : 5;
        public static bool KSchGApplies() => Staff.Workers.Count() > KSchGThreshold();

        public static bool MassLayoff(int extra = 0)
        {
            int recent = X.Layoffs.Where(l => G.Now - l.Week < 12).Sum(l => l.Count) + extra;
            int staff = Math.Max(1, Staff.Workers.Count() + recent);
            return recent >= 20 || recent >= staff * 0.1;
        }

        /// <summary>Kurz vor dem Löschen der Figur durch das Spiel (Spieler entlässt).</summary>
        public static void OnFired(characterScript c)
        {
            if (!Cfg.Workforce.Value) return;
            if (_weekFiredWeek != G.Now) { _weekFiredWeek = G.Now; _weekFired = 0; _weekSeverance = 0; }
            double tenure = Staff.TenureYears(c);
            bool mass = MassLayoff(_weekFired + 1);
            double months = SeveranceMonths(G.CountryId, tenure, mass, Generosity, out _);
            double pay = months * Math.Max(0, c.GetGehalt());
            if (pay > 0) G.Pay(pay, Book.Severance, "layoff");
            _weekFired++; _weekSeverance += pay;
            var rec = X.Layoffs.LastOrDefault(l => l.Week == G.Now);
            if (rec == null) { rec = new LayoffRecord { Week = G.Now, Country = G.CountryId }; X.Layoffs.Add(rec); if (X.Layoffs.Count > 60) X.Layoffs.RemoveAt(0); }
            rec.Count++; rec.Severance += pay;
            // Kündigungsschutzklage bei Minimalabfindung
            if (Generosity == 0 && ((G.CountryId == 5 && KSchGApplies()) || G.CountryId == 6 || G.CountryId == 1) && tenure >= 0.5 && G.Chance(0.15))
                Legal.LabourSuit(pay, tenure);
        }

        /// <summary>Wochenende: Auswirkungen der Entlassungen dieser Woche.</summary>
        static void ProcessWeekLayoffs()
        {
            var rec = X.Layoffs.LastOrDefault(l => l.Week == G.Now - 1 || l.Week == G.Now);
            if (rec == null || rec.Share > 0) return;
            int staff = Math.Max(1, Staff.Workers.Count() + rec.Count);
            rec.Share = rec.Count / (double)staff;
            bool wave = G.Year >= 2023 && G.Year <= 2024;
            bool mass = MassLayoff();
            if (!mass && rec.Count < 3) return;
            double stigma = rec.Share * 40 * (wave ? 0.6 : 1) * (Generosity == 0 ? 1.4 : Generosity == 2 ? 0.6 : 1);
            if (G.CountryId == 1) stigma *= 1.6;
            X.LayoffStigma = G.Clamp(X.LayoffStigma + stigma, 0, 100);
            Reputation.Change(-Math.Min(12, stigma * 0.4), Loc.T("Entlassungswelle", "Layoff wave"));
            Staff.AdjustMotivation(-Math.Min(15, rec.Share * 40 + 2));
            S.Staff.Trust = G.Clamp(S.Staff.Trust - Math.Min(20, rec.Share * 35), 0, 100);
            if (OwnCorp.IsPublic)
            {
                double shock = Market.PlayerProfitTTM() < 0 ? Math.Min(0.04, rec.Share * 0.12) : 0.008;
                OwnCorp.Me.PendingShock += shock;
            }
            News.Add(Loc.T($"{G.CompanyName} entlässt {rec.Count} Beschäftigte ({G.Pct(rec.Share, 0)} der Belegschaft). Abfindungen: {G.MoneyShort(rec.Severance)}." + (wave ? " Die Branche erlebt gerade eine Entlassungswelle." : ""),
                           $"{G.CompanyName} lays off {rec.Count} employees ({G.Pct(rec.Share, 0)} of staff). Severance: {G.MoneyShort(rec.Severance)}." + (wave ? " The industry is going through a wave of layoffs." : "")), News.Staff, G.PlayerId, true);
        }

        public static double LayoffPreview(int count, out string rule, out double perHead)
        {
            var w = Staff.Workers.ToList();
            double avgT = w.Count > 0 ? w.Average(c => Staff.TenureYears(c)) : 1;
            double avgS = w.Count > 0 ? w.Average(c => (double)c.GetGehalt()) : Econ.AvgWage(G.YearF) / 12;
            bool mass = MassLayoff(count);
            double m = SeveranceMonths(G.CountryId, avgT, mass, Generosity, out rule);
            perHead = m * avgS;
            return perHead * count;
        }

        // ================================================================== Remote-Arbeit
        public static bool RemoteAvailable => G.Year >= 2020;
        public static string RemoteName(int m) => m == 0 ? Loc.T("Büro", "Office") : m == 1 ? Loc.T("Hybrid (2–3 Tage Büro)", "Hybrid (2–3 office days)") : Loc.T("Remote-first", "Remote-first");

        public static double OfficeCostFactor()
        {
            if (S == null) return 1;
            double f = Board.OfficeFactor();
            if (Cfg.Workforce.Value) f *= X.Remote == 1 ? 0.85 : X.Remote == 2 ? 0.65 : 1;
            return f;
        }

        public static double SwitchCost(int mode)
        {
            int n = Staff.Workers.Count();
            if (mode == 0) return 0;
            return n * (mode == 1 ? 800 : 1500) * Econ.Cpi();
        }

        public static string SetRemote(int mode)
        {
            if (!Cfg.Workforce.Value) return Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.");
            if (mode > 0 && !RemoteAvailable) return Loc.T("Remote-Arbeit setzt sich erst mit der Pandemie ab 2020 durch.", "Remote work only takes off with the pandemic from 2020.");
            if (mode == X.Remote) return null;
            double cost = SwitchCost(mode) - SwitchCost(X.Remote) * 0.5;
            if (cost > 0) { if (!G.CanSpend(cost)) return Loc.T("Nicht genug Geld für die Ausstattung.", "Not enough money for equipment."); G.Pay(cost, Book.MiscExpense, "remote.equip"); }
            bool rto = mode < X.Remote && X.RemoteSince >= 0 && G.Now - X.RemoteSince > 24;
            if (rto)
            {
                double hit = (X.Remote - mode) * 6;
                Staff.AdjustMotivation(-hit);
                S.Staff.Trust = G.Clamp(S.Staff.Trust - hit, 0, 100);
                News.Add(Loc.T($"Rückkehr ins Büro: Unmut in der Belegschaft von {G.CompanyName}.", $"Return to office: discontent among {G.CompanyName} staff."), News.Staff, G.PlayerId, true);
            }
            X.Remote = mode; X.RemoteSince = G.Now;
            return null;
        }

        // ================================================================== Mitarbeiterbeteiligung
        public static bool Public => OwnCorp.IsPublic;

        public static double CompanyValue() => Public ? OwnCorp.Me.MarketCap : Market.PlayerValuation();

        public static string StartPlan(double poolPct)
        {
            if (!Cfg.Workforce.Value) return Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.");
            var e = X.Equity;
            if (G.Year < 1980) return Loc.T("Mitarbeiterbeteiligungen sind in der Spielebranche erst ab den 1980ern verbreitet.", "Employee equity only spreads in games from the 1980s.");
            e.Active = true; e.PoolPct = G.Clamp(poolPct, 0.0025, 0.05); e.Kind = Public ? 0 : 1;
            if (e.StartWeek < 0) e.StartWeek = G.Now;
            Grant();
            News.Add(Loc.T($"{G.CompanyName} beteiligt die Belegschaft: jährlich {G.Pct(e.PoolPct, 1)} der Anteile ({(e.Kind == 0 ? "Aktienoptionen/RSU" : "virtuelle Anteile")}), vier Jahre Vesting.", $"{G.CompanyName} gives staff equity: {G.Pct(e.PoolPct, 1)} of shares per year ({(e.Kind == 0 ? "options/RSUs" : "virtual shares")}), four-year vesting."), News.Staff, G.PlayerId);
            return null;
        }

        public static string StopPlan()
        {
            var e = X.Equity;
            if (!e.Active) return null;
            e.Active = false;
            // Unverfallbare virtuelle Anteile müssen ausgezahlt werden
            if (e.Kind == 1 && e.VestedPct > 0)
            {
                double pay = e.VestedPct * Market.PlayerValuation();
                G.Pay(pay, Book.MiscExpense, "equity.payout"); e.PaidOut += pay; e.VestedPct = 0;
                News.Add(Loc.T($"Virtuelle Anteile aufgelöst: {G.MoneyShort(pay)} an die Belegschaft ausgezahlt.", $"Virtual shares settled: {G.MoneyShort(pay)} paid to staff."), News.Staff, G.PlayerId);
            }
            e.Grants.RemoveAll(g => g.VestedPct < g.Pct);
            Staff.AdjustMotivation(-6);
            return null;
        }

        static void Grant()
        {
            var e = X.Equity;
            double v = CompanyValue();
            e.Grants.Add(new EquityGrant { Week = G.Now, Pct = e.PoolPct, ValueAtGrant = v * e.PoolPct });
            e.GrantedPct += e.PoolPct;
        }

        /// <summary>Monatliches Vesting: 1 Jahr Cliff (25 %), danach linear bis Jahr 4.</summary>
        static void Vest()
        {
            var e = X.Equity;
            double newly = 0;
            foreach (var g in e.Grants)
            {
                double age = (G.Now - g.Week) / 48.0;
                double target = age < 1 ? 0 : Math.Min(1, 0.25 + (age - 1) / 3.0 * 0.75);
                double v = g.Pct * target;
                if (v > g.VestedPct) { newly += v - g.VestedPct; g.VestedPct = v; }
            }
            if (newly <= 0) return;
            e.VestedPct += newly;
            if (Public) IssueShares(newly);
        }

        static void IssueShares(double pct)
        {
            var me = OwnCorp.Me;
            long n = (long)(me.Shares * pct);
            if (n <= 0) return;
            double old = me.Shares;
            me.Shares += n;
            me.AddHolding(Holders.FreeFloat, n);
            me.Price *= old / me.Shares;
        }

        public static void ConvertVsopAtIpo()
        {
            var e = X.Equity;
            if (e.Kind != 1 || e.VestedPct <= 0) { e.Kind = 0; return; }
            IssueShares(e.VestedPct);
            News.Add(Loc.T($"Börsengang: virtuelle Mitarbeiteranteile ({G.Pct(e.VestedPct, 1)}) werden in echte Aktien umgewandelt.", $"IPO: virtual staff shares ({G.Pct(e.VestedPct, 1)}) are converted into real shares."), News.Staff, G.PlayerId);
            e.Kind = 0;
        }

        /// <summary>Wert der jährlichen Zuteilung pro Beschäftigtem im Verhältnis zum Jahresgehalt.</summary>
        public static double Coverage()
        {
            var e = X.Equity;
            if (!e.Active) return 0;
            int n = Math.Max(1, Staff.Workers.Count());
            double payroll = Math.Max(1, Staff.MonthlyPayroll() * 12);
            double grant = CompanyValue() * e.PoolPct;
            return grant / payroll * (e.Kind == 0 ? 0.8 : 0.4);
        }

        public static double VsopLiability() => X.Equity.Kind == 1 ? X.Equity.VestedPct * Market.PlayerValuation() : 0;

        // ================================================================== Takt
        public static void Weekly()
        {
            if (S == null) return;
            ProcessWeekLayoffs();
            X.LayoffStigma *= 0.985;
            float speed = Board.WorkFactor();
            if (Cfg.Workforce.Value)
            {
                if (X.Remote == 1) speed *= 0.99f; else if (X.Remote == 2) speed *= 0.97f;
                if (X.Remote > 0) Staff.AdjustMotivation(X.Remote == 1 ? 0.04 : 0.08, c => c.s_motivation < 85);
                double cov = Coverage();
                if (cov > 0) Staff.AdjustMotivation(Math.Min(0.15, cov * 0.4), c => c.s_motivation < 90);
                SalaryFactor = (float)(1 - Math.Min(0.12, cov * 0.5));
            }
            else SalaryFactor = 1f;
            SpeedFactor = speed;
        }

        public static void Monthly()
        {
            if (S == null || !Cfg.Workforce.Value) return;
            if (X.Remote == 2) G.Pay(Staff.Workers.Count() * 40 * Econ.Cpi(), Book.MiscExpense, "remote.stipend");
            if (X.Equity.Active || X.Equity.Grants.Any(g => g.VestedPct < g.Pct)) Vest();
        }

        public static void YearStart()
        {
            if (S == null || !Cfg.Workforce.Value) return;
            if (X.Equity.Active) Grant();
            if (G.Year == 2023 || G.Year == 2024)
            {
                string key = "layoffwave" + G.Year;
                if (!X.AgeNewsShown.Contains(key))
                {
                    X.AgeNewsShown.Add(key);
                    News.Add(Loc.T(G.Year == 2023 ? "Branche: Nach dem Pandemie-Boom streichen viele Spielefirmen Stellen – rund 10.000 Jobs fallen weg." : "Branche: Die Entlassungswelle setzt sich fort – über 14.000 Stellen in der Spielebranche gestrichen.",
                                   G.Year == 2023 ? "Industry: after the pandemic boom many game companies cut jobs – about 10,000 positions lost." : "Industry: the layoff wave continues – more than 14,000 games jobs cut."), News.Market, -1, true);
                }
            }
        }
    }
}
