using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Technik- und Kostenkurven der Halbleiter. Alle Beträge nominal in US-Dollar des jeweiligen Jahres.
    /// Quellen der Größenordnungen: Fertigungsknoten nach Markteinführung (3 µm 1976 … 2 nm 2025), Waferpreise der
    /// Auftragsfertiger (28 nm ≈ 3.000 $, 7 nm ≈ 9.300 $, 5 nm ≈ 16.000 $, 3 nm ≈ 20.000 $), Entwurfskosten nach IBS
    /// (65 nm ≈ 28 Mio. $, 28 nm ≈ 51 Mio. $, 7 nm ≈ 300 Mio. $, 5 nm ≈ 540 Mio. $), Ausbeute nach dem Poisson-Modell
    /// Y = e^(−D·A), Fabrikkosten (1980 ≈ 100 Mio. $, 2000 ≈ 2,5 Mrd. $, 2020 ≈ 15–20 Mrd. $).
    /// </summary>
    public static class ChipTech
    {
        public static readonly double[] Nodes = { 3000, 1500, 1000, 800, 600, 350, 250, 180, 130, 90, 65, 45, 32, 28, 22, 14, 10, 7, 5, 3, 2, 1.4, 1.0, 0.7, 0.5 };
        public static readonly double[] NodeYear = { 1976, 1982, 1987, 1989, 1993, 1995, 1997, 1999, 2001, 2004, 2006, 2008, 2010, 2011, 2012, 2014, 2017, 2018, 2020, 2022, 2025, 2028, 2031, 2034, 2037 };
        static readonly double[] WaferBase = { 2500, 3000, 3200, 3200, 3000, 2800, 2600, 2500, 2600, 2600, 2600, 2800, 3000, 3000, 3400, 4500, 6000, 9300, 16000, 20000, 30000, 40000, 50000, 60000, 70000 };
        static readonly double[] DesignBase = { 0.6e6, 1.5e6, 3e6, 5e6, 7e6, 10e6, 13e6, 16e6, 20e6, 26e6, 30e6, 40e6, 50e6, 55e6, 70e6, 100e6, 170e6, 300e6, 540e6, 650e6, 800e6, 950e6, 1100e6, 1300e6, 1500e6 };

        public static string TypeName(int t)
        {
            switch (t)
            {
                case 0: return Loc.T("Prozessor (CPU)", "Processor (CPU)");
                case 1: return Loc.T("Grafikchip (GPU)", "Graphics chip (GPU)");
                case 2: return Loc.T("Soundchip", "Sound chip");
                default: return Loc.T("System-on-Chip (SoC)", "System on chip (SoC)");
            }
        }
        public static string TypeShort(int t) => t == 0 ? "CPU" : t == 1 ? "GPU" : t == 2 ? Loc.T("Sound", "Sound") : "SoC";

        public static bool TypeAvailable(int t, double year, out string why)
        {
            why = null;
            if (t == 1 && year < 1982) { why = Loc.T("Eigene Grafikchips lohnen sich erst ab etwa 1982.", "Dedicated graphics chips only pay off from about 1982."); return false; }
            if (t == 2 && year < 1980) { why = Loc.T("Soundchips gibt es ab etwa 1980.", "Sound chips exist from about 1980."); return false; }
            if (t == 2 && year >= 2012) { why = Loc.T("Ab 2012 ist Sound im Chipsatz integriert, eigene Soundchips verkaufen sich kaum noch.", "From 2012 sound is integrated into chipsets; dedicated sound chips barely sell."); return false; }
            if (t == 3 && year < 2005) { why = Loc.T("Systems-on-Chip mit CPU und Grafik kommen ab etwa 2005 auf.", "Systems on chip with CPU and graphics appear from about 2005."); return false; }
            return true;
        }

        public static string NodeName(double nm)
        {
            if (nm >= 1000) return (nm / 1000.0).ToString(nm % 1000 == 0 ? "0" : "0.0", Loc.Culture) + " µm";
            return nm.ToString(nm < 2 ? "0.0" : "0", Loc.Culture) + " nm";
        }

        static int NodeIndex(double nm) { for (int i = 0; i < Nodes.Length; i++) if (Math.Abs(Nodes[i] - nm) < 1e-6) return i; return 0; }
        public static double IntroYear(double nm) => NodeYear[NodeIndex(nm)];

        /// <summary>Knoten, die im Jahr verfügbar sind (neueste zuletzt). China: Exportkontrollen ab Ende 2020 (≤ 10 nm) bzw. 2022 (≤ 14 nm in eigenen Fabriken).</summary>
        public static List<double> Available(double year, bool ownFab)
        {
            var res = new List<double>();
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (NodeYear[i] > year) continue;
                if (G.CountryId == 3 && !ownFab && year >= 2020.7 && Nodes[i] < 14) continue;
                if (G.CountryId == 3 && ownFab && year >= 2022.8 && Nodes[i] < 14) continue;
                res.Add(Nodes[i]);
            }
            // Ältere Knoten bleiben nur etwa 25 Jahre wirtschaftlich
            return res.Where(n => year - IntroYear(n) <= 25 || n == res.Last()).ToList();
        }

        public static double Leading(double year)
        {
            double best = Nodes[0];
            for (int i = 0; i < Nodes.Length; i++) if (NodeYear[i] <= year) best = Nodes[i];
            return best;
        }

        public static double Age(double nm, double year) => Math.Max(0, year - IntroYear(nm));

        // ------------------------------------------------------------------ Krisen
        public static bool Shortage(double y) => y >= 2020.25 && y < 2022.75;
        public static double AllocFactor(double y)
        {
            double f = 1;
            if (Shortage(y)) f *= 0.7;
            if (y >= 1999.7 && y < 1999.8) f *= 0.8;   // Erdbeben in Taiwan (Chi-Chi, September 1999)
            if (y >= 2021.1 && y < 2021.35) f *= 0.9;  // Dürre in Taiwan, Wintersturm in Texas
            return f;
        }
        public static double PriceFactor(double y)
        {
            double f = 1;
            if (Shortage(y)) f *= 1.15;
            if (y >= 2011.2 && y < 2011.45) f *= 1.05; // Tōhoku-Erdbeben (Wafer, Chemikalien)
            return f;
        }

        // ------------------------------------------------------------------ Kosten
        /// <summary>Waferpreis beim Auftragsfertiger (300-mm-Äquivalent). Reife Knoten werden günstiger.</summary>
        public static double WaferPrice(double nm, double year)
        {
            int i = NodeIndex(nm);
            double age = Age(nm, year);
            double p = WaferBase[i] * Math.Max(0.5, 1 - 0.07 * age);
            if (year > 2025) p *= Econ.Cpi(year) / Econ.Cpi(2025);
            if (year < 1987) p *= 1.6;                 // vor TSMC nur teure Restkapazität großer Hersteller
            return p * PriceFactor(year);
        }

        /// <summary>Fehlerdichte je cm²: sinkt mit der Reife des Knotens und über die Jahrzehnte.</summary>
        public static double Defects(double nm, double year)
        {
            double[] x = { 1976, 1985, 1995, 2005, 2015, 2025 };
            double[] y = { 2.0, 1.0, 0.45, 0.2, 0.1, 0.07 };
            double dm = Interp(year, x, y);
            return dm + 0.6 * Math.Exp(-Age(nm, year) / 1.0);
        }

        public static double DiesPerWafer(double areaMm2)
        {
            double a = Math.Max(1, areaMm2);
            return Math.Max(1, Math.PI * 150 * 150 / a - Math.PI * 300 / Math.Sqrt(2 * a));
        }

        public static double Yield(double nm, double year, double areaMm2) => Math.Exp(-Defects(nm, year) * areaMm2 / 100.0);
        public static double GoodDies(double nm, double year, double areaMm2) => DiesPerWafer(areaMm2) * Yield(nm, year, areaMm2);

        public static double PackTest(int type, double year)
        {
            double b = type == 0 ? 6 : type == 1 ? 10 : type == 2 ? 1.5 : 8;
            // Gehäuse und Test waren früher relativ teuer (Keramikgehäuse, manuelle Tests)
            return b * Math.Max(0.4, Econ.Cpi(year)) * G.Lerp(2.5, 1.0, (year - 1976) / 30.0);
        }

        /// <summary>Gemeinkosten je Chip: Substrat, Binning-Verluste, Logistik, Vertrieb und Garantie (Anteil am Marktpreis).</summary>
        public static double Overhead(int type, double year) => (type == 0 ? 0.18 : type == 1 ? 0.15 : type == 2 ? 0.10 : 0.12) * Asp(type, year);

        public static double BaseArea(int type, double year)
        {
            // Echte Größen: 8086 (1978) 33 mm², 386 (1985) 104 mm², Pentium (1993) 294 mm², Core 2 (2006) 143 mm²;
            // Riva 128 (1997) 90 mm², GeForce 3 (2001) 128 mm², GeForce 8800 (2006) 484 mm²; Apple A14 88 mm²
            switch (type)
            {
                case 0: return 100 * Interp(year, new double[] { 1976, 1985, 1993, 2000, 2006 }, new double[] { 0.3, 1.0, 1.6, 1.3, 1.0 });
                case 1: return 220 * Interp(year, new double[] { 1982, 1995, 2000, 2006 }, new double[] { 0.15, 0.35, 0.5, 1.0 });
                case 2: return 15;
                default: return 100;
            }
        }

        public static double Area(int type, double target, double nm, double year)
        {
            double lead = Leading(year);
            return G.Clamp(BaseArea(type, year) * Math.Pow(target, 1.6) * Math.Pow(nm / lead, 0.3), 4, 820);
        }

        /// <summary>Richtwert der Entwurfskosten (Team, Werkzeuge, Lizenzen, Masken) für Knoten, Typ und Zielleistung.</summary>
        public static double RefDesignCost(int type, double nm, double target)
        {
            double tf = type == 0 ? 1.0 : type == 1 ? 1.1 : type == 2 ? 0.12 : 1.3;
            double c = DesignBase[NodeIndex(nm)] * tf * Math.Pow(Math.Max(0.5, target), 2.0);
            if (G.YearF > 2025) c *= Econ.Cpi() / Econ.Cpi(2025);
            return c;
        }

        public static int RefWeeks(int type, double year)
        {
            double[] x = { 1976, 1990, 2000, 2010, 2020, 2030 };
            double[] y = { 30, 60, 80, 100, 120, 130 };
            double tf = type == 0 ? 1 : type == 1 ? 1.05 : type == 2 ? 0.5 : 1.15;
            return Math.Max(12, (int)Math.Round(Interp(year, x, y) * tf));
        }

        public static double FabCost(double year, int size, double nm)
        {
            double[] x = { 1976, 1980, 1990, 2000, 2010, 2020, 2025, 2035 };
            double[] y = { 30e6, 100e6, 400e6, 2.5e9, 5e9, 15e9, 20e9, 35e9 };
            double c = year <= 2035 ? Interp(year, x, y) : 35e9 * Math.Pow(1.03, year - 2035);
            double sf = size == 0 ? 0.4 : size == 1 ? 1.0 : 2.2;
            double age = Age(nm, year);
            double nf = age < 2 ? 1.0 : age < 5 ? 0.75 : 0.55;
            return c * sf * nf;
        }
        public static double FabCapacity(int size) => size == 0 ? 15000 : size == 1 ? 40000 : 100000;
        public static int FabBuildWeeks(double nm, double year) => Age(nm, year) < 2 ? 132 : 96;
        public static string FabSizeName(int s) => s == 0 ? Loc.T("Klein (15.000 Wafer/Monat)", "Small (15,000 wafers/month)") : s == 1 ? Loc.T("Mittel (40.000 Wafer/Monat)", "Medium (40,000 wafers/month)") : Loc.T("Gigafab (100.000 Wafer/Monat)", "Gigafab (100,000 wafers/month)");

        // ------------------------------------------------------------------ Leistung
        /// <summary>Leistung der Marktspitze (Moore'sches Gesetz, je Typ unterschiedlich schnell).</summary>
        public static double MarketBest(int type, double year)
        {
            double t = type == 0 ? 2.0 : type == 1 ? 1.6 : type == 2 ? 4.0 : 1.8;
            return Math.Pow(2, (year - 1976) / t);
        }
        public static double Rel(ChipDesign d, double year) => d.Score / MarketBest(d.Type, year);

        public static double NodeFactor(double nm, double year) => Math.Pow(Leading(year) / nm, 0.25);

        // ------------------------------------------------------------------ Märkte
        static double Interp(double v, double[] xs, double[] ys)
        {
            if (v <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++) if (v <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (v - xs[i - 1]) / (xs[i] - xs[i - 1]);
            return ys[ys.Length - 1];
        }

        /// <summary>Weltmarkt in Stück pro Jahr (PC-Prozessoren, Grafikchips, Soundchips, mobile/Handheld-SoCs).</summary>
        public static double MarketUnits(int type, double year)
        {
            switch (type)
            {
                case 0: return 1e6 * Interp(year, new double[] { 1976, 1980, 1985, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2025 }, new double[] { 0.05, 0.8, 6, 24, 60, 135, 210, 350, 290, 300, 270 });
                case 1: return year < 1982 ? 0 : 1e6 * Interp(year, new double[] { 1982, 1987, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2025 }, new double[] { 0.3, 5, 20, 55, 100, 110, 75, 45, 45, 42 });
                case 2: return year < 1980 ? 0 : 1e6 * Interp(year, new double[] { 1980, 1985, 1988, 1990, 1995, 2000, 2005, 2010, 2015 }, new double[] { 0.1, 0.5, 2, 6, 35, 45, 20, 5, 2 });
                default: return year < 2005 ? 0 : 1e6 * Interp(year, new double[] { 2005, 2007, 2010, 2015, 2020, 2025 }, new double[] { 10, 50, 400, 1400, 1300, 1250 });
            }
        }

        /// <summary>Durchschnittlicher Verkaufspreis eines Chips (nominal).</summary>
        public static double Asp(int type, double year)
        {
            double v;
            switch (type)
            {
                case 0: v = Interp(year, new double[] { 1976, 1980, 1985, 1990, 1995, 2000, 2010, 2020, 2025 }, new double[] { 15, 25, 45, 100, 150, 130, 100, 130, 150 }); break;
                case 1: v = Interp(year, new double[] { 1982, 1990, 1995, 2000, 2005, 2010, 2015, 2020, 2025 }, new double[] { 20, 25, 30, 45, 60, 70, 100, 150, 200 }); break;
                case 2: v = Interp(year, new double[] { 1980, 1985, 1990, 1995, 2000, 2010 }, new double[] { 8, 10, 12, 8, 3, 1 }); break;
                default: v = Interp(year, new double[] { 2005, 2010, 2015, 2020, 2025 }, new double[] { 15, 22, 35, 60, 80 }); break;
            }
            if (year > 2025) v *= Econ.Cpi(year) / Econ.Cpi(2025);
            return v;
        }

        public static readonly double[] TierPrice = { 0.8, 1.0, 1.3 };
        static readonly double[] TierAttract = { 1.35, 1.0, 0.7 };
        public static string TierName(int t) => t == 0 ? Loc.T("Preisbrecher", "Value") : t == 1 ? Loc.T("Marktpreis", "Market price") : Loc.T("Premium", "Premium");

        public static double Price(ChipDesign d, double year) => Asp(d.Type, year) * TierPrice[G.Clamp(d.PriceTier, 0, 2)] * Math.Pow(G.Clamp(Rel(d, year), 0.5, 1.5), 0.7);

        /// <summary>Angestrebter Marktanteil: Leistung zählt stark, dazu Preis und Bekanntheit.</summary>
        public static double TargetShare(ChipDesign d, double year, double brand)
        {
            double rel = Rel(d, year);
            if (rel < 0.35) return 0;
            double att = Math.Pow(rel, 3.5) * TierAttract[G.Clamp(d.PriceTier, 0, 2)] * (0.25 + 0.75 * brand) * (d.Lineup ? 1.15 : 1) * (d.Focus == 2 && d.Type == 3 ? 1.25 : 1);
            double s = 0.75 * att / (att + 2.5);
            if (d.Type == 3) s *= 0.3;   // Mobilfunk-SoCs: starke Platzhirsche, Modem fehlt
            return s;
        }

        /// <summary>
        /// Weltmarkt der Auftragsfertigung in Dollar pro Jahr. TSMC begann 1987 mit wenigen Millionen Umsatz, 1995 war es etwa eine Milliarde.
        /// Eine einzelne neue Fabrik bekommt davon höchstens rund 8 % (seit 1.19, vorher waren Fremdaufträge schon 1987 unbegrenzt).
        /// </summary>
        public static double FoundryMarket(double year) => year < 1987 ? 0 : year > 2025 ? 130e9 * Econ.Cpi(year) : Interp(year, new double[] { 1987, 1990, 1995, 2000, 2005, 2010, 2020, 2025 }, new double[] { 0.04e9, 0.4e9, 4e9, 12e9, 20e9, 30e9, 75e9, 130e9 });
        /// <summary>Wafer im Monat, die eine Fabrik an fremde Firmen verkaufen kann.</summary>
        public static double ExternWafers(double capacity, double node, double year, double mood) => year < 1987 ? 0 :
            Math.Min(capacity * G.Clamp(0.35 + 0.25 * mood + (Shortage(year) ? 0.4 : 0) - Age(node, year) * 0.03, 0.1, 0.95), FoundryMarket(year) * 0.08 / 12 / (WaferPrice(node, year) * 0.85));

        /// <summary>Eingebettete und mobile Chips, für Lizenzgebühren (Stück pro Jahr).</summary>
        public static double EmbeddedUnits(double year) => year < 1990 ? 0 : 1e9 * Interp(year, new double[] { 1990, 2000, 2010, 2020, 2025 }, new double[] { 0.5, 2, 6, 25, 30 });

        // ------------------------------------------------------------------ Konkurrenz
        /// <summary>Spitzenmodell des Typs aus der Hardware-Liste des Spiels (nur zur Anzeige).</summary>
        public static string BestRival(int type)
        {
            try
            {
                var h = G.M.hardware_;
                if (h == null || h.hardware_TYP == null) return "";
                int gt = type == 0 ? 0 : type == 1 ? 1 : type == 2 ? 4 : 0;
                int best = -1, bestTech = -1, bestDate = -1;
                for (int i = 0; i < h.hardware_TYP.Length; i++)
                {
                    if (h.hardware_TYP[i] != gt) continue;
                    int date = h.hardware_DATE_YEAR[i] * 12 + h.hardware_DATE_MONTH[i];
                    if (date > G.Year * 12 + G.Month) continue;
                    if (h.hardware_TECH[i] > bestTech || (h.hardware_TECH[i] == bestTech && date > bestDate)) { best = i; bestTech = h.hardware_TECH[i]; bestDate = date; }
                }
                return best >= 0 ? h.GetName(best) : "";
            }
            catch { return ""; }
        }

        public static string Incumbents(int type, double y)
        {
            switch (type)
            {
                case 0: return y < 1985 ? "Intel, Motorola, Zilog, MOS" : y < 2000 ? "Intel, AMD, Motorola, Cyrix" : y < 2020 ? "Intel, AMD" : "Intel, AMD, Apple, Qualcomm";
                case 1: return y < 1995 ? "S3, Matrox, ATI, Tseng" : y < 2001 ? "NVIDIA, 3dfx, ATI, Matrox" : y < 2006 ? "NVIDIA, ATI" : y < 2022 ? "NVIDIA, AMD" : "NVIDIA, AMD, Intel";
                case 2: return y < 1990 ? "Yamaha, MOS, General Instrument" : y < 2000 ? "Creative, Yamaha, Ensoniq, Aureal" : "Realtek, Creative";
                default: return "Qualcomm, Apple, MediaTek, Samsung";
            }
        }

        /// <summary>Historischer Chiplieferant einer NPC-Konsole (für Ausschreibungen).</summary>
        public static string HistoricSupplier(string console, int slot)
        {
            string n = (console ?? "").ToLowerInvariant();
            if (n.Contains("playstation 5") || n.Contains("ps5") || n.Contains("playstation 4") || n.Contains("ps4") || n.Contains("xbox one") || n.Contains("xbox series")) return "AMD";
            if (n.Contains("xbox 360")) return slot == 0 ? "IBM" : "ATI";
            if (n.Contains("xbox")) return slot == 0 ? "Intel" : "NVIDIA";
            if (n.Contains("playstation 3") || n.Contains("ps3")) return slot == 0 ? "IBM, Sony, Toshiba" : "NVIDIA";
            if (n.Contains("playstation 2") || n.Contains("ps2")) return "Sony, Toshiba";
            if (n.Contains("playstation") || n.Contains("psp")) return "LSI, Sony";
            if (n.Contains("switch")) return "NVIDIA";
            if (n.Contains("wii") || n.Contains("gamecube")) return slot == 0 ? "IBM" : "ATI";
            if (n.Contains("64")) return "SGI, NEC";
            if (n.Contains("game boy") || n.Contains("nes") || n.Contains("famicom") || n.Contains("snes")) return "Ricoh, Sharp";
            if (n.Contains("dreamcast") || n.Contains("saturn")) return "Hitachi, NEC";
            if (n.Contains("mega") || n.Contains("genesis")) return "Motorola, Zilog";
            if (n.Contains("atari")) return "MOS, Atari";
            return Loc.T("ein etablierter Chiphersteller", "an established chipmaker");
        }
    }
}
