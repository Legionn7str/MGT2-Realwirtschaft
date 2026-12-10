using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Cross-Gen-Fassungen (seit 1.17): Das Spiel lässt nur Plattformen zu, deren Technikstufe die Engine-Features des
    /// Spiels erreicht. Wer mitten in der Entwicklung auf die neue Engine-Stufe umstellt, verliert damit die Konsolen der
    /// alten Generation. Mit der Option darf ein Spiel zusätzlich auf Plattformen erscheinen, die eine Stufe darunter
    /// liegen – wie PS4-Fassungen von PS5-Spielen. Bedingungen und Folgen:
    /// <list type="bullet">
    /// <item>Mindestens eine Plattform muss die volle Stufe erreichen (die Hauptfassung).</item>
    /// <item>Jede Last-Gen-Fassung kostet einmalig eine Portierung (10 % des Richtwert-Budgets der Spielgröße).</item>
    /// <item>Last-Gen-Fassungen verkaufen sich je Nutzer schwächer (Marktanteil zählt zu 80 %).</item>
    /// </list>
    /// </summary>
    public static class CrossGen
    {
        public static bool On { get { try { return Cfg.CrossGen.Value; } catch { return false; } } }

        /// <summary>So viele Technikstufen darf eine Fassung unter den Engine-Features liegen.</summary>
        public const int Gap = 1;
        /// <summary>Anteil, mit dem der Markt einer Last-Gen-Plattform zählt.</summary>
        public const double SalesWeight = 0.8;

        static ExtState X => State.S.X;

        public static int FeatureTech(int[] features)
        {
            int n = 1;
            try
            {
                var ef = G.M.eF_;
                if (features != null) foreach (int f in features) if (f >= 0 && f < ef.engineFeatures_TECH.Length && ef.engineFeatures_TECH[f] > n) n = ef.engineFeatures_TECH[f];
            }
            catch { }
            return n;
        }
        public static int FeatureTech(gameScript g) => g ? FeatureTech(g.gameEngineFeature) : 1;

        static IEnumerable<platformScript> Plats(gameScript g)
        {
            if (g.gamePlatform != null) foreach (int id in g.gamePlatform) { var p = ExtraPlatforms.P(id); if (p) yield return p; }
            foreach (int id in ExtraPlatforms.Of(g.myID)) { var p = ExtraPlatforms.P(id); if (p) yield return p; }
        }

        /// <summary>Technik der Hauptfassung: die der Engine-Features, höchstens die der stärksten Plattform des Spiels
        /// (sonst wäre jede Fassung „Last-Gen“, wenn die Features über allen Plattformen liegen).</summary>
        public static int MainTech(gameScript g)
        {
            int t = FeatureTech(g), best = 0;
            foreach (var p in Plats(g)) if (p.tech > best) best = p.tech;
            return best > 0 ? Math.Min(t, best) : t;
        }

        /// <summary>Plattformen des Spiels unterhalb der Hauptfassung.</summary>
        public static List<platformScript> LastGen(gameScript g)
        {
            var l = new List<platformScript>();
            if (!g || g.arcade) return l;
            int t = MainTech(g);
            foreach (var p in Plats(g)) if (p.tech < t && !l.Contains(p)) l.Add(p);
            return l;
        }

        public static long PortCost(gameScript g, platformScript p)
        {
            int gap = Math.Max(1, MainTech(g) - (p ? p.tech : 0));
            double c = Econ.RefBudget(g.gameSize) * 0.10 * gap;
            return (long)Math.Round(Math.Max(c, 5000 * Econ.Cpi()));
        }

        /// <summary>Passt diese Plattformauswahl zur Technik der Engine-Features? null = ja, sonst der Grund.</summary>
        public static string Check(int featureTech, IEnumerable<int> techs)
        {
            var l = techs.ToList();
            if (l.Count == 0) return null;
            if (l.Min() < featureTech - Gap)
                return Loc.T($"Eine Plattform liegt mehr als eine Technikstufe unter den Engine-Features (Stufe {featureTech}). Last-Gen-Fassungen gehen nur eine Generation zurück.",
                             $"A platform is more than one tech level below the engine features (level {featureTech}). Last-gen versions only go back one generation.");
            if (l.Max() < featureTech)
                return Loc.T($"Keine Plattform erreicht Technikstufe {featureTech}. Für Last-Gen-Fassungen braucht das Spiel mindestens eine Plattform mit der vollen Stufe (die Hauptfassung).",
                             $"No platform reaches tech level {featureTech}. Last-gen versions need at least one platform at the full level (the main version).");
            return null;
        }

        // ------------------------------------------------------------------ Portierungskosten
        public static void Weekly()
        {
            if (!On || State.S == null) return;
            if (X.CrossGenPaid == null) X.CrossGenPaid = new Dictionary<int, List<int>>();
            foreach (var id in X.CrossGenPaid.Keys.ToList()) { var gg = G.Game(id); if (!gg || !gg.inDevelopment) X.CrossGenPaid.Remove(id); }
            foreach (var g in G.AllGames)
            {
                if (!g || !g.inDevelopment || g.developerID != G.PlayerId || g.arcade || g.typ_contractGame || g.auftragsspiel) continue;
                if (g.typ_addon || g.typ_mmoaddon || g.typ_bundle || g.typ_bundleAddon || g.typ_budget || g.typ_goty) continue;
                var last = LastGen(g);
                if (last.Count == 0) continue;
                if (!X.CrossGenPaid.TryGetValue(g.myID, out var paid)) X.CrossGenPaid[g.myID] = paid = new List<int>();
                foreach (var p in last)
                {
                    if (paid.Contains(p.myID)) continue;
                    long c = PortCost(g, p);
                    G.M.Pay(c, 10);
                    g.costs_entwicklung += c;
                    paid.Add(p.myID);
                    G.TickerNow(Loc.T($"„{g.GetNameSimple()}“: Last-Gen-Fassung für {p.GetName()} (Technik {p.tech}, Hauptfassung {MainTech(g)}) – Portierung {G.MoneyShort(c)}.",
                                      $"\"{g.GetNameSimple()}\": last-gen version for {p.GetName()} (tech {p.tech}, main version {MainTech(g)}) – porting {G.MoneyShort(c)}."));
                }
            }
        }

        // ------------------------------------------------------------------ Verkäufe
        /// <summary>Last-Gen-Plattformen zählen mit 80 % ihres Marktes (gleiche Formel wie im Spiel: 10 bzw. 25 Grundwert plus Marktanteil × Genre).</summary>
        public static void ContributeDemand()
        {
            if (!On) return;
            foreach (var g in G.AllGames)
            {
                if (!g || !g.isOnMarket || g.arcade || !Calendar.IsOwn(g)) continue;
                int t = MainTech(g);
                float b = g.exklusiv ? 25f : 10f, lg = 0f;
                foreach (var p in Plats(g))
                {
                    float s = p.GetMarktanteil() * G.Genres.GetFloatPlatformSells(g.maingenre, p.typ);
                    b += s;
                    if (p.tech < t) lg += s;
                }
                if (lg <= 0 || b <= 0.01f) continue;
                Macro.Mul(g.myID, (b - lg * (1 - SalesWeight)) / b, Loc.T("Last-Gen-Fassung", "last-gen version"));
            }
        }
    }
}
