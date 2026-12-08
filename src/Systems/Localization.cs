using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Lokalisierung (seit 1.15). Statt der festen kleinen Abzüge des Spiels zählt, wie groß der Markt einer Sprache im
    /// jeweiligen Jahr und auf den Plattformen des Spiels ist (Japan riesig auf Konsolen, winzig am PC; China ab den 2010ern
    /// am PC und auf Handys; Korea am PC …) und wie viele Spieler dort ein unübersetztes Spiel trotzdem kaufen
    /// (Schweden viele, Japan kaum; Rollenspiele und Strategie brauchen Text, Sport und Action weniger).
    /// Nachlokalisieren, Billig-Übersetzungen (Risiko für die Magazine) und Synchronisation ab 1995.
    /// </summary>
    public static class Localization
    {
        public const int N = 11;
        public const int EN = 0, DE = 1, FR = 2, IT = 3, ES = 4, PL = 5, SV = 6, RU = 7, ZH = 8, KO = 9, JA = 10;
        static LocState S => State.S?.X?.Lang;
        public static bool On { get { try { return Cfg.LocalizationOpt.Value && State.Active && S != null; } catch { return false; } } }

        static readonly string[][] Names =
        {
            new[] { "Englisch", "English" }, new[] { "Deutsch", "German" }, new[] { "Französisch", "French" }, new[] { "Italienisch", "Italian" },
            new[] { "Spanisch", "Spanish" }, new[] { "Polnisch", "Polish" }, new[] { "Schwedisch", "Swedish" }, new[] { "Russisch", "Russian" },
            new[] { "Chinesisch", "Chinese" }, new[] { "Koreanisch", "Korean" }, new[] { "Japanisch", "Japanese" },
        };
        public static string Name(int l) => l >= 0 && l < N ? (Loc.De ? Names[l][0] : Names[l][1]) : "?";
        public static readonly string[] Code = { "EN", "DE", "FR", "IT", "ES", "PL", "SV", "RU", "ZH", "KO", "JA" };

        // Marktanteile je Sprache (Ankerjahre 1976, 1985, 1995, 2005, 2015, 2025), Spanisch mit Lateinamerika, Schwedisch für Skandinavien
        static readonly int[] Years = { 1976, 1985, 1995, 2005, 2015, 2025 };
        static readonly double[][] Share =
        {
            new[] { 70, 55, 48, 42, 35, 32.0 },   // EN
            new[] { 6, 8, 7, 6, 5, 4.5 },         // DE
            new[] { 5, 6, 5, 5, 4, 3.5 },         // FR
            new[] { 1.5, 2, 2.5, 3, 2.5, 2.5 },   // IT
            new[] { 1.5, 2, 3, 4, 5, 5.5 },       // ES
            new[] { 0.2, 0.5, 1, 1.5, 1.5, 1.5 }, // PL
            new[] { 0.8, 1, 1, 1, 1, 1.0 },       // SV
            new[] { 0, 0.3, 1.5, 3, 3.5, 3.0 },   // RU
            new[] { 0, 0.3, 1.5, 4, 18, 22.0 },   // ZH
            new[] { 0, 0.3, 1.5, 4, 4, 4.0 },     // KO
            new[] { 12, 22, 25, 18, 13, 12.0 },   // JA
        };
        // Wie viele kaufen trotzdem, wenn ihre Sprache fehlt
        static readonly double[] Uptake = { 0.05, 0.40, 0.25, 0.35, 0.30, 0.50, 0.75, 0.35, 0.15, 0.25, 0.08 };
        static readonly bool[] DubCulture = { false, true, true, true, true, true, false, true, false, false, true };

        public static bool TextHeavy(gameScript g) => g && new[] { 2, 3, 4, 7, 9, 11, 12, 13, 15 }.Contains(g.maingenre);
        public static bool TextLight(gameScript g) => g && new[] { 0, 1, 5, 6, 8, 10, 14, 16, 17 }.Contains(g.maingenre);
        public static bool Story(gameScript g) => g && new[] { 2, 3, 5, 12, 15, 16, 18 }.Contains(g.maingenre);

        static double Interp(double[] a, double y)
        {
            if (y <= Years[0]) return a[0];
            for (int i = 1; i < Years.Length; i++)
                if (y <= Years[i]) return a[i - 1] + (a[i] - a[i - 1]) * (y - Years[i - 1]) / (Years[i] - Years[i - 1]);
            return a[a.Length - 1];
        }

        /// <summary>Marktanteile (normiert) für eine Plattformart (Magazines.PC/HC/CON/HH/MOB/ARC) im Jahr.</summary>
        public static double[] Shares(double y, int kind)
        {
            var r = new double[N];
            for (int l = 0; l < N; l++)
            {
                double v = Interp(Share[l], y);
                if (kind == Magazines.PC || kind == Magazines.HC)
                {
                    if (l == JA) v *= 0.25; else if (l == KO) v *= 1.6; else if (l == ZH && y >= 2000) v *= 1.4; else if (l == RU || l == PL) v *= 1.4; else if (l == DE) v *= 1.2;
                }
                else if (kind == Magazines.CON || kind == Magazines.ARC)
                {
                    if (l == JA) v *= 1.4; else if (l == ZH) v *= (y >= 2000 && y < 2015 ? 0.15 : 0.35); else if (l == KO) v *= 0.4; else if (l == RU || l == PL) v *= 0.6;
                }
                else if (kind == Magazines.HH)
                {
                    if (l == JA) v *= 1.6; else if (l == ZH || l == KO) v *= 0.5;
                }
                else if (kind == Magazines.MOB)
                {
                    if (l == ZH) v *= 1.6; else if (l == JA || l == KO) v *= 1.2;
                }
                r[l] = v;
            }
            double s = r.Sum();
            if (s > 0) for (int l = 0; l < N; l++) r[l] /= s;
            return r;
        }

        /// <summary>Marktanteile für ein Spiel: Durchschnitt über seine Plattformen.</summary>
        public static double[] SharesFor(gameScript g, double y)
        {
            var plats = Magazines.Plats(g);
            var r = new double[N];
            if (plats.Count == 0) return Shares(y, Magazines.PC);
            foreach (var p in plats)
            {
                var s = Shares(y, Magazines.KindOf(p));
                for (int l = 0; l < N; l++) r[l] += s[l] / plats.Count;
            }
            return r;
        }

        public static double UptakeOf(int l, gameScript g, double y)
        {
            double u = Uptake[l];
            if (TextHeavy(g)) u *= 0.7; else if (TextLight(g)) u *= 1.5;
            if (y < 1985) u *= 1.4;
            return Math.Min(0.9, u);
        }

        public static bool Has(gameScript g, int l)
        {
            try { return g && g.gameLanguage != null && l < g.gameLanguage.Length && g.gameLanguage[l]; } catch { return false; }
        }
        public static bool IsCheap(gameScript g, int l) => g && S != null && S.Cheap.TryGetValue(g.myID, out int m) && (m & (1 << l)) != 0;
        public static bool IsDub(gameScript g, int l) => g && S != null && S.Dub.TryGetValue(g.myID, out int m) && (m & (1 << l)) != 0;

        public static double Quality(gameScript g, int l)
        {
            double q = 1;
            if (IsCheap(g, l)) q = 0.9;
            if (IsDub(g, l) && DubCulture[l]) q *= Story(g) ? 1.08 : 1.03;
            return q;
        }

        /// <summary>Anteil des möglichen Weltmarkts, den das Spiel mit seinen Sprachen erreicht (1 = alles übersetzt).</summary>
        public static double Factor(gameScript g) => Factor(g, G.YearF, null);

        public static double Factor(gameScript g, double y, double[] contrib)
        {
            var sh = SharesFor(g, y);
            double f = 0;
            for (int l = 0; l < N; l++)
            {
                double c = sh[l] * (Has(g, l) ? Quality(g, l) : UptakeOf(l, g, y));
                if (contrib != null) contrib[l] = c;
                f += c;
            }
            return f;
        }

        public static bool Applies(gameScript g)
        {
            try { return On && g && Catalog.IsMine(g) && !g.typ_bundle && !g.typ_bundleAddon && g.gameLanguage != null && g.gameLanguage.Length >= N; } catch { return false; }
        }

        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || !Applies(g)) continue;
                double f = Factor(g);
                if (Math.Abs(f - 1) > 0.005) Macro.Mul(g.myID, f, Loc.T("Lokalisierung", "Localization"));
            }
        }

        // ===================================================================== Nachlokalisieren
        static readonly double[] SizeMult = { 0.5, 0.8, 1.2, 2.0, 3.2, 5.0, 7.0 };
        public static bool DubPossible => G.Year >= 1995;

        public static double Cost(gameScript g, int kind)
        {
            double size = SizeMult[G.Clamp(g.gameSize, 0, SizeMult.Length - 1)];
            double text = TextHeavy(g) ? 1.5 : TextLight(g) ? 0.6 : 1.0;
            double c = 15000 * size * text * Econ.Cpi() / Econ.Cpi(2000);
            if (kind == 1) c *= 0.4;
            if (kind == 2) c *= 3.0 * (Story(g) ? 1.3 : 0.8);
            return Math.Round(c / 100) * 100;
        }

        public static int Weeks(gameScript g, int kind) => kind == 2 ? 8 + g.gameSize * 2 : kind == 1 ? Math.Max(2, 2 + g.gameSize) : 4 + (int)(g.gameSize * 1.5);

        public static LocJob Running(gameScript g, int l) => S?.Jobs.FirstOrDefault(j => j.GameId == g.myID && j.Lang == l);

        public static string Order(gameScript g, int l, int kind)
        {
            if (!On || !g) return Loc.T("Nicht verfügbar.", "Not available.");
            if (Running(g, l) != null) return Loc.T("Dafür läuft schon ein Auftrag.", "There is already a job for this.");
            if (kind == 2)
            {
                if (!DubPossible) return Loc.T("Synchronisation gibt es erst ab 1995 (CD-ROM).", "Dubbing only from 1995 (CD-ROM).");
                if (!Has(g, l)) return Loc.T("Erst übersetzen, dann synchronisieren.", "Translate first, then dub.");
                if (IsDub(g, l)) return Loc.T("Schon synchronisiert.", "Already dubbed.");
            }
            else if (Has(g, l) && !IsCheap(g, l)) return Loc.T("Die Sprache ist schon enthalten.", "The language is already included.");
            double c = Cost(g, kind);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(c, Book.OutsourceDev, "loc." + (kind == 2 ? "dub" : "text"));
            try { g.costs_updates += (long)c; } catch { }
            S.Jobs.Add(new LocJob { GameId = g.myID, Lang = l, Kind = kind, DueWeek = G.Now + Weeks(g, kind), Cost = c });
            return null;
        }

        public static void Weekly()
        {
            if (!On) return;
            foreach (var j in S.Jobs.Where(x => x.DueWeek <= G.Now).ToList())
            {
                S.Jobs.Remove(j);
                var g = G.Game(j.GameId); if (!g || g.gameLanguage == null || j.Lang >= g.gameLanguage.Length) continue;
                if (j.Kind == 2) { S.Dub[g.myID] = (S.Dub.TryGetValue(g.myID, out int d) ? d : 0) | (1 << j.Lang); }
                else
                {
                    g.gameLanguage[j.Lang] = true;
                    int m = S.Cheap.TryGetValue(g.myID, out int c) ? c : 0;
                    m = j.Kind == 1 ? m | (1 << j.Lang) : m & ~(1 << j.Lang);
                    if (m == 0) S.Cheap.Remove(g.myID); else S.Cheap[g.myID] = m;
                }
                string what = j.Kind == 2 ? Loc.T($"{Name(j.Lang)}e Sprachausgabe", $"{Name(j.Lang)} voice-over") : Loc.T($"{Name(j.Lang)}e Fassung", $"{Name(j.Lang)} version");
                News.Add(Loc.T($"„{g.GetNameSimple()}“: {what} fertig.", $"\"{g.GetNameSimple()}\": {what} done."), News.Own, G.PlayerId);
                if (j.Kind == 1 && G.Chance(0.3))
                {
                    try { g.AddHype(-5); } catch { }
                    News.Add(Loc.T($"Spott im Netz: Die billige {Name(j.Lang).ToLower()}e Übersetzung von „{g.GetNameSimple()}“ steckt voller Stilblüten.", $"Ridicule online: the cheap {Name(j.Lang)} translation of \"{g.GetNameSimple()}\" is full of howlers."), News.Own, G.PlayerId);
                }
            }
        }

        // ===================================================================== Magazine
        public static int LangOfCountry(string c) => c == "DE" ? DE : c == "FR" ? FR : c == "JP" ? JA : c == "US" || c == "UK" ? EN : -1;

        /// <summary>Wertungseinfluss für ein Magazin aus einem Land (nur eigene Spiele, ab 1990).</summary>
        public static double MagPref(gameScript g, string country, int year, List<string> why)
        {
            if (!Applies(g) || year < 1990) return 0;
            int l = LangOfCountry(country);
            if (l < 0 || l == EN) return 0;
            if (!Has(g, l)) { why?.Add(Loc.T("nicht übersetzt", "not translated")); return -2; }
            double p = 0;
            if (IsCheap(g, l)) { p -= 3; why?.Add(Loc.T("holprige Übersetzung", "clumsy translation")); }
            if (IsDub(g, l) && Story(g)) { p += 1; why?.Add(Loc.T("Sprachausgabe", "voice-over")); }
            return p;
        }

        /// <summary>Japanische Magazine testen nur, was es auf Japanisch gibt.</summary>
        public static bool AvailableFor(gameScript g, string country)
        {
            if (!Applies(g)) return true;
            return country != "JP" || Has(g, JA);
        }
    }
}
