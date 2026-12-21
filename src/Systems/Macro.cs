using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Konjunktur und Nachfragefaktoren pro Spiel. Der Faktor wird per Transpiler in <c>gameScript.SellGame</c>
    /// auf den Grundfaktor der Nachfrage gerechnet und wirkt damit auf alle Spiele (Spieler und NPC) gleich.
    /// Historische Werte orientieren sich an den Branchenumsätzen: Crash 1983–85 (Nordamerika fast −97 %, weltweit
    /// deutlich weniger), Golfkrise 1990/91, Dotcom-Crash, Finanzkrise 2009 (USA etwa −8 %), Pandemie-Boom 2020 (+20 %)
    /// und die Normalisierung 2022.
    /// </summary>
    public static class Macro
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;
        static readonly Dictionary<int, double> _mods = new Dictionary<int, double>();
        static readonly Dictionary<int, string> _why = new Dictionary<int, string>();

        public static double Current => S == null || !Cfg.Macro.Value ? 1.0 : 1.0 + (X.Demand - 1.0) * Cfg.MacroStrength.Value;

        public static double HistoricTarget(double ym, out string phase)
        {
            phase = Loc.T("Normal", "Normal");
            if (ym >= 1980 && ym < 1983.3) { phase = Loc.T("Videospiel-Boom", "Video game boom"); return 1.05; }
            if (ym >= 1983.3 && ym < 1984.0) { phase = Loc.T("Videospiel-Crash", "Video game crash"); return 0.82; }
            if (ym >= 1984.0 && ym < 1985.6) { phase = Loc.T("Videospiel-Crash", "Video game crash"); return 0.74; }
            if (ym >= 1985.6 && ym < 1986.8) { phase = Loc.T("Erholung nach dem Crash", "Post-crash recovery"); return 0.9; }
            if (ym >= 1990.6 && ym < 1991.6) { phase = Loc.T("Golfkrise und Rezession", "Gulf crisis and recession"); return 0.95; }
            if (ym >= 2001.2 && ym < 2002.0) { phase = Loc.T("Dotcom-Crash", "Dot-com crash"); return 0.97; }
            if (ym >= 2008.75 && ym < 2010.0) { phase = Loc.T("Finanzkrise", "Financial crisis"); return 0.92; }
            if (ym >= 2010.0 && ym < 2011.0) { phase = Loc.T("Schwache Erholung", "Weak recovery"); return 0.97; }
            if (ym >= 2020.2 && ym < 2021.0) { phase = Loc.T("Pandemie-Boom", "Pandemic boom"); return 1.18; }
            if (ym >= 2021.0 && ym < 2022.0) { phase = Loc.T("Pandemie-Nachfrage", "Pandemic demand"); return 1.07; }
            if (ym >= 2022.0 && ym < 2023.0) { phase = Loc.T("Normalisierung nach dem Boom", "Post-boom normalisation"); return 0.95; }
            if (ym >= 2023.0 && ym < 2024.0) { phase = Loc.T("Schwache Konsumlaune", "Weak consumer mood"); return 0.98; }
            return 1.0;
        }

        static double FutureTarget(out string phase)
        {
            if (X.NextCycleYear < 0) X.NextCycleYear = G.Year + UnityEngine.Random.Range(2, 6);
            if (X.CycleUntil >= G.Now) { phase = X.CyclePhase; return X.CycleTarget; }
            if (X.CycleUntil >= 0 && X.CycleTarget != 1.0)
            {
                // Phase vorbei
                X.CycleTarget = 1.0; X.CycleUntil = -1; X.CyclePhase = "";
                X.NextCycleYear = G.Year + UnityEngine.Random.Range(3, 8);
                News.Add(Loc.T("Konjunktur: Die Nachfrage nach Spielen hat sich normalisiert.", "Economy: demand for games has normalised."), News.Market);
            }
            if (G.Year >= X.NextCycleYear && G.Chance(1.0 / 48))
            {
                bool down = G.Chance(0.5);
                if (down)
                {
                    X.CycleTarget = G.Rand(0.91, 0.97);
                    X.CycleUntil = G.Now + UnityEngine.Random.Range(36, 96);
                    X.CyclePhase = Loc.T("Rezession", "Recession");
                    News.Add(Loc.T($"Konjunktur: Rezession – die Spieleverkäufe sinken um etwa {G.Pct(1 - X.CycleTarget, 0)}.", $"Economy: recession – game sales drop by about {G.Pct(1 - X.CycleTarget, 0)}."), News.Market, -1, true);
                }
                else
                {
                    X.CycleTarget = G.Rand(1.02, 1.06);
                    X.CycleUntil = G.Now + UnityEngine.Random.Range(48, 96);
                    X.CyclePhase = Loc.T("Aufschwung", "Upswing");
                    News.Add(Loc.T($"Konjunktur: Aufschwung – Spieler geben etwa {G.Pct(X.CycleTarget - 1, 0)} mehr aus.", $"Economy: upswing – players spend about {G.Pct(X.CycleTarget - 1, 0)} more."), News.Market, -1, true);
                }
            }
            phase = X.CycleTarget == 1.0 ? Loc.T("Normal", "Normal") : X.CyclePhase;
            return X.CycleTarget;
        }

        public static void Weekly()
        {
            if (S == null) return;
            double ym = G.YearF;
            string phase;
            double target = ym < 2026 ? HistoricTarget(ym, out phase) : FutureTarget(out phase);
            // Börsenstimmung wirkt leicht auf die Konsumlaune
            target *= 1 + G.Clamp(S.Market.Mood, -1, 1) * 0.015;
            string old = X.DemandPhase;
            X.Demand += (target - X.Demand) * 0.12;
            X.DemandPhase = phase;
            if (ym < 2026 && old != phase && !string.IsNullOrEmpty(old) && Cfg.Macro.Value && Math.Abs(target - 1) > 0.02)
                News.Add(Loc.T($"Konjunktur: {phase} – Spieleverkäufe {(target < 1 ? "sinken" : "steigen")} um etwa {G.Pct(Math.Abs(target - 1), 0)}.",
                               $"Economy: {phase} – game sales {(target < 1 ? "fall" : "rise")} by about {G.Pct(Math.Abs(target - 1), 0)}."), News.Market, -1, true);
        }

        public static void MonthPost()
        {
            if (S == null) return;
            X.DemandHist.Add((float)Current);
            if (X.DemandHist.Count > 240) X.DemandHist.RemoveAt(0);
        }

        // ------------------------------------------------------------------ Faktoren pro Spiel
        /// <summary>Wird am Ende jedes Wochentakts neu aufgebaut und gilt für die Verkäufe der folgenden Woche.</summary>
        public static void RebuildMods()
        {
            _mods.Clear(); _why.Clear();
            if (S == null) return;
            Safe("Calendar", Calendar.ContributeDemand);
            Safe("PlatformDeals", PlatformDeals.ContributeDemand);
            Safe("AgeRating", AgeRating.ContributeDemand);
            Safe("PubDeals", ProjectFinance.ContributeDemand);
            Safe("Seasons", Seasons.ContributeDemand);
            Safe("Legal", Legal.ContributeDemand);
            Safe("Board", Board.ContributeDemand);
            Safe("Stores", Stores.ContributeDemand);
            Safe("Departments", Departments.ContributeDemand);
            Safe("Streamers", Streamers.ContributeDemand);
            Safe("Esports", Esports.ContributeDemand);
            Safe("Adaptations", Adaptations.ContributeDemand);
            Safe("Cinema", Cinema.ContributeDemand);
            Safe("Reviews", Reviews.ContributeDemand);
            Safe("ExtraPlatforms", ExtraPlatforms.ContributeDemand);
            Safe("SteamSales", SteamSales.ContributeDemand);
            Safe("Modding", Modding.ContributeDemand);
            Safe("Sport", SportLicenses.ContributeDemand);
            Safe("Localization", Localization.ContributeDemand);
            Safe("F2P", F2p.ContributeDemand);
            Safe("CrossGen", CrossGen.ContributeDemand);
        }

        static void Safe(string n, Action a) { try { a(); } catch (Exception e) { Plugin.Err("Demand." + n, e); } }

        public static void Mul(int gameId, double f, string reason = null)
        {
            if (gameId < 0 || Math.Abs(f - 1) < 1e-6) return;
            _mods[gameId] = (_mods.TryGetValue(gameId, out var m) ? m : 1.0) * f;
            if (reason != null)
            {
                string add = reason + " " + (f >= 1 ? "+" : "−") + G.Pct(Math.Abs(f - 1), 0);
                _why[gameId] = _why.TryGetValue(gameId, out var w) ? w + ", " + add : add;
            }
        }

        public static double GameMod(int gameId) => _mods.TryGetValue(gameId, out var m) ? m : 1.0;
        public static string GameWhy(int gameId) => _why.TryGetValue(gameId, out var w) ? w : "";

        /// <summary>Aufruf aus SellGame (Transpiler). Muss schnell und absturzsicher sein.</summary>
        public static float SellFactor(gameScript g)
        {
            try
            {
                if (State.S == null) return 1f;
                double f = Current;
                if (g != null && _mods.TryGetValue(g.myID, out var m)) f *= m;
                return (float)G.Clamp(f, 0.05, 2.5);
            }
            catch { return 1f; }
        }
    }
}
