using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Konzernabteilungen (seit 1.6): eigene Marketingabteilung (Marke, PR, Community, Award-Kampagnen) und Rechtsabteilung
    /// (Prozesse, Vergleiche, Verträge, Markenprüfung). Je fünf Ausbaustufen mit echtem Personal-Aufwand.
    /// Alle Kosten sind Betriebsausgaben (Marketing & Support bzw. Anwaltskosten) und mindern den zu versteuernden Gewinn.
    /// </summary>
    public static class Departments
    {
        static DeptState D => State.S?.X?.Dept;
        public static bool On => Cfg.CorpDepartments.Value && D != null;

        public static readonly int[] MktHeads = { 0, 3, 8, 20, 45, 90 };
        public static readonly int[] LegalHeads = { 0, 1, 4, 10, 25, 50 };
        public static readonly string[] MktNames = { "keine", "PR-Team", "Brand-Team", "Marketingabteilung", "Globales Marketing", "Konzernmarketing mit Regionalbüros" };
        public static readonly string[] MktNamesEn = { "none", "PR team", "brand team", "marketing department", "global marketing", "corporate marketing with regional offices" };
        public static readonly string[] LegalNames = { "keine", "Justiziar", "Rechtsteam", "Rechtsabteilung", "Große Rechtsabteilung", "Konzernrecht mit Spezialisten" };
        public static readonly string[] LegalNamesEn = { "none", "general counsel", "legal team", "legal department", "large legal department", "corporate legal with specialists" };
        public static string MktName(int l) => Loc.De ? MktNames[l] : MktNamesEn[l];
        public static string LegalName(int l) => Loc.De ? LegalNames[l] : LegalNamesEn[l];

        public static int Mkt => On ? G.Clamp(D.MktLevel, 0, 5) : 0;
        public static int Law => On ? G.Clamp(D.LegalLevel, 0, 5) : 0;

        // ------------------------------------------------------------ Kosten
        public static double MktMonthly(int level) => MktHeads[G.Clamp(level, 0, 5)] * Econ.AvgWage(G.YearF) / 12.0 * 1.35;
        public static double LegalMonthly(int level) => LegalHeads[G.Clamp(level, 0, 5)] * Econ.AvgWage(G.YearF) / 12.0 * 2.1;
        static double SetupCost(int heads) => heads * Econ.AvgWage(G.YearF) * 0.25;   // Recruiting, Einarbeitung, Büro
        static double Severance(int heads) => heads * Econ.AvgWage(G.YearF) * 0.2;

        public static double CrisisMonthly() => 20000 * Econ.Cpi();

        // ------------------------------------------------------------ Wirkungen Marketing
        /// <summary>Nachfrage eigener Spiele durch Markenbekanntheit.</summary>
        public static double DemandBoost() => !On ? 0 : Mkt * 0.008 + BrandStrength() * 0.03;
        /// <summary>0–1: aufgebaute Markenstärke aus dem Markenbudget.</summary>
        public static void AddBrand(double d) { if (On) D.Brand = G.Clamp(D.Brand + d, 0, 100); }
        public static double BrandStrength() => On ? G.Clamp(D.Brand / 100.0, 0, 1) : 0;
        public static double AgencyDiscount() => Mkt * 0.04;
        public static double CampaignBoost() => Mkt * 0.03;
        public static double AnnounceBoost() => Mkt * 0.05;
        public static double StreamerDiscount() => Mkt * 0.04;
        /// <summary>Dämpft Rufschäden (Shitstorms, Kritik).</summary>
        public static double ReputationDamping() => !On ? 0 : G.Clamp(Mkt * 0.08 + (D.CrisisTeam && Mkt >= 2 ? 0.15 : 0), 0, 0.55);
        public static double AwardBoost(gameScript g) => !On || !g || (g.developerID != G.PlayerId && g.publisherID != G.PlayerId) ? 0 : (D.FycActive ? 1.2 + Mkt * 0.6 : 0);

        // ------------------------------------------------------------ Wirkungen Recht
        public static double LegalFeeFactor() => 1 - Law * 0.12;
        public static double WinBonus() => Law * 0.03;
        public static double SettleFactor() => 1 - Law * 0.04;
        public static double ClaimChanceFactor() => 1 - Law * 0.1;
        /// <summary>Bessere Vertragskonditionen (Garantien, Strafen, Vorschüsse).</summary>
        public static double ContractBonus() => Law * 0.02;
        public static double PenaltyFactor() => 1 - Law * 0.05;

        // ------------------------------------------------------------ Aktionen
        public static string SetMkt(int level)
        {
            if (!On) return Loc.T("Konzernabteilungen sind in diesem Spielstand aus.", "Corporate departments are off in this save.");
            level = G.Clamp(level, 0, 5);
            int cur = D.MktLevel;
            if (level == cur) return null;
            if (level > cur)
            {
                double c = SetupCost(MktHeads[level] - MktHeads[cur]);
                if (!G.CanSpend(c)) return Loc.T($"Aufbau kostet {G.MoneyShort(c)}.", $"Setup costs {G.MoneyShort(c)}.");
                G.Pay(c, Book.MiscExpense, "corp.setup");
                D.SetupTotal += c;
            }
            else
            {
                double sev = Severance(MktHeads[cur] - MktHeads[level]);
                if (sev > 0) G.Pay(sev, Book.Severance, "corp.severance");
                if (level < 2) D.CrisisTeam = false;
                if (level < 2) D.FycBudget = 0;
            }
            D.MktLevel = level;
            News.Add(Loc.T($"Konzernmarketing: {MktName(level)} ({MktHeads[level]} Leute).", $"Corporate marketing: {MktName(level)} ({MktHeads[level]} people)."), News.Own, G.PlayerId);
            return null;
        }

        public static string SetLaw(int level)
        {
            if (!On) return Loc.T("Konzernabteilungen sind in diesem Spielstand aus.", "Corporate departments are off in this save.");
            level = G.Clamp(level, 0, 5);
            int cur = D.LegalLevel;
            if (level == cur) return null;
            if (level > cur)
            {
                double c = SetupCost(LegalHeads[level] - LegalHeads[cur]) * 1.5;
                if (!G.CanSpend(c)) return Loc.T($"Aufbau kostet {G.MoneyShort(c)}.", $"Setup costs {G.MoneyShort(c)}.");
                G.Pay(c, Book.MiscExpense, "corp.setup");
                D.SetupTotal += c;
            }
            else
            {
                double sev = Severance(LegalHeads[cur] - LegalHeads[level]) * 1.5;
                if (sev > 0) G.Pay(sev, Book.Severance, "corp.severance");
            }
            D.LegalLevel = level;
            News.Add(Loc.T($"Rechtsabteilung: {LegalName(level)} ({LegalHeads[level]} Leute).", $"Legal department: {LegalName(level)} ({LegalHeads[level]} people)."), News.Own, G.PlayerId);
            return null;
        }

        // ------------------------------------------------------------ Takt
        public static void Monthly()
        {
            if (!On) return;
            var d = D;
            double mkt = MktMonthly(d.MktLevel), law = LegalMonthly(d.LegalLevel);
            if (mkt > 0) { G.PayGame(mkt, 12, "corp.marketing"); d.MktCostYear += mkt; }
            if (law > 0) { G.Pay(law, Book.Legal, "corp.legal"); d.LegalCostYear += law; }
            if (d.CrisisTeam && d.MktLevel >= 2) { double c = CrisisMonthly(); G.PayGame(c, 12, "corp.crisis"); d.MktCostYear += c; }
            // Markenbudget: baut Markenstärke und Vertrauen auf, ohne Abteilung verpufft ein Teil
            double brand = d.BrandBudget;
            if (brand > 0 && G.CanSpend(brand, true))
            {
                G.PayGame(brand, 12, "corp.brand");
                d.MktCostYear += brand;
                double eff = (0.4 + d.MktLevel * 0.12) * Math.Log10(1 + brand / (50000 * Econ.Cpi()));
                d.Brand = G.Clamp(d.Brand + eff * 4 - d.Brand * 0.02, 0, 100);
                if (State.S.Rep.Trust < 80) Reputation.Change(eff * 0.4, null);
                long fans = (long)(brand / (3.0 * Econ.Cpi()) * 0.25 * (0.6 + d.MktLevel * 0.1));
                if (fans > 0) { try { G.M.AddFans((int)Math.Min(int.MaxValue, fans), -1); } catch { } }
            }
            else d.Brand = Math.Max(0, d.Brand - d.Brand * 0.04);
            // Award-Kampagnen („For your consideration“) im Oktober und November
            d.FycActive = false;
            if (d.FycBudget > 0 && d.MktLevel >= 2 && (G.Month == 10 || G.Month == 11) && G.CanSpend(d.FycBudget, true))
            {
                G.PayGame(d.FycBudget, 12, "corp.fyc");
                d.MktCostYear += d.FycBudget;
                d.FycActive = true;
            }
            if (G.Month == 12 && d.FycBudget > 0 && d.MktLevel >= 2) d.FycActive = true;   // wirkt bis zur Verleihung
            d.BrandHist.Add((float)d.Brand); if (d.BrandHist.Count > 120) d.BrandHist.RemoveAt(0);
        }

        public static void YearStart()
        {
            if (!On) return;
            D.MktCostLastYear = D.MktCostYear; D.LegalCostLastYear = D.LegalCostYear;
            D.MktCostYear = 0; D.LegalCostYear = 0;
            D.SavedLastYear = D.SavedYear; D.SavedYear = 0;
        }

        /// <summary>Ersparnis durch die Rechtsabteilung mitschreiben (für die Anzeige).</summary>
        public static void Saved(double amount) { if (On && amount > 0) { D.SavedYear += amount; D.SavedTotal += amount; } }

        public static void ContributeDemand()
        {
            if (!On) return;
            double f = DemandBoost();
            if (f <= 0.001) return;
            foreach (var g in G.AllGames)
                if (g.isOnMarket && (g.publisherID == G.PlayerId || g.developerID == G.PlayerId)) Macro.Mul(g.myID, 1 + f, Loc.T("Konzernmarketing", "Corporate marketing"));
        }
    }
}
