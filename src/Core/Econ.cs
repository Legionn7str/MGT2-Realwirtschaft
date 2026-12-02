using System;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Wirtschaftskurven: Inflation, Löhne, realistische Spielbudgets, Preise, Bewertungen, Steuersätze.
    /// Alle Beträge in nominalen US-Dollar des jeweiligen Jahres.
    /// </summary>
    public static class Econ
    {
        static double Interp(double x, double[] xs, double[] ys)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
                if (x <= xs[i]) { double t = (x - xs[i - 1]) / (xs[i] - xs[i - 1]); return ys[i - 1] + (ys[i] - ys[i - 1]) * t; }
            return ys[ys.Length - 1];
        }

        // ------------------------------------------------------------ Inflation (2025 = 1,0)
        static readonly double[] CpiX = { 1970, 1976, 1980, 1985, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2022, 2025 };
        static readonly double[] CpiY = { 0.135, 0.178, 0.258, 0.336, 0.408, 0.476, 0.538, 0.610, 0.681, 0.741, 0.809, 0.913, 1.0 };

        public static double Cpi(double year)
        {
            if (year <= 2025) return Interp(year, CpiX, CpiY);
            return Math.Pow(1.025, year - 2025);
        }
        public static double Cpi() => Cpi(G.YearF);

        /// <summary>Lohnindex für Spielergehälter, 2010 = 1,0. Gedämpft über die Stärke-Einstellung.</summary>
        public static double WageIndex()
        {
            if (!Cfg.WageIndex.Value) return 1.0;
            double raw = Cpi(Cfg.CostCap.Value ? Math.Min(G.YearF, WageCapYear) : G.YearF) / Cpi(2010);
            return Math.Pow(raw, Cfg.WageIndexStrength.Value);
        }

        /// <summary>Ab diesem Jahr steigen Löhne und Entwicklungskosten nicht weiter (Deckel auf Wunsch des Nutzers).</summary>
        public const double WageCapYear = 2050;
        /// <summary>Höchstes Richtwert-Budget einer AAAA-Produktion (nominal).</summary>
        public const double MaxDevBudget = 2e9;

        /// <summary>
        /// Marktgehalt je Beruf relativ zum Branchenschnitt (seit 1.12.7): Game Designer, Programmierer, Grafiker, Sound,
        /// Bürokräfte, Tester, Techniker (Hardware), Forscher – grob nach US-Gehaltsumfragen der Spielebranche.
        /// </summary>
        public static readonly double[] ProfWage = { 1.0, 1.15, 0.9, 0.95, 0.8, 0.55, 1.1, 1.2 };

        /// <summary>
        /// Monatliches Marktgehalt: Branchenschnitt des Jahres × Beruf, nicht nach Können. Eigenschaften verschieben es etwas
        /// (wie im Spiel: die meisten +4 %, einige −5 %), Legenden und Stars verdienen das Doppelte, dazu ±8 % je Person.
        /// </summary>
        public static int MarketSalary(int beruf, bool[] perks, int legend, string name, double year)
        {
            double f = ProfWage[beruf >= 0 && beruf < ProfWage.Length ? beruf : 0];
            bool star = legend >= 0;
            if (perks != null)
            {
                for (int i = 1; i < perks.Length; i++)
                {
                    if (!perks[i]) continue;
                    switch (i)
                    {
                        case 1: star = true; break;
                        case 14: f *= 1.12; break;
                        case 15: f *= 1.25; break;
                        case 18: f *= 0.95 * 1.5; break;
                        case 19: case 20: case 21: case 22: case 27: f *= 0.95; break;
                        default: f *= 1.04; break;
                    }
                }
            }
            if (star) f *= 2.0;
            int h = 7; if (!string.IsNullOrEmpty(name)) foreach (char ch in name) h = (h * 31 + ch) & 0x7fffffff;
            f *= 0.92 + (h % 1601) / 10000.0;
            double month = AvgWage(year) * f / 12.0;
            return Math.Max(50, (int)(Math.Round(month / 10.0) * 10));
        }

        /// <summary>Durchschnittliches Jahresgehalt in der Spielebranche (für NPC-Kosten).</summary>
        public static double AvgWage(double year)
        {
            double[] x = { 1976, 1985, 1995, 2005, 2015, 2025 };
            double[] y = { 16000, 30000, 50000, 75000, 95000, 120000 };
            if (year <= 2025) return Interp(year, x, y);
            return 120000 * Cpi(Cfg.CostCap.Value ? Math.Min(year, WageCapYear) : year);
        }

        // ------------------------------------------------------------ Spielbudgets
        static readonly double[] AaaX = { 1976, 1980, 1985, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2025, 2030 };
        static readonly double[] AaaY = { 0.04e6, 0.1e6, 0.3e6, 0.8e6, 3e6, 8e6, 20e6, 45e6, 75e6, 130e6, 220e6, 300e6 };
        public static readonly double[] SizeFactor = { 0.015, 0.04, 0.10, 0.30, 1.0, 1.8, 2.5 };
        public static readonly double[] SizeTime = { 0.35, 0.45, 0.60, 0.80, 1.0, 1.25, 1.4 };

        /// <summary>Budget einer AAA-Spitzenproduktion (nur Entwicklung).</summary>
        public static double AaaBudget(double year)
        {
            double v = year <= 2030 ? Interp(year, AaaX, AaaY) : 300e6 * Math.Pow(1.04, year - 2030);
            v *= Cfg.BudgetScale.Value;
            if (!Cfg.CostCap.Value) return v;
            // Weicher Deckel: AAAA (Faktor 1,8) kommt nie über 2 Mrd. $, AAA damit nie über rund 1,1 Mrd. $
            double cap = MaxDevBudget / SizeFactor[5], knee = cap * 0.55;
            if (v > knee) v = knee + (cap - knee) * (1 - Math.Exp(-(v - knee) / (cap - knee)));
            return v;
        }

        /// <summary>Richtwert-Entwicklungsbudget für eine Spielgröße (0=B ... 5=AAAA).</summary>
        public static double RefBudget(int size, double year)
        {
            size = Mathf.Clamp(size, 0, SizeFactor.Length - 1);
            double c = G.Lerp(0.45, 1.0, (year - 1976) / 34.0);
            double r = AaaBudget(year) * Math.Pow(SizeFactor[size], c);
            return Cfg.CostCap.Value ? Math.Min(MaxDevBudget, r) : r;
        }
        public static double RefBudget(int size) => RefBudget(size, G.YearF);

        /// <summary>Richtwert-Entwicklungszeit in Wochen (48 Wochen = 1 Jahr).</summary>
        public static int RefWeeks(int size, double year)
        {
            size = Mathf.Clamp(size, 0, SizeTime.Length - 1);
            double[] x = { 1976, 1980, 1990, 2000, 2010, 2020, 2030 };
            double[] y = { 14, 20, 40, 60, 80, 100, 110 };
            double aaa = Interp(year, x, y);
            return Math.Max(6, (int)Math.Round(aaa * SizeTime[size] * Cfg.DevTimeScale.Value));
        }
        public static int RefWeeks(int size) => RefWeeks(size, G.YearF);

        /// <summary>Üblicher Marketinganteil am Entwicklungsbudget.</summary>
        public static double MarketingShare(double year) => G.Lerp(0.2, 0.85, (year - 1980) / 40.0);
        public static double RefMarketing(int size) => RefBudget(size) * MarketingShare(G.YearF);

        /// <summary>Größte im Jahr verfügbare Spielgröße (wie im Spiel).</summary>
        public static int MaxSize(int year)
        {
            int s = 0;
            if (year >= 1978) s = 1;
            if (year >= 1982) s = 2;
            if (year >= 1986) s = 3;
            if (year >= 1990) s = 4;
            if (year >= 2020) s = 5;
            return s;
        }

        // ------------------------------------------------------------ Preise
        public static double RetailPrice(double year)
        {
            double[] x = { 1976, 1982, 1990, 2000, 2006, 2020, 2022, 2030 };
            double[] y = { 20, 35, 50, 50, 60, 60, 70, 80 };
            if (year <= 2030) return Interp(year, x, y);
            return 80 * Cpi(year) / Cpi(2030);
        }
        /// <summary>Netto-Erlös pro Einheit für den Publisher (nach Handel/Plattformgebühr).</summary>
        public static double NetPerUnit(gameScript g, double year)
        {
            double p = RetailPrice(year);
            double share = G.Lerp(0.5, 0.68, (year - 2000) / 20.0);
            double v = p * share;
            if (g)
            {
                if (g.handy) v = 1.5 * Cpi(year) / Cpi(2015);
                if (g.arcade) v = 700 * 0.5 * Cpi(year) / Cpi(1985);
                if (g.typ_budget) v *= 0.4;
                if (g.typ_addon || g.typ_mmoaddon) v *= 0.4;
                if (g.typ_bundle || g.typ_bundleAddon || g.typ_goty) v *= 0.8;
                if (g.gameTyp == 2) v = 0.3 * Cpi(year) / Cpi(2015); // F2P: Einnahmen über In-App
            }
            return v;
        }

        // ------------------------------------------------------------ NPC-Firmen
        public static int NpcEmployees(publisherScript p, double year)
        {
            double[] x = { 1976, 1985, 1995, 2005, 2015, 2025 };
            double[] y = { 8, 25, 80, 200, 400, 600 };
            double baseN = year <= 2025 ? Interp(year, x, y) : 600 * Math.Pow(1.01, year - 2025);
            double stars = p ? p.stars : 50;
            double f = 0.3 + stars / 100.0 * 1.4;
            if (p && p.publisher) f *= 1.8;
            if (p && p.ownPlatform) f *= 3;
            if (p && p.onlyMobile) f *= 0.5;
            return Math.Max(3, (int)(baseN * f));
        }

        // ------------------------------------------------------------ Börse
        /// <summary>Historisches Marktumfeld (Regime-Drift pro Woche, Volatilität, Schock).</summary>
        public static void History(int year, int month, int week, out double drift, out double shock, out string phase)
        {
            drift = 0.0015; shock = 0; phase = "";
            double ym = year + (month - 1) / 12.0;
            if (ym >= 1980 && ym < 1983.4) { drift = 0.004; phase = Loc.T("Videospiel-Boom", "Video game boom"); }
            if (ym >= 1983.4 && ym < 1985.5) { drift = -0.006; phase = Loc.T("Videospiel-Crash", "Video game crash"); }
            if (year == 1987 && month == 10 && week == 3) { shock = -0.22; phase = Loc.T("Schwarzer Montag", "Black Monday"); }
            if (ym >= 1990.6 && ym < 1990.9) { drift = -0.012; phase = Loc.T("Golfkrise", "Gulf crisis"); }
            if (ym >= 1995 && ym < 2000.2) { drift = 0.005; phase = Loc.T("Dotcom-Boom", "Dot-com boom"); }
            if (ym >= 2000.2 && ym < 2002.8) { drift = -0.0045; phase = Loc.T("Dotcom-Crash", "Dot-com crash"); }
            if (year == 2001 && month == 9 && week == 2) shock = -0.08;
            if (ym >= 2008.7 && ym < 2009.2) { drift = -0.015; phase = Loc.T("Finanzkrise", "Financial crisis"); }
            if (year == 2008 && month == 10 && week == 2) shock = -0.10;
            if (ym >= 2009.25 && ym < 2010.5) { drift = 0.006; phase = Loc.T("Erholung", "Recovery"); }
            if (year == 2020 && month == 3 && week >= 2) { shock = -0.09; phase = Loc.T("Pandemie-Crash", "Pandemic crash"); }
            if (ym >= 2020.3 && ym < 2021.2) { drift = 0.009; phase = Loc.T("Gaming-Boom", "Gaming boom"); }
            if (ym >= 2022 && ym < 2022.85) { drift = -0.007; phase = Loc.T("Tech-Bärenmarkt", "Tech bear market"); }
            if (ym >= 2023 && ym < 2026) { drift = 0.004; phase = Loc.T("KI-Rally", "AI rally"); }
        }

        /// <summary>Marktübliches Kurs-Gewinn-Verhältnis.</summary>
        public static double BasePE(double year)
        {
            double[] x = { 1976, 1981, 1985, 1991, 1998, 2000, 2002, 2008, 2010, 2014, 2020, 2021, 2022, 2025 };
            double[] y = { 9, 9, 13, 17, 26, 34, 22, 17, 14, 20, 28, 26, 18, 22 };
            if (year <= 2025) return Interp(year, x, y);
            return 19;
        }

        public static bool IsHistoricalPeriod(int year) => year < 2026;

        // ------------------------------------------------------------ Steuern
        public static string CountryName(int id)
        {
            try { return G.Txt.GetCountry(id); } catch { return "#" + id; }
        }

        /// <summary>Gesamtsteuersatz auf Unternehmensgewinne (Bund + Länder/Gemeinden, vereinfacht).</summary>
        public static double CorporateTax(int country, double year)
        {
            switch (country)
            {
                case 0: // USA
                    return Interp(year, new double[] { 1976, 1986, 1988, 1993, 2017, 2018 }, new double[] { 0.51, 0.51, 0.39, 0.40, 0.39, 0.26 });
                case 1: // Japan
                    return Interp(year, new double[] { 1976, 1998, 1999, 2011, 2012, 2015, 2018 }, new double[] { 0.52, 0.50, 0.41, 0.41, 0.38, 0.32, 0.297 });
                case 2: // UK
                    return Interp(year, new double[] { 1976, 1983, 1986, 1991, 1997, 1999, 2008, 2011, 2015, 2017, 2022, 2023 }, new double[] { 0.52, 0.52, 0.35, 0.34, 0.31, 0.30, 0.28, 0.26, 0.20, 0.19, 0.19, 0.25 });
                case 3: // China
                    return Interp(year, new double[] { 1976, 1994, 2008 }, new double[] { 0.33, 0.33, 0.25 });
                case 4: // Südkorea
                    return Interp(year, new double[] { 1976, 1990, 2002, 2009, 2018, 2023 }, new double[] { 0.40, 0.34, 0.30, 0.24, 0.275, 0.264 });
                case 5: // Deutschland
                    return Interp(year, new double[] { 1976, 1989, 1990, 1993, 1994, 1998, 1999, 2000, 2001, 2007, 2008 }, new double[] { 0.60, 0.60, 0.58, 0.58, 0.52, 0.52, 0.50, 0.50, 0.386, 0.386, 0.298 });
                case 6: // Frankreich
                    return Interp(year, new double[] { 1976, 1985, 1986, 1988, 1993, 2016, 2019, 2022 }, new double[] { 0.50, 0.50, 0.45, 0.42, 0.333, 0.344, 0.31, 0.25 });
                case 7: // Kanada
                    return Interp(year, new double[] { 1976, 1987, 1988, 2000, 2001, 2012 }, new double[] { 0.48, 0.48, 0.43, 0.43, 0.36, 0.265 });
                case 12: // Schweden
                    return Interp(year, new double[] { 1976, 1990, 1991, 1994, 2009, 2013, 2019, 2021 }, new double[] { 0.57, 0.52, 0.30, 0.28, 0.263, 0.22, 0.214, 0.206 });
                case 15: // Finnland
                    return Interp(year, new double[] { 1976, 1993, 2005, 2012, 2014 }, new double[] { 0.43, 0.25, 0.26, 0.245, 0.20 });
                case 11: // Polen
                    return Interp(year, new double[] { 1976, 1996, 2004 }, new double[] { 0.40, 0.40, 0.19 });
                case 18: // Niederlande
                    return Interp(year, new double[] { 1976, 1988, 2007, 2011, 2022 }, new double[] { 0.48, 0.35, 0.255, 0.25, 0.258 });
                case 40: // Irland
                    return Interp(year, new double[] { 1976, 1988, 1998, 2003 }, new double[] { 0.45, 0.43, 0.32, 0.125 });
                case 16: // Schweiz
                    return Interp(year, new double[] { 1976, 2000, 2020 }, new double[] { 0.30, 0.25, 0.147 });
                case 14: // Österreich
                    return Interp(year, new double[] { 1976, 1988, 1989, 2005, 2023, 2024 }, new double[] { 0.55, 0.55, 0.30, 0.25, 0.24, 0.23 });
                default:
                    return Interp(year, new double[] { 1976, 1980, 1990, 2000, 2010, 2020 }, new double[] { 0.48, 0.48, 0.40, 0.33, 0.26, 0.235 });
            }
        }

        /// <summary>Arbeitgeberanteil Sozialversicherung (Anteil vom Bruttogehalt).</summary>
        public static double PayrollTax(int country)
        {
            switch (country)
            {
                case 0: return 0.0765;  // USA
                case 1: return 0.15;    // Japan
                case 2: return 0.138;   // UK
                case 3: return 0.26;    // China
                case 4: return 0.10;    // Südkorea
                case 5: return 0.21;    // Deutschland
                case 6: return 0.40;    // Frankreich
                case 7: return 0.075;   // Kanada
                case 9: return 0.30;    // Spanien
                case 10: return 0.30;   // Italien
                case 11: return 0.20;   // Polen
                case 12: return 0.31;   // Schweden
                case 14: return 0.21;   // Österreich
                case 15: return 0.20;   // Finnland
                case 16: return 0.07;   // Schweiz
                case 18: return 0.19;   // Niederlande
                default: return 0.15;
            }
        }

        /// <summary>Steuerliche Forschungsförderung (Anteil der Forschungsausgaben).</summary>
        public static double ResearchCredit(int country, double year)
        {
            switch (country)
            {
                case 0: return year >= 1981 ? 0.065 : 0;
                case 1: return year >= 1980 ? 0.08 : 0;
                case 2: return year >= 2000 ? 0.13 : 0;
                case 5: return year >= 2020 ? 0.25 : 0;   // Forschungszulage
                case 6: return year >= 1983 ? 0.30 : 0;   // Crédit d'impôt recherche
                case 7: return year >= 1985 ? 0.15 : 0;   // SR&ED
                default: return year >= 2000 ? 0.05 : 0;
            }
        }

        /// <summary>Spieleförderung (Anteil der Entwicklungskosten, 0 = keine).</summary>
        public static double GamesFunding(int country, double year, out double cap, out string name)
        {
            cap = 0; name = "";
            double cpi = Cpi(year);
            switch (country)
            {
                case 5:
                    if (year >= 2019) { cap = 8e6 * cpi / Cpi(2023); name = Loc.T("Games-Förderung des Bundes", "German federal games funding"); return 0.25; }
                    break;
                case 6:
                    if (year >= 2008) { cap = 6e6 * cpi / Cpi(2020); name = Loc.T("Crédit d'impôt jeu vidéo", "Video game tax credit (CIJV)"); return 0.30; }
                    break;
                case 2:
                    if (year >= 2014) { cap = 20e6 * cpi / Cpi(2020); name = Loc.T("Video Games Tax Relief", "Video Games Tax Relief"); return 0.20; }
                    break;
                case 7:
                    if (year >= 1998) { cap = 10e6 * cpi / Cpi(2015); name = Loc.T("Steuergutschrift Multimedia (Québec)", "Multimedia tax credit (Québec)"); return 0.30; }
                    break;
                default:
                    if (year >= 2014) { cap = 3e6 * cpi / Cpi(2020); name = Loc.T("Kreatives Europa / nationale Förderung", "Creative Europe / national funding"); return 0.15; }
                    break;
            }
            return 0;
        }

        public static string ExchangeFor(int country, double year)
        {
            switch (country)
            {
                case 0: return year >= 1971 ? "NASDAQ" : "NYSE";
                case 1: return "Tokyo Stock Exchange";
                case 2: return "London Stock Exchange";
                case 3: return year >= 1990 ? "Shanghai / HKEX" : "HKEX";
                case 4: return "KOSPI";
                case 5: return year >= 1997 && year <= 2003 ? "Neuer Markt" : "Frankfurt (Xetra)";
                case 6: return "Euronext Paris";
                case 7: return "Toronto Stock Exchange";
                case 11: return "Warsaw Stock Exchange";
                case 12: return "Nasdaq Stockholm";
                case 15: return "Nasdaq Helsinki";
                case 18: return "Euronext Amsterdam";
                default: return "NASDAQ";
            }
        }
    }
}
