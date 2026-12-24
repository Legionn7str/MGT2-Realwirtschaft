using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Steam-Sales (seit 1.8): Winter-Sale ab 2007, Sommer-Sale ab 2010, Herbst-Sale ab 2013, Frühlings-Sale ab 2021.
    /// Eigene PC-Spiele auf Steam lassen sich mit Rabatt anmelden. Während des Sales sinkt der Preis, die Nachfrage steigt
    /// (stärker bei hohem Rabatt, guter Wertung und einem Platz auf der Startseite), danach folgt eine kurze Delle.
    /// Katalogspiele nutzen den Sale des Katalogs. Die Teilnahme ist wie bei Steam kostenlos.
    /// </summary>
    public static class SteamSales
    {
        public static bool On { get { try { return Cfg.SteamSalesOpt.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
        static SalesState S { get { var x = State.S?.X; if (x == null) return null; if (x.Sales == null) x.Sales = new SalesState(); return x.Sales; } }
        public static SalesState Data => S;

        public class Ev { public string Key, Name; public int Year, Month, Week, Weeks; public int Start => Year * 48 + (Month - 1) * 4 + (Week - 1); public int End => Start + Weeks - 1; }

        public static readonly double[] Discounts = { 0, 0.10, 0.20, 0.25, 0.33, 0.50, 0.66, 0.75, 0.90 };

        public static List<Ev> Events(int y)
        {
            var l = new List<Ev>();
            if (y >= 2021) l.Add(new Ev { Key = "spring", Name = Loc.T("Steam-Frühlings-Sale", "Steam Spring Sale"), Year = y, Month = 3, Week = 3, Weeks = 1 });
            if (y >= 2010) l.Add(new Ev { Key = "summer", Name = Loc.T("Steam-Sommer-Sale", "Steam Summer Sale"), Year = y, Month = 6, Week = 4, Weeks = 2 });
            if (y >= 2013) l.Add(new Ev { Key = "autumn", Name = Loc.T("Steam-Herbst-Sale", "Steam Autumn Sale"), Year = y, Month = 11, Week = 4, Weeks = 1 });
            if (y >= 2007) l.Add(new Ev { Key = "winter", Name = Loc.T("Steam-Winter-Sale", "Steam Winter Sale"), Year = y, Month = 12, Week = 3, Weeks = 2 });
            return l;
        }

        public static Ev Next(out int week)
        {
            week = -1;
            for (int y = G.Year; y <= G.Year + 2; y++)
                foreach (var e in Events(y)) if (e.End >= G.Now) { week = e.Start; return e; }
            return null;
        }

        public static Ev Running() { var n = Next(out int w); return n != null && w <= G.Now ? n : null; }

        // ------------------------------------------------------------------ Teilnahme
        public static bool IsPc(gameScript g)
        {
            try
            {
                foreach (int id in g.gamePlatform) { var p = ExtraPlatforms.P(id); if (p && p.typ == 0) return true; }
                foreach (int id in ExtraPlatforms.Of(g.myID)) { var p = ExtraPlatforms.P(id); if (p && p.typ == 0) return true; }
            }
            catch { }
            return false;
        }

        public static bool OnSteam(gameScript g)
        {
            if (!IsPc(g)) return false;
            try { if (Stores.On) return Stores.ListedKeys(g).Contains("steam"); } catch { }
            return G.YearF >= 2004;
        }

        public static bool InCatalog(gameScript g) => State.S.Catalog.TryGetValue(g.myID, out var e) && !e.Withdrawn && !g.isOnMarket;

        public static IEnumerable<gameScript> Eligible()
        {
            if (!On || State.S == null) yield break;
            foreach (var g in G.AllGames)
            {
                if (!Catalog.IsMine(g) || g.inDevelopment || g.gameTyp == 2 || g.typ_bundleAddon) continue;
                if (!g.isOnMarket && !InCatalog(g)) continue;
                if (g.isOnMarket && g.weeksOnMarket < 4) continue;
                if (!OnSteam(g)) continue;
                yield return g;
            }
        }

        public static double PlanOf(gameScript g) => S != null && S.Plan.TryGetValue(g.myID, out var d) ? d : (S != null && S.AutoAll ? S.AutoDiscount : 0);
        public static void SetPlan(gameScript g, double d) { if (S == null) return; if (d <= 0) S.Plan.Remove(g.myID); else S.Plan[g.myID] = G.Clamp(d, 0.05, 0.9); }

        /// <summary>Grobe Schätzung des Nachfrageschubs.</summary>
        public static double Boost(gameScript g, double d, bool featured) => 1 + d * 2.5 + (featured ? 0.8 : 0) + Math.Max(0, g.reviewTotal - 60) / 100.0;

        // ------------------------------------------------------------------ Ablauf
        public static void Weekly()
        {
            if (!On) return;
            var s = S; if (s == null) return;
            // laufenden Sale beenden
            if (s.Active.Length > 0 && G.Now > s.ActiveUntil) End();
            if (s.Active.Length > 0) return;
            var ev = Next(out int wk);
            if (ev != null && wk == G.Now) Start(ev);
            else if (ev != null && wk - G.Now == 4) News.Add(Loc.T($"{ev.Name} beginnt in vier Wochen ({Reports.WeekLabel(wk)}, {ev.Weeks} Woche(n)). Spiele anmelden: Spiele & Vertrieb → Steam-Sales.", $"{ev.Name} starts in four weeks ({Reports.WeekLabel(wk)}, {ev.Weeks} week(s)). Sign up games: Games & distribution → Steam sales."), News.Catalog, G.PlayerId, true);
        }

        static void Start(Ev ev)
        {
            var s = S;
            s.Active = ev.Key; s.ActiveFrom = ev.Start; s.ActiveUntil = ev.End;
            s.Running.Clear(); s.UnitsBefore.Clear(); s.RevBefore.Clear();
            int n = 0;
            foreach (var g in Eligible().ToList())
            {
                double d = PlanOf(g); if (d <= 0) continue;
                s.Running[g.myID] = d;
                s.UnitsBefore[g.myID] = g.sellsTotal; s.RevBefore[g.myID] = g.umsatzTotal;
                if (g.isOnMarket && g.verkaufspreis != null)
                {
                    s.SavedPrices[g.myID] = (int[])g.verkaufspreis.Clone();
                    for (int i = 0; i < g.verkaufspreis.Length; i++) if (g.verkaufspreis[i] > 0) g.verkaufspreis[i] = Math.Max(1, (int)Math.Round(g.verkaufspreis[i] * (1 - d)));
                }
                else if (State.S.Catalog.TryGetValue(g.myID, out var e)) { e.SaleDiscount = d; e.SaleUntil = ev.End; }
                n++;
            }
            if (n > 0) News.Add(Loc.T($"{ev.Name} gestartet: {n} deiner Spiele sind reduziert.", $"{ev.Name} started: {n} of your games are discounted."), News.Catalog, G.PlayerId, true);
        }

        static readonly HashSet<int> _featured = new HashSet<int>();

        static void End()
        {
            var s = S;
            var ev = Events(s.ActiveFrom / 48).FirstOrDefault(e => e.Key == s.Active);
            string name = ev?.Name ?? "Steam-Sale";
            long units = 0, rev = 0;
            foreach (var kv in s.Running)
            {
                var g = G.Game(kv.Key); if (!g) continue;
                if (s.SavedPrices.TryGetValue(kv.Key, out var saved) && g.verkaufspreis != null)
                    for (int i = 0; i < g.verkaufspreis.Length && i < saved.Length; i++) g.verkaufspreis[i] = saved[i];
                long u = g.sellsTotal - (s.UnitsBefore.TryGetValue(kv.Key, out var ub) ? ub : g.sellsTotal);
                long r = g.umsatzTotal - (s.RevBefore.TryGetValue(kv.Key, out var rb) ? rb : g.umsatzTotal);
                units += u; rev += r;
                s.History.Add(new SaleResult { Key = s.Active, Year = s.ActiveFrom / 48, GameId = g.myID, Name = g.GetNameSimple(), Discount = kv.Value, Units = u, Revenue = r, Featured = _featured.Contains(g.myID) });
            }
            if (s.History.Count > 400) s.History.RemoveRange(0, s.History.Count - 400);
            if (s.Running.Count > 0)
                News.Add(Loc.T($"{name} vorbei: {units:N0} Einheiten und {G.MoneyShort(rev)} Umsatz mit {s.Running.Count} Spiel(en).", $"{name} over: {units:N0} units and {G.MoneyShort(rev)} revenue with {s.Running.Count} game(s)."), News.Catalog, G.PlayerId, true);
            s.AfterDipUntil = G.Now + 1;
            s.SavedPrices.Clear();
            s.Active = ""; s.ActiveUntil = -1;
            s.Plan.Clear();
            _featured.Clear();
        }

        /// <summary>Preise wiederherstellen, falls der Spielstand mitten im Sale gespeichert wurde und der Sale vorbei ist.</summary>
        public static void AfterLoad()
        {
            var s = S; if (s == null) return;
            if (s.Active.Length > 0 && G.Now > s.ActiveUntil) End();
        }

        public static void ContributeDemand()
        {
            if (!On) return;
            var s = S; if (s == null) return;
            if (s.Active.Length > 0)
            {
                foreach (var kv in s.Running)
                {
                    var g = G.Game(kv.Key); if (!g || !g.isOnMarket) continue;   // Katalogspiele: Sale im Katalog
                    bool feat = _featured.Contains(g.myID);
                    if (!feat && G.Now == s.ActiveFrom && G.Chance(Math.Pow(Math.Max(0, g.reviewTotal) / 100.0, 2) * kv.Value * 0.6)) { _featured.Add(g.myID); feat = true; News.Add(Loc.T($"„{g.GetNameSimple()}“ steht im Steam-Sale auf der Startseite.", $"\"{g.GetNameSimple()}\" is featured on the Steam front page during the sale."), News.Catalog, G.PlayerId, true); }
                    Macro.Mul(g.myID, Boost(g, kv.Value, feat), Loc.T("Steam-Sale", "Steam sale"));
                }
            }
            else if (s.AfterDipUntil >= G.Now)
            {
                foreach (var r in s.History.Where(h => h.Year == G.Year || h.Year == G.Year - 1).Select(h => h.GameId).Distinct())
                {
                    var g = G.Game(r); if (g && g.isOnMarket) Macro.Mul(g.myID, 0.85, Loc.T("nach dem Sale", "after the sale"));
                }
            }
        }
    }

    /// <summary>
    /// Mod-Support (seit 1.8): Mod-Tools ab 1993 (Doom), Mod-Portal bzw. Steam Workshop ab 2011. Fan-Mods sammeln sich mit
    /// Verkäufen und Wertung an und halten ein PC-Spiel länger im Verkauf. Selten wird ein Fan-Mod zum Hit
    /// (wie Counter-Strike oder DotA) – das treibt die Verkäufe des Grundspiels.
    /// </summary>
    public static class Modding
    {
        public static bool On { get { try { return Cfg.ModSupportOpt.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
        static ModdingState S { get { var x = State.S?.X; if (x == null) return null; if (x.Mods == null) x.Mods = new ModdingState(); return x.Mods; } }
        public static ModdingState Data => S;

        public static bool ToolsAvailable => G.YearF >= 1993;
        public static bool WorkshopAvailable => G.YearF >= 2011;

        public static void RegisterHandlers() { Decisions.Register("mod_hit", OnHit); }

        public static ModSupport Of(gameScript g) => g && S != null && S.Games.TryGetValue(g.myID, out var m) ? m : null;

        public static IEnumerable<gameScript> Candidates()
        {
            if (!On || State.S == null) yield break;
            foreach (var g in G.AllGames)
            {
                if (!Catalog.IsMine(g) || g.typ_addon || g.typ_bundle || g.typ_bundleAddon || g.typ_budget || g.typ_goty) continue;
                if (!SteamSales.IsPc(g)) continue;
                if (!g.inDevelopment && !g.isOnMarket && !SteamSales.InCatalog(g)) continue;
                yield return g;
            }
        }

        static double SizeF(gameScript g) => 1 + Math.Max(0, g.gameSize);
        public static double ToolsCost(gameScript g) => 40000 * Econ.Cpi() * SizeF(g);
        public static double WorkshopCost(gameScript g) => 25000 * Econ.Cpi() * SizeF(g);
        public static double Monthly(ModSupport m) => (m.Level >= 2 ? 6000 : 2500) * Econ.Cpi();

        public static string Enable(gameScript g, int level)
        {
            if (!On) return Loc.T("Mod-Support ist in diesem Spielstand aus.", "Mod support is off in this save.");
            if (!ToolsAvailable) return Loc.T("Mod-Tools gibt es erst ab 1993.", "Mod tools only exist from 1993.");
            if (level >= 2 && !WorkshopAvailable) return Loc.T("Mod-Portale und Workshop gibt es erst ab 2011.", "Mod portals and workshops only exist from 2011.");
            var m = Of(g);
            int cur = m?.Level ?? 0;
            if (level <= cur) return Loc.T("Schon eingerichtet.", "Already set up.");
            double cost = (cur < 1 ? ToolsCost(g) : 0) + (level >= 2 ? WorkshopCost(g) : 0);
            if (!G.CanSpend(cost)) return Loc.T("Nicht genug Geld (", "Not enough money (") + G.Money0(cost) + ").";
            G.PayGame(cost, 10, "mod.tools");
            if (m == null) S.Games[g.myID] = m = new ModSupport { GameId = g.myID, SinceWeek = G.Now };
            m.Level = level; m.CostTotal += cost;
            try { Reputation.Change(level >= 2 ? 1.0 : 0.6, null); } catch { }
            return null;
        }

        public static void Disable(gameScript g)
        {
            var m = Of(g); if (m == null) return;
            S.Games.Remove(g.myID);
            try { Reputation.Change(-1.0, Loc.T($"Mod-Support für „{g.GetNameSimple()}“ eingestellt", $"Mod support for \"{g.GetNameSimple()}\" ended")); } catch { }
        }

        /// <summary>Zielzahl der Fan-Mods aus Verkäufen und Wertung.</summary>
        public static double TargetMods(gameScript g, ModSupport m)
        {
            double q = Math.Max(0, g.reviewTotal - 40) / 60.0;
            double t = Math.Sqrt(Math.Max(0, g.sellsTotal)) / 25.0 * (0.3 + q * q * 1.7);
            if (m.Level >= 2) t *= 2.5;
            return Math.Min(5000, t);
        }

        public static double DemandF(gameScript g, ModSupport m)
        {
            if (g.inDevelopment) return 1;
            double f = 1 + Math.Min(0.25, m.Mods / 400.0) * (m.Level >= 2 ? 1.3 : 1);
            if (m.HitUntil >= G.Now) f *= m.HitF;
            return f;
        }

        public static void Weekly()
        {
            if (!On || S == null) return;
            foreach (var m in S.Games.Values.ToList())
            {
                var g = G.Game(m.GameId);
                if (!g) { S.Games.Remove(m.GameId); continue; }
                if (g.inDevelopment) continue;
                double target = TargetMods(g, m);
                m.Mods += (target - m.Mods) * 0.02 + (target > m.Mods ? 0.05 : 0);
                if (m.Mods < 0) m.Mods = 0;
            }
        }

        public static void Monthly()
        {
            if (!On || S == null) return;
            double total = 0;
            foreach (var m in S.Games.Values.ToList())
            {
                var g = G.Game(m.GameId); if (!g || g.inDevelopment) continue;
                total += Monthly(m);
                // Mod-Hit
                if (m.HitUntil < G.Now && !m.HitOffered && g.reviewTotal >= 70 && m.Mods >= 20)
                {
                    double p = Math.Min(0.03, 0.004 * m.Mods / 50.0) * (m.Level >= 2 ? 1.5 : 1);
                    if (G.Chance(p)) StartHit(g, m);
                }
            }
            if (total > 0) G.Pay(total, Book.MiscExpense, "mod.community");
        }

        static readonly string[] HitDe = { "{0}: Total Conversion", "{0} Legends", "Defense of {0}", "{0} Online (Fan-Mod)", "{0}: Battle Royale", "{0} Reforged" };

        static void StartHit(gameScript g, ModSupport m)
        {
            m.HitName = string.Format(HitDe[UnityEngine.Random.Range(0, HitDe.Length)], g.GetNameSimple());
            m.HitUntil = G.Now + 24; m.HitF = G.Rand(1.35, 1.9); m.HitOffered = true;
            double cost = 150000 * Econ.Cpi() * SizeF(g);
            var d = Decisions.Push("mod_hit", Loc.T("Ein Fan-Mod wird zum Hit", "A fan mod becomes a hit"),
                Loc.T($"Der Fan-Mod „{m.HitName}“ für {g.GetNameSimple()} verbreitet sich rasant. Viele kaufen das Grundspiel nur dafür. Die Modder würden gern offiziell mit dir arbeiten.",
                      $"The fan mod \"{m.HitName}\" for {g.GetNameSimple()} is spreading fast. Many buy the base game just for it. The modders would like to work with you officially."),
                Loc.T($"Modder unter Vertrag nehmen und offiziell unterstützen ({G.MoneyShort(cost)}): Hit hält länger und wirkt stärker", $"Sign the modders and support them officially ({G.MoneyShort(cost)}): the hit lasts longer and is stronger"),
                Loc.T("Laufen lassen", "Let it run"));
            d.A = g.myID; d.X = cost;
            News.Add(Loc.T($"Fan-Mod „{m.HitName}“ für {g.GetNameSimple()} wird zum Hit.", $"Fan mod \"{m.HitName}\" for {g.GetNameSimple()} becomes a hit."), News.Catalog, G.PlayerId, true);
        }

        static void OnHit(Decision d, int opt)
        {
            var g = G.Game(d.A); var m = Of(g); if (!g || m == null) return;
            if (opt == 0 && G.CanSpend(d.X))
            {
                G.Pay(d.X, Book.MiscExpense, "mod.hit");
                m.HitUntil += 36; m.HitF += 0.3;
                try { Reputation.Change(1.5, null); } catch { }
            }
        }

        public static void ContributeDemand()
        {
            if (!On || S == null) return;
            foreach (var m in S.Games.Values)
            {
                var g = G.Game(m.GameId); if (!g || g.inDevelopment) continue;
                double f = DemandF(g, m);
                if (f > 1.005) Macro.Mul(g.myID, f, m.HitUntil >= G.Now ? Loc.T("Fan-Mod-Hit", "Fan mod hit") : Loc.T("Fan-Mods", "Fan mods"));
            }
        }

        public static string LevelName(int l) => l >= 2 ? (G.YearF >= 2011 ? Loc.T("Mod-Tools + Workshop", "Mod tools + workshop") : Loc.T("Mod-Tools + Mod-Portal", "Mod tools + mod portal")) : l == 1 ? Loc.T("Mod-Tools", "Mod tools") : Loc.T("kein Mod-Support", "no mod support");
    }
}
