using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Konzern-Releasekalender: eigene und Tochter-Releases, große Konkurrenztitel, Kannibalisierung im Launch-Fenster
    /// und Verschieben als Entscheidung.
    /// </summary>
    public static class Calendar
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public class Entry
        {
            public string Name = "", Studio = "";
            public int Week = -1;              // erwarteter Release (absolute Woche), -1 = offen
            public int Genre = -1, Size;
            public double Hype, Progress;
            public bool Mine, Sub, Released;
            public int OrderId = -1, GameId = -1, PubId = -1;
            public double Clash = 1.0;
            public string ClashWith = "";
        }

        public static bool IsOwn(gameScript g)
        {
            if (!g) return false;
            if (g.publisherID == G.PlayerId || g.developerID == G.PlayerId) return true;
            var d = G.Pub(g.developerID); return d && G.IsMySub(d);
        }

        static bool Big(gameScript g) => g.gameSize >= 4 || g.hype >= 60;

        public static List<Entry> Upcoming(int horizon = 52)
        {
            var list = new List<Entry>();
            if (S == null) return list;
            foreach (var o in S.Orders.Where(x => x.Status == 1 && x.Kind != 7 && x.Kind != 8))
            {
                var p = G.Pub(o.PubId); var g = G.Game(o.GameId);
                list.Add(new Entry { Name = Subsidiaries.OrderTitle(o), Studio = p ? p.GetName() : "?", Week = G.Now + Math.Max(0, o.TotalWeeks - o.WeeksDone) + 1, Genre = o.Genre, Size = o.Size, Hype = g ? g.hype : 0, Progress = o.Progress, Mine = true, Sub = true, OrderId = o.Id, GameId = o.GameId, PubId = o.PubId });
            }
            foreach (var g in G.AllGames)
            {
                try
                {
                    if (!g.inDevelopment) continue;
                    if (g.developerID == G.PlayerId)
                    {
                        double prog = 0; try { prog = g.GetProzentGesamt() / 100.0; } catch { }
                        list.Add(new Entry { Name = g.GetNameSimple(), Studio = G.CompanyName, Week = -1, Genre = g.maingenre, Size = g.gameSize, Hype = g.hype, Progress = prog, Mine = true, GameId = g.myID, PubId = G.PlayerId });
                        continue;
                    }
                    if (Subsidiaries.OrderForGame(g.myID) != null) continue;
                    var dp = G.Pub(g.developerID);
                    if (!dp || !Big(g)) continue;
                    int eta = G.Now + Math.Max(1, dp.newGameInWeeks);
                    if (eta - G.Now > horizon) continue;
                    list.Add(new Entry { Name = g.GetNameSimple(), Studio = dp.GetName(), Week = eta, Genre = g.maingenre, Size = g.gameSize, Hype = g.hype, Mine = G.IsMySub(dp), Sub = G.IsMySub(dp), GameId = g.myID, PubId = dp.myID });
                }
                catch { }
            }
            // Kollisionen bewerten
            foreach (var e in list.Where(x => x.Mine && x.Week >= 0))
            {
                double f = 1; var with = new List<string>();
                foreach (var o in list)
                {
                    if (o == e || o.Week < 0 || Math.Abs(o.Week - e.Week) > 3) continue;
                    if (o.Mine && o.Genre == e.Genre) { f *= 0.92; with.Add(o.Name); }
                    else if (!o.Mine && o.Genre == e.Genre && (o.Size >= 4 || o.Hype >= 60)) { f *= 0.94; with.Add(o.Name); }
                    else if (!o.Mine && o.Size >= 5) f *= 0.98;
                }
                e.Clash = f; e.ClashWith = string.Join(", ", with.Take(3));
            }
            return list.OrderBy(x => x.Week < 0 ? int.MaxValue : x.Week).ToList();
        }

        /// <summary>Kannibalisierung in den ersten acht Wochen nach Release (nur eigene Spiele und Töchter).</summary>
        public static void ContributeDemand()
        {
            if (!Cfg.Calendar.Value) return;
            var recent = new List<KeyValuePair<gameScript, int>>();
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || g.weeksOnMarket > 10) continue;
                if (g.typ_addon || g.typ_bundle || g.typ_bundleAddon || g.typ_goty || g.portID >= 0) continue;
                int rw = S.Tracks.TryGetValue(g.myID, out var t) && t.ReleaseWeek >= 0 ? t.ReleaseWeek : G.Now - g.weeksOnMarket;
                recent.Add(new KeyValuePair<gameScript, int>(g, rw));
            }
            foreach (var a in recent)
            {
                if (!IsOwn(a.Key) || a.Key.weeksOnMarket > 8) continue;
                double f = 1;
                foreach (var b in recent)
                {
                    if (b.Key == a.Key || Math.Abs(b.Value - a.Value) > 3) continue;
                    bool same = b.Key.maingenre == a.Key.maingenre;
                    if (same && IsOwn(b.Key)) f *= 0.92;
                    else if (same && Big(b.Key)) f *= 0.94;
                    else if (!IsOwn(b.Key) && b.Key.gameSize >= 5) f *= 0.98;
                }
                if (f < 0.999) Macro.Mul(a.Key.myID, Math.Max(0.75, f), Loc.T("Release-Kollision", "Release clash"));
            }
        }

        public static void RegisterHandlers() { Decisions.Register("cal_clash", OnClashDecision); }

        public static void Weekly()
        {
            if (S == null || !Cfg.Calendar.Value || G.Now % 2 != 0) return;
            foreach (var e in Upcoming(16).Where(x => x.Sub && x.OrderId >= 0 && x.Week - G.Now >= 3 && x.Week - G.Now <= 8 && x.Clash < 0.93))
            {
                if (X.ClashWarned.TryGetValue(e.OrderId, out int w) && G.Now - w < 24) continue;
                X.ClashWarned[e.OrderId] = G.Now;
                var o = S.Orders.FirstOrDefault(x => x.Id == e.OrderId); if (o == null) continue;
                double burn = o.TotalBudget / Math.Max(1, o.TotalWeeks);
                var d = Decisions.Push("cal_clash", Loc.T("Release-Kollision", "Release clash"),
                    Loc.T($"„{e.Name}“ ({e.Studio}) erscheint voraussichtlich in {e.Week - G.Now} Wochen – zeitgleich mit {e.ClashWith}. Erwarteter Verkaufsverlust im Launch-Fenster: etwa {G.Pct(1 - e.Clash, 0)}.\n\nVerschieben kostet weiterlaufende Teamkosten, bringt aber etwas Politur.",
                          $"\"{e.Name}\" ({e.Studio}) is expected in {e.Week - G.Now} weeks – at the same time as {e.ClashWith}. Expected launch-window sales loss: about {G.Pct(1 - e.Clash, 0)}.\n\nDelaying costs ongoing team costs but adds some polish."),
                    Loc.T($"Um 4 Wochen verschieben (ca. {G.MoneyShort(burn * 4 * 0.8)})", $"Delay 4 weeks (about {G.MoneyShort(burn * 4 * 0.8)})"),
                    Loc.T($"Um 8 Wochen verschieben (ca. {G.MoneyShort(burn * 8 * 0.8)})", $"Delay 8 weeks (about {G.MoneyShort(burn * 8 * 0.8)})"),
                    Loc.T("Termin halten", "Keep the date"));
                if (d != null) { d.A = o.Id; d.ExpireWeek = G.Now + 2; }
                break;
            }
        }

        static void OnClashDecision(Decision d, int opt)
        {
            var o = S.Orders.FirstOrDefault(x => x.Id == d.A);
            if (o == null || opt > 1) return;
            Postpone(o, opt == 0 ? 4 : 8);
        }

        public static string Postpone(Order o, int weeks)
        {
            if (o == null || o.Status != 1) return Loc.T("Auftrag läuft nicht.", "Order isn't running.");
            double burn = o.TotalBudget / Math.Max(1, o.TotalWeeks);
            o.ExtraWeeks += weeks; o.DelayWeeks += weeks;
            o.ExtraBudget += burn * weeks * 0.8;
            o.EventBonus += Math.Min(3, weeks * 0.3);
            var p = G.Pub(o.PubId); if (p) p.newGameInWeeks += weeks;
            News.Add(Loc.T($"„{Subsidiaries.OrderTitle(o)}“ wird um {weeks} Wochen verschoben.", $"\"{Subsidiaries.OrderTitle(o)}\" is delayed by {weeks} weeks."), News.Subs, o.PubId, true);
            return null;
        }
    }
}
