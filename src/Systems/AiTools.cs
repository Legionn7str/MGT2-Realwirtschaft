using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// KI-Werkzeuge in der Entwicklung (seit 1.7). Ab 2021 Assistenz, ab 2023 generative Werkzeuge, ab 2025 „KI-first“.
    /// Sie beschleunigen die Entwicklung und finden Bugs, kosten aber Lizenzen pro Kopf. Spieler reagieren zunächst
    /// ablehnend (der Gegenwind lässt bis etwa 2038 nach), Grafiker und Sounddesigner fürchten um ihre Jobs, und 2024/25
    /// streiken Synchronsprecher. Wer KI verschweigt, riskiert einen Skandal.
    /// </summary>
    public static class AiTools
    {
        static MediaState M => State.S?.X?.Media;
        public static bool On => Cfg.AiTools.Value && M != null;
        public static int MaxLevel => G.YearF >= 2025 ? 3 : G.YearF >= 2023 ? 2 : G.YearF >= 2021 ? 1 : 0;
        public static int Level => On ? G.Clamp(M.AiLevel, 0, MaxLevel) : 0;

        public static readonly int[] From = { 0, 2021, 2023, 2025 };
        static readonly double[] SpeedBase = { 0, 0.06, 0.14, 0.25 };
        static readonly double[] BugCut = { 0, 0.004, 0.006, 0.003 };
        static readonly double[] LicenseBase = { 0, 20, 60, 150 };      // $ pro Kopf und Monat (Stand 2023)

        public static string LevelName(int l)
        {
            switch (l)
            {
                case 1: return Loc.T("Assistenz (Code-Vervollständigung, Übersetzung, Tests)", "Assistance (code completion, translation, tests)");
                case 2: return Loc.T("Generativ (Konzeptgrafik, Texte, Platzhalter-Stimmen)", "Generative (concept art, text, placeholder voices)");
                case 3: return Loc.T("KI-first (Assets, Stimmen und Tests weitgehend generiert)", "AI-first (assets, voices and tests largely generated)");
                default: return Loc.T("Keine KI", "No AI");
            }
        }

        /// <summary>Werkzeuge werden mit der Zeit besser.</summary>
        public static double Speed(int l) => SpeedBase[G.Clamp(l, 0, 3)] * (1 + G.Clamp((G.YearF - 2025) / 10.0, 0, 1) * 0.6);
        public static double LicensePerHead(int l) => LicenseBase[G.Clamp(l, 0, 3)] * Econ.Cpi() / Econ.Cpi(2023) * (G.YearF > 2030 ? 0.7 : 1);
        public static double MonthlyCost(int l) => LicensePerHead(l) * Math.Max(1, Staff.Workers.Count());

        /// <summary>Abzug in der Nutzerwertung: stark ab 2023, bis etwa 2038 fast verschwunden.</summary>
        public static double Backlash(double year, int lvl)
        {
            if (lvl <= 0) return 0;
            double decay = year < 2023 ? 0.3 : G.Clamp((2038 - year) / 12.0, 0, 1);
            return lvl * 3.5 * decay;
        }

        public static double DiscoverChance(int lvl) => G.Clamp((G.YearF >= 2024 ? 0.12 : 0.08) * lvl * (G.YearF > 2034 ? 0.5 : 1), 0, 0.5);

        public static int LevelUsedFor(gameScript g) => g && M != null && M.AiUsed.TryGetValue(g.myID, out int l) ? l : 0;
        public static void Forget(int gameId) { M?.AiUsed.Remove(gameId); M?.LastDev.Remove(gameId); }

        public static string SetLevel(int l)
        {
            if (!On) return Loc.T("KI-Werkzeuge sind in diesem Spielstand aus.", "AI tools are off in this save.");
            l = G.Clamp(l, 0, 3);
            if (l > MaxLevel) return Loc.T($"Diese Stufe gibt es erst ab {From[l]}.", $"This level only exists from {From[l]}.");
            int old = M.AiLevel;
            if (l == old) return null;
            M.AiLevel = l;
            if (l > 0 && M.AiSince < 0)
            {
                M.AiSince = G.Now;
                News.Add(Loc.T($"{G.CompanyName} setzt in der Entwicklung auf KI-Werkzeuge.", $"{G.CompanyName} adopts AI tools in development."), News.Own, G.PlayerId, true);
            }
            if (l > old)
            {
                Staff.AdjustMotivation(-3 * (l - old));
                Staff.AdjustMotivation(-4 * (l - old), c => c.beruf == 2 || c.beruf == 3);
                State.S.Staff.Trust = G.Clamp(State.S.Staff.Trust - 2 * (l - old), 0, 100);
            }
            else Staff.AdjustMotivation(2 * (old - l), c => c.beruf == 2 || c.beruf == 3);
            return null;
        }

        public static void Weekly()
        {
            if (!On) return;
            int l = Level;
            var dev = Fairs.MyDevGames().ToList();
            var ids = new HashSet<int>(dev.Select(g => g.myID));
            foreach (var k in M.LastDev.Keys.Where(k => !ids.Contains(k)).ToList()) M.LastDev.Remove(k);
            foreach (var g in dev)
            {
                if (l > 0) { M.AiUsed.TryGetValue(g.myID, out int u); if (l > u) M.AiUsed[g.myID] = l; }
                if (!M.LastDev.TryGetValue(g.myID, out float last)) { M.LastDev[g.myID] = g.devPoints_Gesamt; continue; }
                float delta = last - g.devPoints_Gesamt;
                if (l > 0 && delta > 0 && g.devPoints_Gesamt > 1 && g.devPoints > 1)
                {
                    double extra = delta * Speed(l);
                    double cut = Math.Min(extra, Math.Max(0, g.devPoints - 1));
                    g.devPoints -= (float)cut;
                    g.devPoints_Gesamt = Mathf.Max(1, g.devPoints_Gesamt - (float)cut);
                    M.AiWorkTotal += cut;
                }
                if (l > 0 && g.points_bugs > 0) g.points_bugs -= g.points_bugs * (float)BugCut[l];
                M.LastDev[g.myID] = g.devPoints_Gesamt;
            }
            Strike(l, dev);
        }

        static void Strike(int l, List<gameScript> dev)
        {
            if (M.AiStrikeWeek >= 0 || l < 2 || G.YearF < 2024.55 || G.YearF > 2025.55 || dev.Count == 0) return;
            if (State.S.Decisions.Any(d => d.Type == "ai_strike")) return;
            M.AiStrikeWeek = G.Now;
            double cost = 40000 * Econ.Cpi() * Math.Max(1, dev.Count);
            var d0 = Decisions.Push("ai_strike", Loc.T("Synchronsprecher streiken", "Voice actors on strike"),
                Loc.T($"Die Gewerkschaft der Synchronsprecher streikt gegen KI-Stimmen in Videospielen. Sie verlangt eine Zusage, dass deine Projekte ohne generierte Stimmen auskommen. Eine Vereinbarung kostet etwa {G.MoneyShort(cost)} für Nachaufnahmen.",
                      $"The voice actors' union strikes against AI voices in games. It wants a promise that your projects use no generated voices. An agreement costs about {G.MoneyShort(cost)} in re-recordings."),
                Loc.T("Vereinbarung unterschreiben", "Sign the agreement"), Loc.T("Weiter mit KI-Stimmen", "Keep AI voices"));
            if (d0 != null) { d0.X = cost; d0.ExpireWeek = G.Now + 6; }
        }

        static void OnStrike(Decision d, int opt)
        {
            if (opt == 0)
            {
                G.Pay(d.X, Book.MiscExpense, "ai.strike");
                Reputation.Change(1, Loc.T("Vereinbarung mit Synchronsprechern", "Agreement with voice actors"));
                Staff.AdjustMotivation(2, c => c.beruf == 3);
                News.Add(Loc.T($"{G.CompanyName} einigt sich mit den Synchronsprechern.", $"{G.CompanyName} reaches a deal with the voice actors."), News.Own, G.PlayerId, true);
            }
            else
            {
                Reputation.Change(-3, Loc.T("Streikbruch mit KI-Stimmen", "Strike-breaking with AI voices"));
                Staff.AdjustMotivation(-4, c => c.beruf == 3);
                News.Add(Loc.T($"{G.CompanyName} bleibt bei KI-Stimmen – Sprecher rufen zum Boykott auf.", $"{G.CompanyName} sticks with AI voices – actors call for a boycott."), News.Own, G.PlayerId, true);
                foreach (var g in Fairs.MyDevGames()) g.AddHype(-4);
            }
        }

        public static void Monthly()
        {
            if (!On) return;
            int l = Level;
            if (l <= 0) return;
            double c = MonthlyCost(l);
            G.Pay(c, Book.MiscExpense, "ai.license");
            M.AiCostYear += c; M.AiCostTotal += c;
            if (l >= 3) Staff.AdjustMotivation(-0.3, x => x.beruf == 2 || x.beruf == 3);
        }

        public static void YearStart() { if (M != null) M.AiCostYear = 0; }
        public static void RegisterHandlers() { Decisions.Register("ai_strike", OnStrike); }
    }
}
