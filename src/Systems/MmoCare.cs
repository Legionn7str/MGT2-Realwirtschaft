using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// MMO-Pflege (seit 1.15). Eigene MMOs haben zwei Werte: <b>Inhalt</b> (wird von den Spielern verbraucht, Add-ons und
    /// Inhaltsupdates füllen ihn auf) und <b>Zustand</b> (Bugs, Balance, Server, Vertrauen – Patches halten ihn hoch, jedes
    /// Add-on bringt neue Baustellen). Daraus folgt die Zufriedenheit, und sie bestimmt Abwanderung und Rückkehrer.
    /// Statt der harten Abwanderung des Spiels (rund 10 % pro Woche) verlieren gut gepflegte MMOs nur wenige Prozent im Jahr
    /// und laufen so Jahrzehnte. Wer nur Add-on an Add-on reiht, ohne dazwischen große Patches zu bringen, erntet
    /// Add-on-Müdigkeit: schlechtere Wertung, weniger neuer Inhalt, mehr Baustellen und einen Abzocke-Vorwurf.
    /// Patches bringen kein direktes Geld. Vanilla-Updates zählen als Patch; dazu Live-Team-Patches ohne Entwicklungsraum.
    /// </summary>
    public static class MmoCare
    {
        static MmoState S => State.S?.X?.Mmo;
        public static bool On { get { try { return Cfg.MmoOpt.Value && State.Active && S != null; } catch { return false; } } }

        public static bool Applies(gameScript g)
        {
            try { return On && g && g.gameTyp == 1 && !g.typ_mmoaddon && g.IsMyGame(); } catch { return false; }
        }

        public static MmoInfo Info(gameScript g)
        {
            if (S.Games.TryGetValue(g.myID, out var i)) return i;
            i = new MmoInfo { GameId = g.myID, Content = 80, Tech = G.Clamp(40 + g.reviewTotal * 0.5, 40, 92) };
            S.Games[g.myID] = i;
            return i;
        }

        public static MmoInfo Find(int id) => S != null && S.Games.TryGetValue(id, out var i) ? i : null;

        public static double Sat(MmoInfo i) => 0.55 * i.Content + 0.45 * i.Tech;

        public static IEnumerable<gameScript> MyMmos() => G.AllGames.Where(g => Applies(g) && (g.isOnMarket || g.inDevelopment));

        public static List<gameScript> AddonsInDev(gameScript main) => G.AllGames.Where(x => x.inDevelopment && x.typ_mmoaddon && x.originalGameID == main.myID).ToList();

        static void Log(MmoInfo i, string s)
        {
            i.Log.Add(G.DateOf(G.Now) + ": " + s);
            if (i.Log.Count > 30) i.Log.RemoveAt(0);
        }

        // ===================================================================== Woche (aus SellGame)
        public class Pre { public long A; public float Hype; public int Wom, Review; }

        static int _mmoWeek = -1, _mmoCount;
        static int OtherMmos()
        {
            if (_mmoWeek != G.Now)
            {
                _mmoWeek = G.Now;
                _mmoCount = G.AllGames.Count(g => g.gameTyp == 1 && !g.typ_mmoaddon && g.isOnMarket && g.releaseDate <= 0);
            }
            return Math.Max(0, _mmoCount - 1);
        }

        public static Pre Before(gameScript g)
        {
            if (!Applies(g) || !g.isOnMarket || g.releaseDate > 0) return null;
            float hype = 0; try { hype = g.hype; } catch { }
            return new Pre { A = g.abonnements, Hype = hype, Wom = g.weeksOnMarket + 1, Review = g.reviewTotal };
        }

        public static void After(gameScript g, Pre st)
        {
            if (st == null || !g || !g.isOnMarket) return;
            var i = Info(g);
            // Verbrauch und Verschleiß
            double cd = 0.45 * (g.gameSize <= 1 ? 1.4 : g.gameSize >= 4 ? 0.85 : 1.0);
            i.Content = Math.Max(0, i.Content - cd);
            i.Tech = Math.Max(0, i.Tech - 0.18);

            double a0 = st.A;
            // Abwanderung des Spiels zurücknehmen …
            double vChurn = ((a0 - a0 / 102.0 * st.Review) * 0.25 + st.Wom) * (1 + (100 - st.Hype) * 0.01);
            vChurn = G.Clamp(vChurn, 0, a0);
            // … und durch die eigene ersetzen
            double s01 = Sat(i) / 100.0;
            double years = g.weeksOnMarket / 48.0;
            double rate = 0.010 + 0.040 * (1 - s01) + (i.BacklashUntil >= G.Now ? 0.012 : 0) + 0.001 * Math.Min(10, years);
            rate *= G.Clamp(1.25 - st.Review / 200.0, 0.7, 1.25);
            rate *= 1 + Math.Min(0.3, 0.03 * OtherMmos());
            double churn = a0 * rate;
            double lapsed = Math.Max(0, g.sellsTotal - a0);
            double inflow = lapsed * 0.004 * s01 * s01 + a0 * 0.006 * s01 * s01 * s01 + a0 * st.Hype / 100.0 * 0.004 + (i.EventUntil >= G.Now ? a0 * 0.01 : 0);
            inflow = Math.Min(inflow, lapsed);
            long d = (long)Math.Round(vChurn - churn + inflow);
            if (d > 0)
            {
                long over = d;
                try
                {
                    foreach (var r in G.M.arrayRoomScripts)
                    {
                        if (!r || r.typ != 15 || (r.serverReservieren != 0 && r.serverReservieren != 1)) continue;
                        over = r.SetAbos(over);
                        if (over <= 0) break;
                    }
                }
                catch { over = 0; }
                if (over > 0) { d -= over; if (over > a0 * 0.01) i.Tech = Math.Max(0, i.Tech - 0.8); }
            }
            long before = g.abonnements;
            g.abonnements = Math.Max(0, Math.Min(g.sellsTotal, g.abonnements + d));
            g.abonnementsWoche += g.abonnements - before;
            if (g.bestAbonnements < g.abonnements) g.bestAbonnements = g.abonnements;
            i.LastChurn = churn; i.LastInflow = inflow; i.LastNet = g.abonnements - a0;
            i.Hist.Add(g.abonnements);
            if (i.Hist.Count > 156) i.Hist.RemoveAt(0);

            if (i.JobKind >= 0 && G.Now >= i.JobDue) FinishJob(g, i);
        }

        // ===================================================================== Patches
        public static double DevBase(gameScript g)
        {
            double y = g.date_year > 0 ? g.date_year : G.Year;
            double b = (g.costs_entwicklung + g.costs_mitarbeiter) * Econ.Cpi() / Econ.Cpi(y);
            return Math.Max(50000 * Econ.Cpi() / Econ.Cpi(2000), b);
        }

        public class JobDef { public string Name, NameEn, Desc, DescEn; public double Pct; public int Weeks; public double Content, Tech, Work; }
        public static readonly JobDef[] Jobs =
        {
            new JobDef { Name = "Fehler- & Balance-Patch", NameEn = "Bugfix & balance patch", Pct = 0.03, Weeks = 4, Content = 0, Tech = 15, Work = 0.5,
                Desc = "Behebt Fehler, Exploits und Balance-Probleme.", DescEn = "Fixes bugs, exploits and balance issues." },
            new JobDef { Name = "Großes Inhaltsupdate", NameEn = "Major content update", Pct = 0.08, Weeks = 10, Content = 15, Tech = 8, Work = 1.0,
                Desc = "Neue Gebiete, Quests, Raids und Belohnungen – kostenlos für alle Abonnenten.", DescEn = "New zones, quests, raids and rewards – free for all subscribers." },
            new JobDef { Name = "Technik-Überarbeitung", NameEn = "Technical overhaul", Pct = 0.10, Weeks = 14, Content = 0, Tech = 28, Work = 1.0,
                Desc = "Neue Grafik, Server-Umbau, Engine-Pflege, Komfortfunktionen.", DescEn = "New graphics, server rework, engine upkeep, quality-of-life features." },
            new JobDef { Name = "Saison-Event", NameEn = "Seasonal event", Pct = 0.015, Weeks = 3, Content = 5, Tech = 0, Work = 0.25,
                Desc = "Halloween, Jubiläum, Winterfest: holt sechs Wochen lang ehemalige Spieler zurück.", DescEn = "Halloween, anniversary, winter festival: brings back former players for six weeks." },
        };

        public static double JobCost(gameScript g, int k) => Math.Round(DevBase(g) * Jobs[k].Pct / 100) * 100;
        public static int JobWeeks(gameScript g, int k) => (int)Math.Round(Jobs[k].Weeks * (g.gameSize >= 4 ? 1.3 : g.gameSize <= 1 ? 0.8 : 1.0));
        public static string JobName(int k) => k >= 0 && k < Jobs.Length ? (Loc.De ? Jobs[k].Name : Jobs[k].NameEn) : "–";

        public static string StartJob(gameScript g, int k)
        {
            if (!Applies(g) || !g.isOnMarket) return Loc.T("Nur für eigene MMOs im Handel.", "Only for own MMOs on sale.");
            var i = Info(g);
            if (i.JobKind >= 0) return Loc.T("Das Live-Team arbeitet schon an einem Patch.", "The live team is already working on a patch.");
            double c = JobCost(g, k);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.Pay(c, Book.UpdateProjects, "mmo.patch");
            try { g.costs_updates += (long)c; } catch { }
            i.JobKind = k; i.JobStart = G.Now; i.JobDue = G.Now + JobWeeks(g, k); i.JobCost = c;
            Log(i, Loc.T($"{JobName(k)} begonnen ({G.MoneyShort(c)})", $"{JobName(k)} started ({G.MoneyShort(c)})"));
            return null;
        }

        static void FinishJob(gameScript g, MmoInfo i)
        {
            var j = Jobs[i.JobKind];
            i.Content = Math.Min(100, i.Content + j.Content);
            i.Tech = Math.Min(100, i.Tech + j.Tech);
            i.PatchWork += j.Work;
            if (i.JobKind == 3) i.EventUntil = G.Now + 6;
            else { i.PatchCount++; i.LastPatchWeek = G.Now; }
            if (i.JobKind == 1) try { g.AddHype(6); } catch { }
            Log(i, Loc.T($"{JobName(i.JobKind)} ist live", $"{JobName(i.JobKind)} is live"));
            News.Add(Loc.T($"„{g.GetNameSimple()}“: {JobName(i.JobKind)} ist live.", $"\"{g.GetNameSimple()}\": {JobName(i.JobKind)} is live."), News.Own, G.PlayerId);
            i.JobKind = -1; i.JobDue = -1;
        }

        /// <summary>Vanilla-Update fertig (taskUpdate.Complete): zählt als Patch, je nach Umfang.</summary>
        public static void OnUpdate(gameScript g, int devCosts, int gameplay, int other, int bugs)
        {
            if (!Applies(g)) return;
            var i = Info(g);
            double rel = devCosts / DevBase(g);
            double tech = G.Clamp(rel * 300, 4, 30) + Math.Min(6, bugs / 20.0);
            double gpShare = gameplay / Math.Max(1.0, gameplay + other);
            double content = G.Clamp(rel * 80 * gpShare, 0, 10);
            double work = G.Clamp(rel / 0.06, 0.15, 1.5);
            i.Tech = Math.Min(100, i.Tech + tech);
            i.Content = Math.Min(100, i.Content + content);
            i.PatchWork += work;
            i.PatchCount++; i.LastPatchWeek = G.Now;
            Log(i, Loc.T($"Update fertig: Zustand +{tech:0}, Inhalt +{content:0}, Patch-Arbeit +{work * 100:0} %", $"Update done: state +{tech:0}, content +{content:0}, patch work +{work * 100:0}%"));
        }

        // ===================================================================== Add-ons
        /// <summary>Wie schlecht käme ein Add-on jetzt an? 0 = gut, 1 = maximale Add-on-Müdigkeit.</summary>
        public static double Fatigue(gameScript main, MmoInfo i)
        {
            double f = G.Clamp(1 - i.PatchWork, 0, 1);
            if (i.AddonStreak > 0 && f > 0) f = Math.Min(1, f * (1 + 0.5 * i.AddonStreak));
            int since = i.LastAddonWeek >= 0 ? G.Now - i.LastAddonWeek : G.Now - (main.date_year * 48 + Math.Max(0, main.date_month - 1) * 4);
            if (since < 30) f = Math.Max(f, (30 - since) / 30.0 * 0.6);
            return f;
        }

        /// <summary>Beim Wertungsaufruf eines MMO-Add-ons: Müdigkeit anwenden, Inhalt und Zustand anpassen.</summary>
        public static void OnAddonReview(gameScript addon)
        {
            if (!On || !addon || !addon.typ_mmoaddon) return;
            var main = G.Game(addon.originalGameID);
            if (!Applies(main)) return;
            var i = Info(main);
            double f = Fatigue(main, i);
            int pen = (int)Math.Round(10 * f);
            if (pen > 0) { addon.reviewTotal = G.Clamp(addon.reviewTotal - pen, 1, 100); S.AddonPenalty[addon.myID] = pen; }
            double gain = (22 + addon.reviewTotal * 0.18) * (1 - 0.4 * f);
            i.Content = Math.Min(100, i.Content + gain);
            i.Tech = Math.Max(0, i.Tech - (6 + 14 * f));
            if (f >= 0.5)
            {
                i.BacklashUntil = G.Now + 12;
                News.Add(Loc.T($"Spieler werfen dir Abzocke vor: „{addon.GetNameSimple()}“ ist schon das nächste Add-on für „{main.GetNameSimple()}“, aber die alten Baustellen sind nicht behoben.",
                                $"Players accuse you of cash-grabbing: \"{addon.GetNameSimple()}\" is yet another add-on for \"{main.GetNameSimple()}\" while the old problems remain."), News.Own, G.PlayerId, true);
            }
            i.AddonStreak = f >= 0.5 ? i.AddonStreak + 1 : 0;
            i.PatchWork = 0; i.AddonCount++; i.LastAddonWeek = G.Now;
            Log(i, Loc.T($"Add-on „{addon.GetNameSimple()}“: Inhalt +{gain:0}{(pen > 0 ? $", Add-on-Müdigkeit −{pen} Wertung" : "")}", $"Add-on \"{addon.GetNameSimple()}\": content +{gain:0}{(pen > 0 ? $", add-on fatigue −{pen} rating" : "")}"));
        }

        public static void MagWhy(gameScript g, List<string> why)
        {
            if (S != null && g && S.AddonPenalty.TryGetValue(g.myID, out int p) && p > 0) why?.Add(Loc.T("Add-on-Müdigkeit", "add-on fatigue"));
        }

        public static string Readiness(gameScript main, MmoInfo i)
        {
            double f = Fatigue(main, i);
            if (f < 0.05) return Loc.T("Ein Add-on käme jetzt gut an.", "An add-on would be well received now.");
            if (f < 0.5) return Loc.T($"Ein Add-on käme gemischt an (Müdigkeit {f * 100:0} %). Noch ein Patch hilft.", $"An add-on would get a mixed reception (fatigue {f * 100:0}%). Another patch helps.");
            return Loc.T($"Ein Add-on käme jetzt schlecht an (Müdigkeit {f * 100:0} %): erst große Patches!", $"An add-on would be badly received now (fatigue {f * 100:0}%): big patches first!");
        }
    }
}
