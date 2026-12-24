using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Veraltete Engine-Features (seit 1.10). Das Spiel zieht beim Release für jedes neuere, schon erschienene
    /// Feature gleichen Typs Punkte ab: Grafik und Sound je −2, KI und Physik je −1 (Gameplay). Bei langer
    /// Entwicklung erscheinen oft neue Features. Diese Klasse findet solche Spiele, meldet sie und stellt auf
    /// Wunsch auf die neuesten Features der eigenen Engine um – gegen Umstellungskosten.
    /// </summary>
    public static class EngineCheck
    {
        public static bool On { get { try { return Cfg.EngineWarn.Value && G.M && G.M.eF_; } catch { return false; } } }
        static engineFeatures EF => G.M.eF_;

        static readonly string[][] SlotNames =
        {
            new[] { "Grafik", "Graphics" }, new[] { "Sound", "Sound" }, new[] { "KI", "AI" }, new[] { "Physik", "Physics" },
        };
        public static string SlotName(int i) => Loc.De ? SlotNames[i][0] : SlotNames[i][1];

        /// <summary>Abzug je neuerem Feature: Grafik und Sound 2 Punkte, KI und Physik 1 Punkt.</summary>
        public static int Weight(int slot) => slot <= 1 ? 2 : 1;

        public class Slot
        {
            public int Index, Used = -1, Best = -1, PenaltyNow, PenaltyAfter;
            public long Cost;
            public bool CanImprove => Best >= 0 && PenaltyAfter < PenaltyNow;
        }

        /// <summary>Gilt die Prüfung des Spiels für dieses Spiel? (wie im Spiel: eigene Entwicklung, nicht Handy/Retro)</summary>
        public static bool Applies(gameScript g)
        {
            try { return g && g.inDevelopment && g.developerID == G.PlayerId && !g.handy && !g.retro && !g.arcade && g.gameEngineFeature != null && g.gameEngineFeature.Length >= 4; }
            catch { return false; }
        }

        // Zwischenspeicher je Woche: GetOutdatetAmount läuft über alle Features, die Hinweise werden alle 2 s gebaut
        static readonly Dictionary<int, int> _out = new Dictionary<int, int>();
        static int _outWeek = int.MinValue;
        static int Outdated(int f)
        {
            if (f < 0) return 0;
            if (_outWeek != G.Now) { _out.Clear(); _outWeek = G.Now; }
            if (_out.TryGetValue(f, out int n)) return n;
            try { n = EF.GetOutdatetAmount(f); } catch { n = 0; }
            _out[f] = n;
            return n;
        }

        public static List<Slot> Slots(gameScript g)
        {
            var l = new List<Slot>();
            if (!On || !Applies(g)) return l;
            var eng = g.GetEngineScript();
            for (int i = 0; i < 4; i++)
            {
                var s = new Slot { Index = i, Used = g.gameEngineFeature[i] };
                if (s.Used < 0) { l.Add(s); continue; }
                s.PenaltyNow = Outdated(s.Used) * Weight(i);
                s.PenaltyAfter = s.PenaltyNow;
                if (eng && eng.features != null)
                {
                    int typ = EF.engineFeatures_TYP[s.Used];
                    int best = -1;
                    for (int f = 0; f < eng.features.Length && f < EF.engineFeatures_TYP.Length; f++)
                    {
                        if (!eng.features[f] || EF.engineFeatures_TYP[f] != typ || f == s.Used) continue;
                        if (EF.engineFeatures_DATE_YEAR[f] < EF.engineFeatures_DATE_YEAR[s.Used]) continue;
                        if (best < 0 || Outdated(f) < Outdated(best) || (Outdated(f) == Outdated(best) && EF.engineFeatures_DATE_YEAR[f] > EF.engineFeatures_DATE_YEAR[best])) best = f;
                    }
                    if (best >= 0 && Outdated(best) < Outdated(s.Used))
                    {
                        s.Best = best;
                        s.PenaltyAfter = Outdated(best) * Weight(i);
                        s.Cost = SwitchCost(s.Used, best);
                    }
                }
                l.Add(s);
            }
            return l;
        }

        /// <summary>Umstellung mitten in der Entwicklung: Mehrkosten des neuen Features plus 25 % Umstellungsaufwand.</summary>
        public static long SwitchCost(int from, int to)
        {
            try
            {
                double c = Math.Max(0, EF.GetDevCosts(to) - (from >= 0 ? EF.GetDevCosts(from) : 0)) + EF.GetDevCosts(to) * 0.25;
                return (long)Math.Round(Math.Max(c, 1000 * Econ.Cpi()));
            }
            catch { return 0; }
        }

        public static int PenaltyNow(gameScript g) => Slots(g).Sum(s => s.PenaltyNow);
        public static int PenaltySaved(gameScript g) => Slots(g).Where(s => s.CanImprove).Sum(s => s.PenaltyNow - s.PenaltyAfter);
        public static long UpgradeCost(gameScript g) => Slots(g).Where(s => s.CanImprove).Sum(s => s.Cost);

        public static IEnumerable<gameScript> MyDevGames() => G.AllGames.Where(Applies);

        /// <summary>Alle verbesserbaren Features des Spiels auf die neuesten der Engine umstellen.</summary>
        public static string Upgrade(gameScript g)
        {
            if (!On) return Loc.T("Engine-Prüfung ist ausgeschaltet.", "Engine check is off.");
            if (!Applies(g)) return Loc.T("Das Spiel ist nicht mehr in Entwicklung.", "The game is no longer in development.");
            var slots = Slots(g).Where(s => s.CanImprove).ToList();
            if (slots.Count == 0) return Loc.T("Deine Engine hat keine neueren Features für dieses Spiel.", "Your engine has no newer features for this game.");
            long cost = slots.Sum(s => s.Cost);
            if (!G.CanSpend(cost)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(cost)}).", $"Not enough money ({G.MoneyShort(cost)}).");
            G.M.Pay(cost, 10);
            g.costs_entwicklung += cost;
            foreach (var s in slots)
            {
                // Schon fertig entwickelte Features haben ihre Punkte bereits gebracht: Differenz nachbuchen
                bool done = g.devAktFeature > s.Index - 4;
                if (done)
                {
                    g.points_gameplay += Math.Max(0, EF.GetGameplay(s.Best) - EF.GetGameplay(s.Used));
                    g.points_grafik += Math.Max(0, EF.GetGraphic(s.Best) - EF.GetGraphic(s.Used));
                    g.points_sound += Math.Max(0, EF.GetSound(s.Best) - EF.GetSound(s.Used));
                    g.points_technik += Math.Max(0, EF.GetTechnik(s.Best) - EF.GetTechnik(s.Used));
                }
                g.gameEngineFeature[s.Index] = s.Best;
            }
            G.TickerNow(Loc.T($"„{g.GetNameSimple()}“: {slots.Count} Engine-Feature(s) auf den neuesten Stand gebracht ({G.MoneyShort(cost)}).", $"\"{g.GetNameSimple()}\": {slots.Count} engine feature(s) brought up to date ({G.MoneyShort(cost)})."));
            return null;
        }

        /// <summary>Hinweise für Cockpit und Menüpunkte.</summary>
        public static IEnumerable<Reports.Alert> Alerts()
        {
            if (!On) yield break;
            foreach (var g in MyDevGames().ToList())
            {
                var sl = Slots(g);
                int now = sl.Sum(s => s.PenaltyNow);
                if (now <= 0) continue;
                var imp = sl.Where(s => s.CanImprove).ToList();
                int saved = imp.Sum(s => s.PenaltyNow - s.PenaltyAfter);
                long cost = imp.Sum(s => s.Cost);
                string name = g.GetNameSimple();
                yield return new Reports.Alert
                {
                    Level = saved > 0 ? 2 : 1, Bar = "prod", Link = "game:" + g.myID, Entry = "w:GameInfo",
                    Text = saved > 0
                        ? Loc.T($"„{name}“ nutzt veraltete Engine-Features (−{now} Wertungspunkte) – Umstellung möglich ({G.MoneyShort(cost)})", $"\"{name}\" uses outdated engine features (−{now} rating points) – update possible ({G.MoneyShort(cost)})")
                        : Loc.T($"„{name}“ nutzt veraltete Engine-Features (−{now} Wertungspunkte) – deine Engine braucht ein Update", $"\"{name}\" uses outdated engine features (−{now} rating points) – your engine needs an update"),
                };
            }
        }
    }
}
