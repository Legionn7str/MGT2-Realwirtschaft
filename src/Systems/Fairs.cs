using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Messen und Ankündigungen (seit 1.5). Statt der Mad Games Convention im Juli gibt es die echte Sommermesse ihrer Zeit:
    /// Summer CES (bis 1994, Juni), E3 (1995–2001, Mai/Juni), Games Convention in Leipzig (2002–2008, August) und Gamescom
    /// in Köln (ab 2009, August, ab 2019 mit Opening Night Live). Dazu Showcases ohne Stand: Winter CES (bis 1994),
    /// E3-Pressekonferenzen (2002–2019, 2021), Summer Game Fest (ab 2020), Tokyo Game Show (ab 1996) und die
    /// Weltpremieren bei den Game Awards (ab 2014).
    /// Spiele gelten erst als angekündigt, wenn sie auf einer Messe gezeigt oder per eigener Meldung angekündigt wurden.
    /// Kampagnen für nicht angekündigte Spiele wirken nur als Teaser.
    /// </summary>
    public static class Fairs
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.Fairs.Value && S != null && S.X != null && S.X.Ind != null && G.M && !G.M.multiplayer;

        public class Ev
        {
            public int Kind;                // 0 Messe mit Ständen, 1 Showcase, 2 Awards-Premieren
            public string Name, City;
            public int Month, Week;
            public bool Showcase;           // eigene Weltpremieren möglich
        }

        /// <summary>Sommermesse mit Ständen im jeweiligen Jahr.</summary>
        public static Ev BoothFair(int y)
        {
            if (y <= 1994) return new Ev { Kind = 0, Name = "Summer CES", City = "Chicago", Month = 6, Week = 1, Showcase = true };
            if (y <= 2001) return new Ev { Kind = 0, Name = "E3", City = "Los Angeles", Month = 5, Week = 3, Showcase = true };
            if (y <= 2008) return new Ev { Kind = 0, Name = "Games Convention", City = "Leipzig", Month = 8, Week = 3, Showcase = false };
            return new Ev { Kind = 0, Name = "Gamescom", City = Loc.T("Köln", "Cologne"), Month = 8, Week = 3, Showcase = y >= 2019 };
        }

        public static List<Ev> Events(int y)
        {
            var l = new List<Ev>();
            if (y <= 1994) l.Add(new Ev { Kind = 1, Name = "Winter CES", City = "Las Vegas", Month = 1, Week = 2, Showcase = true });
            if ((y >= 2002 && y <= 2019) || y == 2021) l.Add(new Ev { Kind = 1, Name = y == 2021 ? "E3 (online)" : "E3", City = "Los Angeles", Month = 6, Week = 2, Showcase = true });
            if (y >= 2020) l.Add(new Ev { Kind = 1, Name = "Summer Game Fest", City = "Los Angeles", Month = 6, Week = 2, Showcase = true });
            l.Add(BoothFair(y));
            if (y >= 1996) l.Add(new Ev { Kind = 1, Name = "Tokyo Game Show", City = Loc.T("Tokio", "Tokyo"), Month = 9, Week = 3, Showcase = true });
            if (y >= 2014) l.Add(new Ev { Kind = 2, Name = Awards.ShowName(y), City = "Los Angeles", Month = 12, Week = 2, Showcase = true });
            return l.OrderBy(e => e.Month * 10 + e.Week).ToList();
        }

        static int WeekOf(int y, Ev e) => y * 48 + (e.Month - 1) * 4 + (e.Week - 1);

        /// <summary>Nächstes Ereignis, bei dem du eigene Spiele in einer Weltpremiere zeigen kannst.</summary>
        public static Ev NextShowcase(out int week)
        {
            week = -1;
            for (int y = G.Year; y <= G.Year + 1; y++)
                foreach (var e in Events(y))
                {
                    int w = WeekOf(y, e);
                    if (w <= G.Now || !e.Showcase) continue;
                    week = w; return e;
                }
            return null;
        }

        public static string CurrentBoothName() => BoothFair(G.Year).Name;

        // ===================================================================== Ankündigungen eigener Spiele
        public static bool IsAnnounced(gameScript g)
        {
            if (!g) return false;
            if (S?.X?.Ind != null && I.Announced.ContainsKey(g.myID)) return true;
            return g.angekuendigt;
        }

        public static IEnumerable<gameScript> MyDevGames()
        {
            foreach (var g in G.AllGames)
                if (g.inDevelopment && g.developerID == G.PlayerId && !g.schublade && !g.auftragsspiel && !g.pubAngebot) yield return g;
        }

        public static IEnumerable<gameScript> Unannounced() => MyDevGames().Where(g => !IsAnnounced(g));

        static double Fans() { try { return G.Genres.GetAmountFans(); } catch { return 0; } }

        /// <summary>Hype durch die Ankündigung: Bekanntheit des Studios, Stärke der IP, Größe des Projekts.</summary>
        public static double AnnounceHype(gameScript g, int via)
        {
            double fame = Math.Log10(1 + Fans()) * 2.5;
            double ip = 0;
            try { if (g.mainIP >= 0 && g.mainIP != g.myID) { var m = G.Game(g.mainIP); if (m) ip = Math.Min(15, m.ipPunkte / 60.0); } } catch { }
            double size = g.gameSize * 2;
            double baseH = via == 2 ? 14 : via == 1 ? 8 : via == 4 ? 5 : via == 3 ? 0 : 4;
            if (via == 3) return 0;
            double mul = via == 2 ? 1.4 : 1.0;
            return G.Clamp((baseH + fame + ip + size) * mul * (1 + Departments.AnnounceBoost()), 0, 50);
        }

        public static double PressCost(gameScript g) => (15000 + 15000 * g.gameSize) * Econ.Cpi() / Econ.Cpi(2000);
        public static double ShowcaseCost(gameScript g) => G.Lerp(120000, 900000, (G.YearF - 1985) / 40.0) * (0.6 + g.gameSize * 0.25) * Econ.Cpi() / Econ.Cpi(G.Clamp(G.YearF, 1985, 2025));

        /// <summary>Spiel als angekündigt markieren (Hype, Liste „Angekündigte Spiele“).</summary>
        public static void Announce(gameScript g, int via, string where, bool news = true)
        {
            if (!g || S?.X?.Ind == null || I.Announced.ContainsKey(g.myID)) return;
            double h = AnnounceHype(g, via);
            I.Announced[g.myID] = new Announcement { GameId = g.myID, Week = G.Now, Via = via, Where = where ?? "", Hype = h };
            g.angekuendigt = true;
            if (h > 0) g.AddHype((float)h);
            if (g.hype > 100) g.hype = 100;
            if (!news) return;
            string txt;
            switch (via)
            {
                case 1: txt = Loc.T($"{G.CompanyName} zeigt „{g.GetNameSimple()}“ erstmals auf der {where} (+{h:0} Hype).", $"{G.CompanyName} reveals \"{g.GetNameSimple()}\" at {where} (+{h:0} hype)."); break;
                case 2: txt = Loc.T($"Weltpremiere bei {where}: {G.CompanyName} kündigt „{g.GetNameSimple()}“ an (+{h:0} Hype).", $"World premiere at {where}: {G.CompanyName} announces \"{g.GetNameSimple()}\" (+{h:0} hype)."); break;
                case 3: txt = g.releaseDate > 0 ? Loc.T($"„{g.GetNameSimple()}“ wird zusammen mit dem Release-Termin angekündigt.", $"\"{g.GetNameSimple()}\" is announced together with its release date.") : Loc.T($"„{g.GetNameSimple()}“ erscheint ohne vorherige Ankündigung (Shadow Drop).", $"\"{g.GetNameSimple()}\" releases without prior announcement (shadow drop)."); break;
                case 4: txt = Loc.T($"{where} kündigt „{g.GetNameSimple()}“ mit der ersten Kampagne an (+{h:0} Hype).", $"{where} announces \"{g.GetNameSimple()}\" with the first campaign (+{h:0} hype)."); break;
                default: txt = Loc.T($"{G.CompanyName} kündigt „{g.GetNameSimple()}“ an (+{h:0} Hype).", $"{G.CompanyName} announces \"{g.GetNameSimple()}\" (+{h:0} hype)."); break;
            }
            News.Add(txt, News.Own, G.PlayerId, via != 3);
        }

        public static void EnsureAnnounced(gameScript g, int via, string where)
        {
            if (!On || !g || IsAnnounced(g)) return;
            Announce(g, via, where);
        }

        /// <summary>Eigene Pressemeldung mit Trailer.</summary>
        public static string AnnounceByPress(gameScript g)
        {
            if (!On) return Loc.T("Messen & Ankündigungen sind deaktiviert.", "Fairs & announcements are disabled.");
            if (!g || !g.inDevelopment || g.developerID != G.PlayerId) return Loc.T("Kein eigenes Spiel in Entwicklung.", "No own game in development.");
            if (IsAnnounced(g)) return Loc.T("Das Spiel ist schon angekündigt.", "The game is already announced.");
            double c = PressCost(g);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(c, 12, "fair.press");
            g.costs_marketing += (long)Math.Round(c);
            Announce(g, 0, "");
            return null;
        }

        public static string RegisterShowcase(gameScript g)
        {
            if (!On) return Loc.T("Messen & Ankündigungen sind deaktiviert.", "Fairs & announcements are disabled.");
            if (!g || !g.inDevelopment || g.developerID != G.PlayerId) return Loc.T("Kein eigenes Spiel in Entwicklung.", "No own game in development.");
            if (IsAnnounced(g)) return Loc.T("Das Spiel ist schon angekündigt.", "The game is already announced.");
            var e = NextShowcase(out int w);
            if (e == null) return Loc.T("Kein Showcase in Sicht.", "No showcase coming up.");
            if (I.ShowcaseKey != w) { I.ShowcaseGames.Clear(); I.ShowcaseKey = w; }
            if (I.ShowcaseGames.Contains(g.myID)) return Loc.T("Schon angemeldet.", "Already registered.");
            if (I.ShowcaseGames.Count >= 3) return Loc.T("Höchstens drei Weltpremieren pro Showcase.", "At most three world premieres per showcase.");
            double c = ShowcaseCost(g);
            if (!G.CanPay(c)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.PayGame(c, 12, "fair.showcase");
            g.costs_marketing += (long)Math.Round(c);
            I.ShowcaseGames.Add(g.myID);
            return null;
        }

        // ===================================================================== NPC-Ankündigungen
        static bool _inFair;

        /// <summary>Hook vor <c>publisherScript.NewsAnkuendigung</c>: außerhalb der Messen nur ein Teil der NPC-Ankündigungen.</summary>
        public static bool AllowNpcAnnouncement(publisherScript p, gameScript g)
        {
            if (!On || _inFair) return true;
            double stars = p ? p.stars : 30;
            // Große Publisher halten ihre Ankündigungen für die Messen zurück, kleine Studios melden sich direkt.
            double pass = G.Clamp(0.55 - stars / 250.0, 0.15, 0.5);
            return G.Chance(pass);
        }

        static void NpcBatch(Ev e, double chanceBase, int minSize, FairRecord rec)
        {
            var list = new List<KeyValuePair<double, gameScript>>();
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.angekuendigt || g.developerID == G.PlayerId) continue;
                if (g.typ_addon || g.typ_addonStandalone || g.typ_budget || g.typ_bundle || g.typ_bundleAddon || g.typ_goty || g.typ_mmoaddon) continue;
                if (g.gameSize < minSize) continue;
                var dev = G.Pub(g.developerID);
                if (!dev || G.IsClosed(dev)) continue;
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                if (prog < 20) continue;
                double st = dev.stars;
                var pub = G.Pub(g.publisherID); if (pub) st = Math.Max(st, pub.stars);
                if (!G.Chance(G.Clamp(chanceBase + st / 250.0 + g.gameSize * 0.05, 0, 0.95))) continue;
                list.Add(new KeyValuePair<double, gameScript>(st + g.gameSize * 10 + G.Rand(0, 10), g));
            }
            if (list.Count == 0) return;
            _inFair = true;
            try
            {
                foreach (var kv in list.OrderByDescending(x => x.Key))
                {
                    var g = kv.Value;
                    g.angekuendigt = true;
                    g.AddHype((float)(G.Rand(4, 12) + g.gameSize * 2));
                    if (g.hype > 100) g.hype = 100;
                    rec.NpcAnnounced++;
                    if (rec.Highlights.Count < 6) rec.Highlights.Add(g.GetNameSimple() + " (" + G.PubName(g.publisherID >= 0 ? g.publisherID : g.developerID) + ")");
                }
            }
            finally { _inFair = false; }
        }

        // ===================================================================== Ereignisse
        static void RunEvent(Ev e)
        {
            var rec = new FairRecord { Year = G.Year, Week = G.Now, Name = e.Name, Kind = e.Kind };
            switch (e.Kind)
            {
                case 0: NpcBatch(e, 0.3, 0, rec); break;
                case 1: NpcBatch(e, e.Name.StartsWith("Tokyo") ? 0.15 : 0.25, 1, rec); break;
                default: NpcBatch(e, 0.05, 3, rec); break;
            }
            // Weltpremieren des Spielers
            if (e.Showcase && I.ShowcaseKey == G.Now)
            {
                foreach (int id in I.ShowcaseGames.ToList())
                {
                    var g = G.Game(id);
                    if (!g || !g.inDevelopment || IsAnnounced(g)) continue;
                    Announce(g, 2, e.Name);
                    rec.Mine.Add(g.GetNameSimple());
                }
                I.ShowcaseGames.Clear(); I.ShowcaseKey = -1;
            }
            if (rec.NpcAnnounced > 0 || rec.Mine.Count > 0)
            {
                string hl = string.Join(", ", rec.Highlights.Take(4));
                string more = rec.NpcAnnounced > 4 ? Loc.T($" und {rec.NpcAnnounced - 4} weitere", $" and {rec.NpcAnnounced - 4} more") : "";
                if (rec.NpcAnnounced > 0)
                    News.Add(Loc.T($"{e.Name} {G.Year}: Neu angekündigt – {hl}{more}.", $"{e.Name} {G.Year}: newly announced – {hl}{more}."), News.Market, -1, true);
            }
            I.Fairs.Add(rec);
            if (I.Fairs.Count > 120) I.Fairs.RemoveAt(0);
            I.LastFairWeek = G.Now;
            if (e.Kind == 0) OpenBoothMenu(e, rec);
        }

        static FairRecord _boothRec;

        static void OpenBoothMenu(Ev e, FairRecord rec)
        {
            _boothRec = rec;
            try
            {
                if (G.Settings && G.Settings.hideConvention) return;
                G.Gui.ActivateMenu(G.Gui.uiObjects[185]);
                G.Gui.uiObjects[185].GetComponent<Menu_Messe>().Init();
            }
            catch (Exception ex) { Plugin.Err("Fairs.OpenBooth", ex); }
        }

        /// <summary>Hook vor dem Schließen des Messe-Ergebnisses: gezeigte Spiele in Entwicklung gelten als angekündigt.</summary>
        public static void OnBoothResult(gameScript[] games)
        {
            if (!On || games == null) return;
            string where = CurrentBoothName();
            foreach (var g in games)
            {
                if (!g) continue;
                if (g.inDevelopment && g.developerID == G.PlayerId && !IsAnnounced(g)) Announce(g, 1, where);
                if (_boothRec != null && !_boothRec.Mine.Contains(g.GetNameSimple())) _boothRec.Mine.Add(g.GetNameSimple());
            }
        }

        // ===================================================================== Hook-Helfer
        /// <summary>Marketingkampagne der eigenen Abteilung für ein nicht angekündigtes Spiel: nur Teaser-Wirkung.</summary>
        public static bool TeaserOnly(gameScript g) => On && g && g.inDevelopment && g.developerID == G.PlayerId && !IsAnnounced(g);
        public const double TeaserFactor = 0.35;
        static int _teaserHintWeek = -999;
        public static void ResetCaches() { _teaserHintWeek = -999; }
        public static void TeaserHint(gameScript g)
        {
            int since = G.Now - _teaserHintWeek;
            if (since >= 0 && since < 12) return;
            _teaserHintWeek = G.Now;
            News.Add(Loc.T($"„{g.GetNameSimple()}“ ist noch nicht angekündigt – die Kampagne wirkt nur als Teaser (etwa ein Drittel des Hypes). Kündige das Spiel per Pressemeldung oder auf einer Messe an.",
                           $"\"{g.GetNameSimple()}\" isn't announced yet – the campaign only works as a teaser (about a third of the hype). Announce it via press release or at a fair."), News.Own, G.PlayerId, true);
        }

        /// <summary>Namen im Spieltext ersetzen (Mad Games Convention / Awards).</summary>
        public static string RenameText(string s)
        {
            if (s == null || s.IndexOf("Mad Games", StringComparison.Ordinal) < 0) return s;
            if (Cfg.Fairs.Value && s.IndexOf("Mad Games Convention", StringComparison.Ordinal) >= 0) s = s.Replace("Mad Games Convention", CurrentBoothName());
            if (Cfg.Awards.Value && s.IndexOf("Mad Games Award", StringComparison.Ordinal) >= 0) s = s.Replace("Mad Games Awards", Awards.ShowName(G.Year)).Replace("Mad Games Award", Awards.ShowName(G.Year));
            return s;
        }

        // ===================================================================== Takt
        public static void Weekly()
        {
            if (!On) return;
            foreach (var e in Events(G.Year))
            {
                if (e.Kind == 2) continue;   // läuft mit den Awards
                if (e.Month == G.Month && e.Week == G.Week && I.LastFairWeek != G.Now) { RunEvent(e); break; }
            }
            foreach (var g in G.AllGames)
            {
                if (g.developerID != G.PlayerId || g.schublade) continue;
                if (!g.inDevelopment && (g.isOnMarket || g.sellsTotal > 0))
                {
                    // Release ohne Ankündigung (Shadow Drop)
                    if (!I.Announced.ContainsKey(g.myID) && g.weeksOnMarket <= 2 && g.isOnMarket) Announce(g, 3, "", g.weeksOnMarket <= 1);
                    continue;
                }
                if (!g.inDevelopment) continue;
                // Ankündigungsmüdigkeit: über eineinhalb Jahre angekündigt und noch nicht erschienen
                if (I.Announced.TryGetValue(g.myID, out var a) && G.Now - a.Week > 72 && g.hype > 10) g.hype = Math.Max(10, g.hype - 0.3f);
                // Spiel des Spielers vom Spiel selbst als angekündigt markiert
                if (g.angekuendigt && !I.Announced.ContainsKey(g.myID)) I.Announced[g.myID] = new Announcement { GameId = g.myID, Week = G.Now, Via = 0 };
            }
            // Aufräumen
            foreach (var id in I.Announced.Keys.ToList()) { var g = G.Game(id); if (!g || (!g.inDevelopment && G.Now - I.Announced[id].Week > 480)) I.Announced.Remove(id); }
        }

        /// <summary>Am Awards-Abend (ab 2014): Weltpremieren und große NPC-Ankündigungen.</summary>
        public static void RunAwardsPremieres(int y)
        {
            if (!On || y < 2014) return;
            var e = Events(y).FirstOrDefault(x => x.Kind == 2);
            if (e != null) RunEvent(e);
        }

        public static void AfterLoad()
        {
            if (!On) return;
            foreach (var id in I.Announced.Keys.ToList()) { var g = G.Game(id); if (g && g.inDevelopment) g.angekuendigt = true; }
        }
    }
}
