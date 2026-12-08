using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Echte Spielemagazine (seit 1.14). Zum Release testen die Magazine und Testseiten, die es in dem Jahr gibt und die eine
    /// der Plattformen des Spiels abdecken (Famitsu, Edge, GameStar, IGN, Zzap!64 …). Jedes wertet auf seiner eigenen Skala,
    /// mit eigener Strenge und eigenen Vorlieben (Genre, japanische Hardware, große oder kleine Spiele, Heimvorteil).
    /// Der Durchschnitt aller Tests (bis 1998 Pressespiegel, 1999–2000 GameRankings, ab 2001 Metascore) wird die Wertung des Spiels.
    /// Dazu exklusive Vorschauen (Hype, Bonus bei diesem Magazin, die Konkurrenzblätter sind verschnupft) und monatliche Titelstorys.
    /// Die Einzelwertungen hängen fest an Spiel und Magazin (gleicher Zufall bei gleicher Ausgangslage).
    /// </summary>
    public static class Magazines
    {
        public const int PC = 1, HC = 2, CON = 4, HH = 8, MOB = 16, ARC = 32;

        public static MagState S => State.S?.X?.Mags;
        public static bool On { get { try { return Cfg.MagazinesOpt.Value && State.Active && S != null; } catch { return false; } } }

        public class Score
        {
            public RealMag Mag;
            public double Native, Norm;
            public int[] Sub;
            public bool Exclusive;
            public List<string> Why = new List<string>();
        }

        public class Result
        {
            public int R0 = -1, Avg, Week = -1;
            public bool Stored;
            public List<Score> Scores = new List<Score>();
        }

        // ===================================================================== Plattformen
        class PlatInfo { public int Kind; public HashSet<string> Tags = new HashSet<string>(); public bool JapanHw; }
        static readonly Dictionary<int, PlatInfo> _plat = new Dictionary<int, PlatInfo>();

        public static void ResetCaches() { _plat.Clear(); }

        static bool Has(string s, params string[] keys)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (var k in keys) if (s.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static int KindOf(platformScript p) => Info(p).Kind;

        static PlatInfo Info(platformScript p)
        {
            if (_plat.TryGetValue(p.myID, out var pi)) return pi;
            pi = new PlatInfo();
            string name = "", maker = "";
            try { name = p.GetName() ?? ""; } catch { }
            try { maker = p.GetManufacturer() ?? ""; } catch { }
            bool pcName = System.Text.RegularExpressions.Regex.IsMatch(name, @"(^|[^A-Za-z])PC([^A-Za-z]|$)") || Has(name, "Personal Computer", "Windows", "DOS");
            switch (p.typ)
            {
                case 0:
                    bool pc = pcName || Has(maker, "ICM", "IBM", "Beam", "Valve", "Walve");
                    pi.Kind = pc ? PC : HC;
                    if (pc) pi.Tags.Add("pc");
                    break;
                case 1: pi.Kind = CON; break;
                case 2: pi.Kind = HH; break;
                case 3: pi.Kind = MOB; break;
                default: pi.Kind = ARC; break;
            }
            if (Has(maker, "Nintendo", "Mintendu")) pi.Tags.Add("nintendo");
            if (Has(maker, "Sony", "Pony")) pi.Tags.Add("sony");
            if (Has(maker, "Sega", "Siga")) pi.Tags.Add("sega");
            if (Has(maker, "Microsoft", "Minisoft")) pi.Tags.Add("microsoft");
            if (Has(name, "Amiga", "Amigo")) pi.Tags.Add("amiga");
            else if (p.typ == 0 && Has(maker, "Commodore", "Commander")) pi.Tags.Add("c64");
            if (Has(maker, "Sinclair", "Sintech")) pi.Tags.Add("zx");
            pi.JapanHw = pi.Tags.Contains("nintendo") || pi.Tags.Contains("sony") || pi.Tags.Contains("sega")
                         || Has(maker, "NEC", "MEC", "SNK", "SMK", "Bandai", "Pandai", "Epoch", "Epic Co.", "Casio", "Kaiso");
            _plat[p.myID] = pi;
            return pi;
        }

        public static List<platformScript> Plats(gameScript g)
        {
            var l = new List<platformScript>();
            if (!g) return l;
            try { if (g.gamePlatform != null) foreach (int id in g.gamePlatform) { var p = ExtraPlatforms.P(id); if (p && !l.Contains(p)) l.Add(p); } } catch { }
            try { foreach (int id in ExtraPlatforms.Of(g.myID)) { var p = ExtraPlatforms.P(id); if (p && !l.Contains(p)) l.Add(p); } } catch { }
            return l;
        }

        public static bool Covers(RealMag m, List<platformScript> plats)
        {
            foreach (var p in plats)
            {
                var pi = Info(p);
                if ((m.Cov & pi.Kind) == 0) continue;
                if (string.IsNullOrEmpty(m.Only)) return true;
                foreach (var t in m.Only.Split('|')) if (pi.Tags.Contains(t)) return true;
            }
            return false;
        }

        public static string CoverageText(RealMag m)
        {
            if (!string.IsNullOrEmpty(m.Only))
            {
                var o = m.Only.Split('|').Select(t =>
                    t == "pc" ? "PC" : t == "nintendo" ? "Nintendo" : t == "sony" ? "PlayStation" : t == "c64" ? "Commodore 64" : t == "amiga" ? "Amiga" : t == "zx" ? "ZX Spectrum" : t);
                return Loc.T("nur ", "only ") + string.Join(", ", o);
            }
            var l = new List<string>();
            if ((m.Cov & PC) != 0) l.Add("PC");
            if ((m.Cov & HC) != 0) l.Add(Loc.T("Heimcomputer", "home computers"));
            if ((m.Cov & CON) != 0) l.Add(Loc.T("Konsolen", "consoles"));
            if ((m.Cov & HH) != 0) l.Add(Loc.T("Handhelds", "handhelds"));
            if ((m.Cov & MOB) != 0) l.Add(Loc.T("Handys", "mobile"));
            if ((m.Cov & ARC) != 0) l.Add(Loc.T("Arcade", "arcade"));
            return string.Join(", ", l);
        }

        public static string StrictName(double s) =>
            s <= -6 ? Loc.T("sehr streng", "very strict") : s <= -2 ? Loc.T("streng", "strict") : s < 2 ? Loc.T("ausgewogen", "balanced") : s < 4 ? Loc.T("großzügig", "generous") : Loc.T("sehr großzügig", "very generous");

        // ===================================================================== Wertung
        static int DevCountry(gameScript g)
        {
            try
            {
                if (g.developerID == G.PlayerId) return G.CountryId;
                var p = G.Pub(g.developerID);
                return p ? p.country : -1;
            }
            catch { return -1; }
        }

        public static bool IsMine(gameScript g) => g && (g.developerID == G.PlayerId || g.publisherID == G.PlayerId || g.ownerID == G.PlayerId);

        static Random Rng(int gameId, int magId, int salt) => new Random(unchecked(gameId * 73856093 ^ magId * 19349663 ^ salt * 83492791 ^ 0x5bd1e995));

        static double Gauss(Random r)
        {
            double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(Math.Max(1e-9, u1))) * Math.Sin(2.0 * Math.PI * u2);
        }

        /// <summary>Vorlieben des Magazins für dieses Spiel (ohne Zufall) und die Gründe.</summary>
        public static double Pref(RealMag m, gameScript g, List<platformScript> plats, int excl, List<string> why)
        {
            double pref = 0;
            if (m.Likes.Contains(g.maingenre)) { pref += 4; why?.Add(Loc.T("mag ", "likes ") + G.GenreName(g.maingenre)); }
            else if (g.subgenre >= 0 && m.Likes.Contains(g.subgenre)) { pref += 1.5; why?.Add(Loc.T("mag ", "likes ") + G.GenreName(g.subgenre)); }
            if (m.Dislikes.Contains(g.maingenre)) { pref -= 4; why?.Add(Loc.T("mag kein ", "dislikes ") + G.GenreName(g.maingenre)); }
            else if (g.subgenre >= 0 && m.Dislikes.Contains(g.subgenre)) { pref -= 1.5; why?.Add(Loc.T("mag kein ", "dislikes ") + G.GenreName(g.subgenre)); }
            int dc = DevCountry(g);
            if (m.JpBias)
            {
                if (plats.Any(p => Info(p).JapanHw)) { pref += 2; why?.Add(Loc.T("japanische Hardware", "Japanese hardware")); }
                if (dc == 1) { pref += 2; why?.Add(Loc.T("japanisches Studio", "Japanese studio")); }
                else if (dc >= 0) pref -= 1;
            }
            if (m.BigBias)
            {
                double b = g.gameSize >= 4 ? 2 : g.gameSize >= 3 ? 1 : g.gameSize <= 1 ? -1 : 0;
                pref += b;
                if (b > 0) why?.Add(Loc.T("große Produktion", "big production")); else if (b < 0) why?.Add(Loc.T("kleines Spiel", "small game"));
            }
            if (m.IndieBias)
            {
                double b = g.gameSize <= 2 ? 2 : g.gameSize >= 4 ? -1 : 0;
                pref += b;
                if (b > 0) why?.Add(Loc.T("mag kleine Spiele", "likes small games")); else if (b < 0) why?.Add(Loc.T("Blockbuster", "blockbuster"));
                if (g.typ_nachfolger) { pref -= 1.5; why?.Add(Loc.T("Fortsetzung", "sequel")); }
            }
            if (dc >= 0 && dc == RealMagazines.CountryId(m.Country)) { pref += 1.5; why?.Add(Loc.T("Heimvorteil", "home advantage")); }
            pref += Localization.MagPref(g, m.Country, g.date_year > 0 ? g.date_year : G.Year, why);
            pref += SportLicenses.MagPref(g, why);
            pref += F2p.ReviewDelta(g, why);
            MmoCare.MagWhy(g, why);
            if (excl == m.Id) { pref += 2; why?.Add(Loc.T("exklusive Vorschau", "exclusive preview")); }
            else if (excl > 0)
            {
                var em = RealMagazines.Get(excl);
                if (em != null && em.Country == m.Country && !m.Online && !em.Online) { pref -= 1; why?.Add(Loc.T($"verschnupft ({em.Name} hatte die Vorschau)", $"miffed ({em.Name} got the preview)")); }
            }
            return pref;
        }

        static double StepOf(RealMag m, int year) => m.StepChangeYear > 0 && year >= m.StepChangeYear ? 1 : m.Step;

        static Score Make(RealMag m, gameScript g, double r0, List<platformScript> plats, int excl, int year)
        {
            var sc = new Score { Mag = m, Exclusive = excl == m.Id };
            double s = r0 + m.Strict + Pref(m, g, plats, excl, sc.Why) + Gauss(Rng(g.myID, m.Id, 2)) * m.Spread;
            s = G.Clamp(s, 5, 100);
            if (m.Scale == 40)
            {
                var r = Rng(g.myID, m.Id, 3);
                sc.Sub = new int[4];
                for (int i = 0; i < 4; i++) sc.Sub[i] = G.Clamp((int)Math.Round(s / 10 + Gauss(r) * 0.6, MidpointRounding.AwayFromZero), 1, 10);
                sc.Native = sc.Sub.Sum();
            }
            else
            {
                double step = StepOf(m, year);
                double min = m.Scale == 100 ? 1 : step;
                sc.Native = G.Clamp(Math.Round(s / 100 * m.Scale / step, MidpointRounding.AwayFromZero) * step, min, m.Scale);
            }
            sc.Norm = sc.Native / m.Scale * 100;
            return sc;
        }

        /// <summary>Welche Magazine testen das Spiel? Abhängig von Plattformen, Größe, Hype und Reichweite.</summary>
        static List<RealMag> Reviewers(gameScript g, List<platformScript> plats, int year, int excl, double hype)
        {
            var cover = RealMagazines.All.Where(m => m.ActiveIn(year) && Covers(m, plats) && Localization.AvailableFor(g, m.Country)).ToList();
            var l = new List<RealMag>();
            foreach (var m in cover)
            {
                double p = (m.Online ? 0.42 : 0.32) + 0.11 * g.gameSize + hype / 250 + m.Reach * 0.03 + (IsMine(g) ? 0.1 : 0);
                if (g.gameSize >= 4) p = Math.Max(p, 0.92);
                if (m.Id == excl || Rng(g.myID, m.Id, 1).NextDouble() < p) l.Add(m);
            }
            // Mindestens zwei Tests (eigene Spiele drei), sonst schwankt die Wertung zu stark
            int min = Math.Min(cover.Count, IsMine(g) ? 3 : 2);
            foreach (var m in cover.OrderByDescending(m => m.Reach))
            {
                if (l.Count >= min) break;
                if (!l.Contains(m)) l.Add(m);
            }
            return l;
        }

        public static Result Compute(gameScript g, double r0, int year, int excl, double hype)
        {
            var res = new Result { R0 = (int)Math.Round(r0) };
            var plats = Plats(g);
            foreach (var m in Reviewers(g, plats, year, excl, hype)) res.Scores.Add(Make(m, g, r0, plats, excl, year));
            if (res.Scores.Count > 0) res.Avg = G.Clamp((int)Math.Round(res.Scores.Average(x => x.Norm), MidpointRounding.AwayFromZero), 1, 100);
            return res;
        }

        // ===================================================================== Speichern
        static string Encode(Result r)
        {
            var parts = r.Scores.Select(x => x.Mag.Id + "=" + (x.Sub != null ? string.Join("-", x.Sub) : x.Native.ToString("0.##", CultureInfo.InvariantCulture)));
            return string.Join(";", parts);
        }

        static Result Decode(gameScript g, MagRec rec)
        {
            var res = new Result { R0 = rec.R0, Avg = rec.Avg, Week = rec.Week, Stored = true };
            var plats = Plats(g);
            int excl = S.Previews.TryGetValue(g.myID, out int e) ? e : -1;
            foreach (var part in (rec.S ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 || !int.TryParse(kv[0], out int id)) continue;
                var m = RealMagazines.Get(id); if (m == null) continue;
                var sc = new Score { Mag = m, Exclusive = excl == id };
                if (kv[1].Contains("-"))
                {
                    sc.Sub = kv[1].Split('-').Select(x => int.TryParse(x, out int v) ? v : 0).ToArray();
                    sc.Native = sc.Sub.Sum();
                }
                else double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sc.Native);
                sc.Norm = sc.Native / m.Scale * 100;
                Pref(m, g, plats, excl, sc.Why);
                res.Scores.Add(sc);
            }
            return res;
        }

        /// <summary>Pressespiegel eines Spiels: gespeichert oder (alte Spiele) passend zur Wertung nachgebaut.</summary>
        public static Result Of(gameScript g)
        {
            if (!g || S == null) return null;
            if (S.Recs.TryGetValue(g.myID, out var rec)) return Decode(g, rec);
            if (g.reviewTotal <= 0 || g.inDevelopment || g.date_year <= 0) return null;
            if (g.typ_bundle || g.typ_bundleAddon) return null;
            double r0 = g.reviewTotal;
            Result res = null;
            for (int i = 0; i < 4; i++)
            {
                res = Compute(g, r0, g.date_year, -1, 0);
                if (res.Scores.Count == 0) return null;
                int d = g.reviewTotal - res.Avg;
                if (d == 0) break;
                r0 += d;
            }
            res.Avg = g.reviewTotal; res.R0 = -1; res.Week = g.date_year * 48 + Math.Max(0, g.date_month - 1) * 4;
            return res;
        }

        // ===================================================================== Release
        /// <summary>Nach <c>gameScript.CalcReview(false)</c>: Magazine testen, ihr Durchschnitt wird die Wertung.</summary>
        public static void OnReview(gameScript g)
        {
            if (!On || !g || g.reviewTotal <= 0) return;
            if (g.typ_bundle || g.typ_bundleAddon || g.typ_goty) return;
            if (S.Recs.ContainsKey(g.myID)) return;
            int r0 = g.reviewTotal;
            int excl = S.Previews.TryGetValue(g.myID, out int e) ? e : -1;
            double hype = 0; try { hype = g.GetHype(); } catch { }
            var res = Compute(g, r0, G.Year, excl, hype);
            if (res.Scores.Count == 0) return;
            g.reviewTotal = res.Avg;
            S.Recs[g.myID] = new MagRec { R0 = r0, Avg = res.Avg, Week = G.Now, S = Encode(res) };
            if (IsMine(g))
            {
                var top = res.Scores.OrderByDescending(x => x.Mag.Reach).Take(3).Select(x => x.Mag.Name + " " + NativeText(x));
                int d = res.Avg - r0;
                News.Add(Loc.T($"Pressespiegel „{g.GetNameSimple()}“: {AvgName(G.Year)} {res.Avg} aus {res.Scores.Count} Tests ({string.Join(", ", top)}){(d != 0 ? $" – die Presse {(d > 0 ? "hebt" : "senkt")} die Wertung um {Math.Abs(d)}" : "")}.",
                                $"Press review \"{g.GetNameSimple()}\": {AvgName(G.Year)} {res.Avg} from {res.Scores.Count} reviews ({string.Join(", ", top)}){(d != 0 ? $" – the press {(d > 0 ? "raises" : "lowers")} the rating by {Math.Abs(d)}" : "")}."), News.Own, G.PlayerId);
            }
        }

        // ===================================================================== Vorschauen
        public static IEnumerable<RealMag> PreviewTargets(gameScript g)
        {
            var plats = Plats(g);
            return RealMagazines.All.Where(m => m.ActiveIn(G.Year) && Covers(m, plats)).OrderByDescending(m => m.Reach);
        }

        public static double PreviewHype(RealMag m, gameScript g) => 3 + m.Reach * 0.8 + g.gameSize * 0.5;

        public static string GivePreview(gameScript g, int magId)
        {
            if (!On || !g) return Loc.T("Nicht verfügbar.", "Not available.");
            if (!g.inDevelopment) return Loc.T("Das Spiel ist schon erschienen.", "The game is already out.");
            if (S.Previews.ContainsKey(g.myID)) return Loc.T("Für dieses Spiel gab es schon eine exklusive Vorschau.", "This game already had an exclusive preview.");
            var m = RealMagazines.Get(magId);
            if (m == null || !m.ActiveIn(G.Year) || !Covers(m, Plats(g))) return Loc.T("Dieses Magazin berichtet nicht über die Plattformen des Spiels.", "This magazine doesn't cover the game's platforms.");
            double h = PreviewHype(m, g);
            try { g.AddHype((float)h); } catch { }
            S.Previews[g.myID] = magId;
            News.Add(Loc.T($"Exklusiv in {m.Name}: erste Vorschau auf „{g.GetNameSimple()}“ (+{h:0} Hype).", $"Exclusive in {m.Name}: first preview of \"{g.GetNameSimple()}\" (+{h:0} hype)."), News.Own, G.PlayerId);
            return null;
        }

        // ===================================================================== Monatlich: Titelstorys, Aufräumen
        public static void Monthly()
        {
            if (!On) return;
            var s = S;
            if (s.PruneYear != G.Year)
            {
                s.PruneYear = G.Year;
                int limit = G.Now - 15 * 48;
                var mine = new HashSet<int>(G.AllGames.Where(IsMine).Select(g => g.myID));
                foreach (var id in s.Recs.Where(kv => kv.Value.Week < limit && !mine.Contains(kv.Key)).Select(kv => kv.Key).ToList()) s.Recs.Remove(id);
                var alive = new HashSet<int>(G.AllGames.Where(g => g.inDevelopment || g.isOnMarket).Select(g => g.myID));
                foreach (var id in s.Previews.Keys.Where(k => !alive.Contains(k) && !mine.Contains(k)).ToList()) s.Previews.Remove(id);
            }
            int month = G.Year * 12 + G.Month;
            if (s.LastCoverMonth == month) return;
            s.LastCoverMonth = month;
            Covers();
        }

        static void Covers()
        {
            var s = S;
            var cands = new List<KeyValuePair<gameScript, List<platformScript>>>();
            foreach (var g in G.AllGames)
            {
                if (!g || g.schublade || g.typ_bundle || g.typ_bundleAddon || g.typ_addon || g.typ_mmoaddon) continue;
                bool dev = g.inDevelopment && Fairs.IsAnnounced(g);
                bool fresh = g.isOnMarket && !g.inDevelopment && g.weeksOnMarket <= 4 && g.reviewTotal >= 80;
                if (!dev && !fresh) continue;
                cands.Add(new KeyValuePair<gameScript, List<platformScript>>(g, Plats(g)));
            }
            if (cands.Count == 0) return;
            foreach (var m in RealMagazines.All.Where(x => !x.Online && x.ActiveIn(G.Year)))
            {
                var pool = new List<KeyValuePair<gameScript, double>>();
                foreach (var kv in cands)
                {
                    var g = kv.Key;
                    if (!Covers(m, kv.Value)) continue;
                    if (s.Covers.Any(c => c.MagId == m.Id && c.GameId == g.myID)) continue;
                    double hype = 0; try { hype = g.GetHype(); } catch { }
                    double w = Math.Pow(hype + 5, 1.5) * (1 + g.gameSize * 0.3);
                    if (!g.inDevelopment) w *= 1 + (g.reviewTotal - 75) / 10.0;
                    if (s.Previews.TryGetValue(g.myID, out int ex) && ex == m.Id) w *= 5;
                    if (w > 0) pool.Add(new KeyValuePair<gameScript, double>(g, w));
                }
                if (pool.Count == 0) continue;
                double tot = pool.Sum(x => x.Value), r = G.Rand(0, tot);
                var pick = pool[pool.Count - 1].Key;
                foreach (var x in pool) { r -= x.Value; if (r <= 0) { pick = x.Key; break; } }
                bool mine = IsMine(pick);
                s.Covers.Add(new MagCover { Week = G.Now, MagId = m.Id, GameId = pick.myID, Title = pick.GetNameSimple(), Mine = mine });
                double h = mine ? 2 + m.Reach * 0.8 + pick.gameSize * 0.5 : 1 + m.Reach * 0.3;
                try { pick.AddHype((float)h); } catch { }
                if (mine) News.Add(Loc.T($"Titelstory: „{pick.GetNameSimple()}“ ziert das Cover der {m.Name} (+{h:0} Hype).", $"Cover story: \"{pick.GetNameSimple()}\" is on the cover of {m.Name} (+{h:0} hype)."), News.Own, G.PlayerId);
            }
            if (s.Covers.Count > 400) s.Covers.RemoveRange(0, s.Covers.Count - 400);
        }

        // ===================================================================== Texte
        public static string AvgName(int year) => year >= 2001 ? "Metascore" : year >= 1999 ? "GameRankings" : Loc.T("Pressespiegel", "Press average");

        public static string NativeText(Score sc)
        {
            var m = sc.Mag;
            string N(double v, string f) { string t = v.ToString(f, CultureInfo.InvariantCulture); return Loc.De ? t.Replace('.', ',') : t; }
            switch (m.Scale)
            {
                case 100: return N(sc.Native, "0") + " %";
                case 40: return N(sc.Native, "0") + "/40";
                default: return N(sc.Native, "0.##") + "/" + m.Scale;
            }
        }

        public static string Award(Score sc)
        {
            var m = sc.Mag; double n = sc.Norm;
            switch (m.Id)
            {
                case 13: return sc.Native >= 35 ? Loc.T("Platin", "Platinum") : sc.Native >= 32 ? "Gold" : sc.Native >= 30 ? Loc.T("Silber", "Silver") : null;
                case 10: return n >= 97 ? "Gold Medal" : n >= 90 ? "Sizzler" : null;
                case 9: return n >= 90 ? "Crash Smash" : null;
                case 11: return n >= 90 ? "Megagame" : null;
                case 23: return sc.Native >= 10 ? Loc.T("eine der seltenen 10/10", "one of the rare 10/10s") : null;
                case 24: case 28: case 29: return n >= 90 ? "Editor's Choice" : null;
                default: return null;
            }
        }

        public static string Verdict(double n)
        {
            if (n >= 95) return Loc.T("Meilenstein", "Masterpiece");
            if (n >= 90) return Loc.T("Herausragend", "Outstanding");
            if (n >= 80) return Loc.T("Sehr gut", "Very good");
            if (n >= 70) return Loc.T("Gut", "Good");
            if (n >= 60) return Loc.T("Ordentlich", "Decent");
            if (n >= 50) return Loc.T("Mittelmaß", "Mediocre");
            if (n >= 40) return Loc.T("Schwach", "Weak");
            return Loc.T("Totalausfall", "Disaster");
        }

        public static string ShortLine(Result r, int max = 3)
        {
            if (r == null || r.Scores.Count == 0) return "–";
            return string.Join(" · ", r.Scores.OrderByDescending(x => x.Mag.Reach).Take(max).Select(x => x.Mag.Name + " " + NativeText(x)));
        }
    }
}
