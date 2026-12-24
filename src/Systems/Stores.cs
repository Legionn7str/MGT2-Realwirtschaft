using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Digitale Stores (seit 1.5). PC: echte Storefronts mit Startjahr, Gebühr und Marktanteil (Steam 2003, Direct2Drive 2004,
    /// GamersGate 2006, GOG und Impulse 2008, Games for Windows Marketplace 2008–2013, Battle.net 2009 (Fremdspiele ab 2017),
    /// Origin 2011, Uplay 2012, Windows/Microsoft Store 2012, itch.io und Humble 2013, Epic Games Store 2018).
    /// Wer seine Spiele selbst veröffentlicht, zahlt dem Betreiber seinen Anteil; fehlt ein Store, gehen Käufer teilweise
    /// verloren. Konsolen- und Mobile-Stores behalten ebenfalls ihren Anteil. Exklusivdeals bringen eine Garantiesumme,
    /// die mit den Einnahmen im Store verrechnet wird. Dazu ein eigener Store mit frei wählbarer Gebühr.
    /// </summary>
    public static class Stores
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.Stores.Value && S != null && S.X != null && S.X.Ind != null;
        public const string Own = "own", Direct = "direct";

        public class Def
        {
            public string Key, Name, Owner, Note;
            public double From, To = 9999, Cut;
            public double ThirdPartyFrom;
            public double[] Y, Sh;
            public int MinReview;            // Kuratierung (0 = offen)
            public bool DrmFree, Indie;
            public Def(string key, string name, string owner, double from, double to, double cut, double[] y, double[] sh)
            { Key = key; Name = name; Owner = owner; From = from; To = to; Cut = cut; Y = y; Sh = sh; }
        }

        public static readonly Def[] Defs =
        {
            new Def("steam", "Steam", "Valve", 2003.7, 9999, 0.30, new[] { 2003.7, 2004.9, 2006, 2008, 2010, 2012, 2015, 2018.9, 2020, 2022, 2025 }, new[] { 0.08, 0.30, 0.45, 0.58, 0.66, 0.72, 0.76, 0.74, 0.70, 0.72, 0.74 })
                { Note = "Kuratiert bis 2012, Greenlight 2012–2017, danach Steam Direct (100 $ Gebühr). Ab Ende 2018 Staffel: 30 % bis 10 Mio. $, 25 % bis 50 Mio. $, darüber 20 %." },
            new Def("d2d", "Direct2Drive", "", 2004.3, 2011.6, 0.30, new[] { 2004.3, 2006, 2008, 2011.5 }, new[] { 0.05, 0.08, 0.05, 0.02 }),
            new Def("gamersgate", "GamersGate", "", 2006.5, 9999, 0.30, new[] { 2006.5, 2009, 2014, 2025 }, new[] { 0.01, 0.02, 0.01, 0.004 }),
            new Def("gog", "GOG", "CD Projekt Red", 2008.25, 9999, 0.30, new[] { 2008.25, 2010, 2013, 2016, 2020, 2025 }, new[] { 0.01, 0.025, 0.04, 0.045, 0.04, 0.03 }) { MinReview = 70, DrmFree = true, Note = "Kuratiert, ohne Kopierschutz." },
            new Def("impulse", "Impulse", "Stardock", 2008.5, 2011.3, 0.30, new[] { 2008.5, 2010, 2011.3 }, new[] { 0.01, 0.02, 0.015 }),
            new Def("gfwl", "Games for Windows Marketplace", "Microsoft", 2008.9, 2013.6, 0.30, new[] { 2008.9, 2011, 2013.6 }, new[] { 0.005, 0.01, 0.004 }),
            new Def("bnet", "Battle.net", "Blizzard Entertainment", 2009.0, 9999, 0.30, new double[] { 2009, 2014, 2020, 2025 }, new[] { 0.07, 0.08, 0.06, 0.05 }) { ThirdPartyFrom = 2017.75, Note = "Fremdspiele erst ab Ende 2017 und nur als Partner." },
            new Def("origin", "Origin / EA app", "Electronic Arts", 2011.45, 9999, 0.30, new[] { 2011.45, 2014, 2019, 2025 }, new[] { 0.05, 0.05, 0.03, 0.02 }) { MinReview = 60, Note = "Fremdspiele nur ausgewählt (EA Partners)." },
            new Def("uplay", "Uplay / Ubisoft Connect", "Ubisoft", 2012.0, 9999, 0.30, new double[] { 2012, 2016, 2025 }, new[] { 0.015, 0.02, 0.015 }) { MinReview = 60 },
            new Def("msstore", "Microsoft Store / Xbox App", "Microsoft", 2012.8, 9999, 0.30, new[] { 2012.8, 2016, 2019.5, 2021, 2025 }, new[] { 0.005, 0.015, 0.04, 0.06, 0.06 }) { Note = "Ab August 2021 nur noch 12 %." },
            new Def("itch", "itch.io", "", 2013.2, 9999, 0.10, new[] { 2013.2, 2018, 2025 }, new[] { 0.002, 0.004, 0.005 }) { Indie = true, Note = "Offener Indie-Store, Anteil frei wählbar (Standard 10 %)." },
            new Def("humble", "Humble Store", "", 2013.0, 9999, 0.25, new double[] { 2013, 2016, 2025 }, new[] { 0.015, 0.02, 0.012 }),
            new Def("epic", "Epic Games Store", "Epic Games", 2018.95, 9999, 0.12, new[] { 2018.95, 2019.5, 2021, 2023, 2025 }, new[] { 0.05, 0.11, 0.13, 0.12, 0.11 }) { Note = "12 % Gebühr, viele Exklusivdeals 2019–2021, Epic First Run (2021): 0 % für sechs Monate Exklusivität." },
        };

        public static Def DefOf(string key) => Defs.FirstOrDefault(d => d.Key == key);
        static double Interp(double x, double[] xs, double[] ys)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++) if (x <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
            return ys[ys.Length - 1];
        }

        public static StoreInfo Info(string key) => I.Stores.FirstOrDefault(s => s.Key == key);
        public static IEnumerable<StoreInfo> ActiveStores => On ? I.Stores.Where(s => s.Active) : Enumerable.Empty<StoreInfo>();
        public static string Name(string key) => key == Own ? (On && I.Own.Name.Length > 0 ? I.Own.Name : Loc.T("Eigener Store", "Own store")) : key == Direct ? Loc.T("Direktvertrieb & Key-Händler", "Direct sales & key resellers") : (DefOf(key)?.Name ?? key);

        /// <summary>Gebühr laut Store-Bedingungen zum aktuellen Datum.</summary>
        public static double BaseCut(string key)
        {
            if (key == Own) return 0;
            if (key == Direct) return 0.06;   // Zahlungsabwicklung, Webshop, Key-Händler-Marge im Mittel
            var d = DefOf(key); if (d == null) return 0.3;
            if (key == "msstore" && G.YearF >= 2021.6) return 0.12;
            return d.Cut;
        }

        /// <summary>Spieler-Gesamtzahl der digitalen PC-Kundschaft (Konten, nicht Menschen).</summary>
        public static double PcUsers(double y)
        {
            double[] x = { 2003, 2005, 2008, 2011, 2014, 2017, 2020, 2025 };
            double[] v = { 3e6, 12e6, 30e6, 55e6, 100e6, 140e6, 180e6, 230e6 };
            if (y >= 2025) return 230e6 * Math.Pow(1.02, y - 2025);
            return Interp(y, x, v);
        }

        static bool DigitalUnlocked { get { try { return G.M.unlock_.Get(59); } catch { return G.YearF >= 2003.1; } } }

        // ===================================================================== Marktanteile
        public static void UpdateStores()
        {
            if (!On) return;
            double y = G.YearF;
            foreach (var d in Defs)
            {
                var s = Info(d.Key);
                if (s == null) { s = new StoreInfo { Key = d.Key, Name = d.Name, Cut = d.Cut }; I.Stores.Add(s); }
                var owner = string.IsNullOrEmpty(d.Owner) ? null : Market.FindByName(d.Owner);
                if (d.Key == "steam" && I.ValveId >= 0) s.OwnerId = I.ValveId; else s.OwnerId = owner != null ? owner.Id : -1;
                bool run = y >= d.From && y < d.To;
                if (run && !s.Active)
                {
                    s.Active = true; s.OpenedWeek = G.Now;
                    if (S.Initialized && G.Now - S.CreatedWeek > 2)
                        News.Add(Loc.T($"Neuer PC-Store: {d.Name} startet ({G.Pct(BaseCut(d.Key), 0)} Gebühr).", $"New PC store: {d.Name} launches ({G.Pct(BaseCut(d.Key), 0)} fee)."), News.Market, s.OwnerId, true);
                    if (d.Key == "steam") OnSteamLaunch();
                }
                else if (!run && s.Active)
                {
                    s.Active = false; s.ClosedWeek = G.Now;
                    News.Add(Loc.T($"{d.Name} wird eingestellt. Spiele dort sind nicht mehr erhältlich.", $"{d.Name} shuts down. Games there are no longer available."), News.Market, s.OwnerId, true);
                }
                s.Cut = BaseCut(d.Key);
                s.Share = run ? Interp(y, d.Y, d.Sh) : 0;
                s.Users = s.Share * PcUsers(y) * 1.3;
                s.Budget = d.Key == "epic" ? (y < 2022 ? 400e6 : 150e6) * Econ.Cpi() : d.Key == "msstore" && y >= 2019.5 ? 80e6 * Econ.Cpi() : d.Key == "bnet" && y >= 2017.75 ? 30e6 * Econ.Cpi() : 0;
            }
            // Summe der Fremdstores begrenzen, Rest = Direktvertrieb; eigener Store verdrängt anteilig
            double sum = I.Stores.Where(s => s.Active).Sum(s => s.Share);
            double cap = 0.95;
            if (sum > cap) foreach (var s in I.Stores.Where(s => s.Active)) s.Share *= cap / sum;
            var o = I.Own;
            if (o.Active)
            {
                o.Share = OwnShareRaw();
                foreach (var s in I.Stores.Where(s => s.Active)) s.Share *= 1 - o.Share;
            }
            else o.Share = 0;
        }

        public static double DirectShare => Math.Max(0.03, 1 - ActiveStores.Sum(s => s.Share) - (I.Own.Active ? I.Own.Share : 0));

        public static double ShareOf(string key)
        {
            if (key == Own) return I.Own.Active ? I.Own.Share : 0;
            if (key == Direct) return DirectShare;
            var s = Info(key); return s != null && s.Active ? s.Share : 0;
        }

        // ===================================================================== Zugang
        public static bool CanList(string key, gameScript g, out string why)
        {
            why = null;
            if (key == Direct) return true;
            if (key == Own) { if (!I.Own.Active) { why = Loc.T("Kein eigener Store", "No own store"); return false; } return true; }
            var d = DefOf(key); var s = Info(key);
            if (d == null || s == null || !s.Active) { why = Loc.T("Store nicht aktiv", "Store not active"); return false; }
            double y = G.YearF;
            var gs = Get(g.myID, false);
            bool exclHere = gs != null && gs.Exclusive == key && ExclusiveNow(gs);
            if (exclHere) return true;
            if (d.ThirdPartyFrom > 0 && y < d.ThirdPartyFrom) { why = Loc.T($"Fremdspiele erst ab {(int)d.ThirdPartyFrom}", $"Third-party games only from {(int)d.ThirdPartyFrom}"); return false; }
            if (key == "bnet" && g.gameSize < 3) { why = Loc.T("Nur große Partnertitel (AAA)", "Only big partner titles (AAA)"); return false; }
            int rev = g.isOnMarket || !g.inDevelopment ? g.reviewTotal : -1;
            if (key == "steam")
            {
                if (y < 2012.6 && rev >= 0 && rev < 55 && g.gameSize < 2) { why = Loc.T("Valve kuratiert noch – Wertung unter 55 %", "Valve still curates – rating below 55%"); return false; }
                if (y >= 2012.6 && y < 2017.45 && rev >= 0 && rev < 50 && Fans() < 5000) { why = Loc.T("Greenlight: zu wenige Stimmen", "Greenlight: not enough votes"); return false; }
            }
            if (key == "epic" && y < 2023.2 && g.gameSize < 2 && (rev < 0 || rev < 75)) { why = Loc.T("Epic kuratiert noch (große oder sehr gute Spiele)", "Epic still curates (big or very good games)"); return false; }
            if (d.MinReview > 0 && rev >= 0 && rev < d.MinReview) { why = Loc.T($"Kuratiert: mindestens {d.MinReview} % Wertung", $"Curated: needs a {d.MinReview}% rating"); return false; }
            if ((key == "origin" || key == "uplay") && g.gameSize < 2) { why = Loc.T("Nur ausgewählte größere Titel", "Only selected bigger titles"); return false; }
            return true;
        }

        static double Fans() { try { return G.Genres.GetAmountFans(); } catch { return 0; } }

        public static IEnumerable<string> AllKeys()
        {
            yield return Direct;
            foreach (var s in ActiveStores) yield return s.Key;
            if (I.Own.Active) yield return Own;
        }

        public static GameStore Get(int gameId, bool create = true)
        {
            if (!On) return null;
            if (I.Games.TryGetValue(gameId, out var gs)) return gs;
            if (!create) return null;
            gs = new GameStore { GameId = gameId };
            I.Games[gameId] = gs;
            return gs;
        }

        /// <summary>Aktuelle PC-Stores eines Spiels (inkl. Direktvertrieb).</summary>
        public static List<string> ListedKeys(gameScript g)
        {
            var gs = Get(g.myID);
            var res = new List<string>();
            if (ExclusiveNow(gs)) { res.Add(gs.Exclusive); return res; }
            if (LegacyEpicExclusive(g)) { res.Add("epic"); return res; }
            foreach (var k in AllKeys())
            {
                if (!CanList(k, g, out _)) continue;
                if (gs.Auto || k == Direct || gs.Listed.Contains(k)) res.Add(k);
            }
            return res;
        }

        /// <summary>Exklusivität läuft (oder beginnt mit dem Release).</summary>
        public static bool ExclusiveNow(GameStore gs) => gs != null && gs.Exclusive.Length > 0 && (gs.ExclusiveUntil < 0 || gs.ExclusiveUntil >= G.Now);

        static bool LegacyEpicExclusive(gameScript g)
        {
            try { return PlatformDeals.Has(g.myID, 2) && Info("epic") != null && Info("epic").Active; } catch { return false; }
        }

        /// <summary>Anteil der PC-Digitalkäufer, die das Spiel bei dieser Store-Auswahl erreicht (1 = überall).</summary>
        public static double Reach(List<string> keys)
        {
            double sum = 0;
            foreach (var k in keys) sum += ShareOf(k);
            sum = Math.Min(1, sum);
            // Wer seinen Store nicht findet, kauft teilweise woanders (Konto anlegen, Launcher installieren)
            double spill = keys.Any(k => k == "steam") ? 0.6 : 0.5;
            return Math.Min(1, sum + (1 - sum) * spill);
        }

        static bool OnPc(gameScript g)
        {
            if (g.gamePlatformScript == null) return false;
            foreach (var p in g.gamePlatformScript) if (p && p.typ == 0) return true;
            return false;
        }

        /// <summary>Anteil der Verkäufe auf den Plattformtypen (nach installierter Basis).</summary>
        public static void PlatformSplit(gameScript g, out double pc, out double console, out double mobile, out int consoleOwner)
        {
            pc = console = mobile = 0; consoleOwner = -1;
            if (g.gamePlatformScript == null) { pc = 1; return; }
            double tot = 0, wPc = 0, wCon = 0, wMob = 0; double best = -1;
            foreach (var p in g.gamePlatformScript)
            {
                if (!p) continue;
                double w = Math.Max(1000, p.units);
                tot += w;
                if (p.typ == 0) wPc += w;
                else if (p.typ == 1 || p.typ == 2) { wCon += w; if (w > best && p.ownerID != G.PlayerId && !G.IsMySub(G.Pub(p.ownerID))) { best = w; consoleOwner = p.ownerID; } }
                else if (p.typ == 3) wMob += w;
            }
            if (tot <= 0) { pc = 1; return; }
            pc = wPc / tot; console = wCon / tot; mobile = wMob / tot;
        }

        static double NpcConsoleShare(gameScript g)
        {
            if (g.gamePlatformScript == null) return 0;
            double tot = 0, npc = 0;
            foreach (var p in g.gamePlatformScript)
            {
                if (!p) continue;
                double w = Math.Max(1000, p.units);
                tot += w;
                if ((p.typ == 1 || p.typ == 2) && p.ownerID != G.PlayerId && !G.IsMySub(G.Pub(p.ownerID))) npc += w;
            }
            return tot > 0 ? npc / tot : 0;
        }

        static double DigitalShareOf(gameScript g)
        {
            if (g.gameTyp == 2) return 1;
            if (!g.retailVersion) return 1;
            if (!g.digitalVersion) return 0;
            try { return G.Games.GetDigitalSells(); } catch { return 0.3; }
        }

        // ===================================================================== Nachfrage
        /// <summary>Für den Nachfrage-Aufbau: fehlende Stores kosten PC-Digitalkäufer.</summary>
        public static void ContributeDemand()
        {
            if (!On || !DigitalUnlocked) return;
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || g.publisherID != G.PlayerId || g.arcade) continue;
                if (!OnPc(g) || LegacyEpicExclusive(g)) continue;
                double dig = DigitalShareOf(g);
                if (dig <= 0) continue;
                PlatformSplit(g, out double pc, out _, out _, out _);
                double reach = Reach(ListedKeys(g));
                double f = 1 - pc * dig * (1 - reach);
                if (f < 0.995) Macro.Mul(g.myID, Math.Max(0.3, f), Loc.T("Store-Auswahl", "Store selection"));
            }
        }

        // ===================================================================== Verkäufe (aus dem Hook in SellGame)
        public static void OnSold(gameScript g, long onlineBefore, long inAppBefore)
        {
            if (!On || !g || g.publisherID != G.PlayerId || g.arcade) return;
            long dOnline = Math.Max(0, g.sellsTotalOnline - onlineBefore);
            long dInApp = Math.Max(0, g.umsatzInApp - inAppBefore);
            double price = 0; try { price = g.verkaufspreis != null && g.verkaufspreis.Length > 3 ? g.verkaufspreis[3] : 0; } catch { }
            double rev = (g.gameTyp != 2 ? dOnline * price : 0) + dInApp;
            var gs = Get(g.myID);
            gs.LastWeekRevenue = 0; gs.LastWeekCut = 0;
            if (rev <= 0) return;
            PlatformSplit(g, out double pc, out double con, out double mob, out int conOwner);
            double totalCut = 0;
            // ---- PC
            double pcRev = rev * pc;
            if (pcRev > 0 && DigitalUnlocked)
            {
                var keys = ListedKeys(g);
                double wsum = keys.Sum(k => ShareOf(k));
                if (wsum <= 0) { keys = new List<string> { Direct }; wsum = 1; }
                foreach (var k in keys)
                {
                    double part = pcRev * ShareOf(k) / wsum;
                    if (part <= 0) continue;
                    double cut = CutFor(k, gs, part);
                    Add(gs.Revenue, k, part);
                    if (k == Own) { OwnStoreSale(g, part, dOnline * pc * ShareOf(k) / wsum); continue; }
                    if (cut > 0)
                    {
                        G.Pay(cut, Book.Fees, k == Direct ? "store.direct" : "store.cut");
                        Add(gs.CutPaid, k, cut);
                        Fee(k, cut);
                        totalCut += cut;
                        var si = Info(k); if (si != null && si.OwnerId >= 0) Market.AddRev(si.OwnerId, cut);
                    }
                    // Exklusiv-Garantie wird mit dem Erlös im Store verrechnet
                    if (gs.Exclusive == k && gs.Guarantee > gs.Recouped + 0.5)
                    {
                        double net = part - cut;
                        double rec = Math.Min(net, gs.Guarantee - gs.Recouped);
                        if (rec > 0)
                        {
                            G.Pay(rec, Book.Fees, "store.recoup");
                            gs.Recouped += rec; totalCut += rec;
                            if (gs.Recouped >= gs.Guarantee - 1) News.Add(Loc.T($"„{g.GetNameSimple()}“ hat die Garantie von {Name(k)} eingespielt – ab jetzt fließen die Erlöse.", $"\"{g.GetNameSimple()}\" has earned out the {Name(k)} guarantee – revenue flows from now on."), News.Own, G.PlayerId, true);
                        }
                    }
                }
            }
            // ---- Konsolen-Stores (PlayStation Store, Xbox Store, eShop …)
            if (con > 0 && Cfg.ConsoleStoreFees.Value)
            {
                // Nur der Anteil auf fremden Konsolen – auf der eigenen Konsole behältst du alles.
                double c = rev * NpcConsoleShare(g) * 0.30;
                if (conOwner >= 0 && conOwner != G.PlayerId && !G.IsMySub(G.Pub(conOwner)) && c > 0)
                {
                    G.Pay(c, Book.Fees, "store.console");
                    gs.ConsoleCut += c; Fee("console", c); totalCut += c;
                    Market.AddRev(conOwner, c);
                }
            }
            // ---- Mobile (App Store, Google Play): 30 %, ab 2021 15 % unter 1 Mio. $ im Jahr
            if (mob > 0 && Cfg.ConsoleStoreFees.Value)
            {
                double rate = G.YearF >= 2021 && FeeOf(I.FeesYear, "mobile") / 0.15 < 1e6 * Econ.Cpi() ? 0.15 : 0.30;
                double c = rev * mob * rate;
                if (c > 0) { G.Pay(c, Book.Fees, "store.mobile"); gs.MobileCut += c; Fee("mobile", c); totalCut += c; }
            }
            gs.LastWeekRevenue = rev; gs.LastWeekCut = totalCut;
            gs.Unclaimed += totalCut;
        }

        /// <summary>Gebühr für einen Umsatzanteil (Steam-Staffel ab Ende 2018, Epic First Run, Exklusivkonditionen).</summary>
        static double CutFor(string key, GameStore gs, double part)
        {
            double rate = BaseCut(key);
            if (gs.Exclusive == key && ExclusiveNow(gs)) rate = Math.Max(0, rate - gs.CutReduction);
            if (key == "steam" && G.YearF >= 2018.9)
            {
                double before = gs.Revenue.TryGetValue("steam", out var b) ? b : 0;
                double t1 = 10e6 * Econ.Cpi() / Econ.Cpi(2019), t2 = 50e6 * Econ.Cpi() / Econ.Cpi(2019);
                double cut = 0, x = before, left = part;
                while (left > 0.01)
                {
                    double r = x < t1 ? 0.30 : x < t2 ? 0.25 : 0.20;
                    double lim = x < t1 ? t1 : x < t2 ? t2 : double.MaxValue;
                    double chunk = Math.Min(left, lim - x);
                    cut += chunk * r; x += chunk; left -= chunk;
                }
                return cut;
            }
            return part * rate;
        }

        static void Add(Dictionary<string, double> d, string k, double v) => d[k] = (d.TryGetValue(k, out var o) ? o : 0) + v;
        static void Fee(string k, double v) { Add(I.FeesYear, k, v); Add(I.FeesTotal, k, v); }
        public static double FeeOf(Dictionary<string, double> d, string k) => d != null && d.TryGetValue(k, out var v) ? v : 0;

        /// <summary>Für Publishing-Verträge: Gebühren seit dem letzten Abruf (Vertragsanteil wird vom Erlös nach Gebühren berechnet).</summary>
        public static double TakeUnclaimed(int gameId)
        {
            if (!On || !I.Games.TryGetValue(gameId, out var gs)) return 0;
            double v = gs.Unclaimed; gs.Unclaimed = 0; return v;
        }

        // ===================================================================== Exklusivdeals für eigene Spiele
        public static void RegisterHandlers() { Decisions.Register("store_excl", OnExclusiveOffer); Decisions.Register("store_npcexcl", (d, o) => { }); }

        static double ExpectedPcDigital(gameScript g)
        {
            double exp = 0; try { exp = ProjectFinance.ExpectedRevenue(g); } catch { }
            PlatformSplit(g, out double pc, out _, out _, out _);
            double dig = DigitalShareOf(g);
            if (g.retailVersion && g.digitalVersion) dig = Math.Max(dig, 0.2);
            return exp * pc * dig;
        }

        /// <summary>Monatlich: Store-Betreiber bieten für eigene PC-Spiele in Entwicklung Exklusivität gegen Garantie.</summary>
        static void OfferExclusives()
        {
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.developerID != G.PlayerId || g.gameSize < 1 || !OnPc(g)) continue;
                var gs = Get(g.myID);
                if (gs.Exclusive.Length > 0) continue;
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                if (prog < 35) continue;
                if (I.StoreOfferWeek.TryGetValue(g.myID, out int w) && G.Now - w < 20) continue;
                double y = G.YearF;
                var cands = new List<KeyValuePair<string, double>>();
                if (Info("epic")?.Active == true) cands.Add(new KeyValuePair<string, double>("epic", y < 2022 ? 0.35 : y < 2024 ? 0.15 : 0.08));
                if (Info("msstore")?.Active == true && y >= 2019.5) cands.Add(new KeyValuePair<string, double>("msstore", 0.05));
                if (Info("bnet")?.Active == true && y >= 2017.75 && g.gameSize >= 3) cands.Add(new KeyValuePair<string, double>("bnet", 0.06));
                if (Info("origin")?.Active == true && y < 2014 && g.gameSize >= 3) cands.Add(new KeyValuePair<string, double>("origin", 0.04));
                if (cands.Count == 0) continue;
                double hypeBoost = 1 + g.hype / 100.0;
                var pick = cands.FirstOrDefault(c => G.Chance(c.Value * hypeBoost * (g.gameSize >= 3 ? 1.4 : 1)));
                if (pick.Key == null) continue;
                I.StoreOfferWeek[g.myID] = G.Now;
                string key = pick.Key;
                double exp = ExpectedPcDigital(g);
                double share = ShareOf(key);
                // Garantie: entgangener Umsatz plus Aufschlag – Epic zahlte 2019–2021 sehr großzügig
                double gen = key == "epic" ? (y < 2022 ? G.Rand(0.7, 1.1) : G.Rand(0.45, 0.7)) : G.Rand(0.4, 0.7);
                double guarantee = Math.Max(50000 * Econ.Cpi(), exp * gen) * (1 + Departments.ContractBonus());
                int months = key == "epic" ? (G.Chance(0.6) ? 12 : 6) : 12;
                double cutRed = key == "epic" && y >= 2021.6 && y < 2023 && months == 6 ? 0.12 : 0;
                double reachEx = Reach(new List<string> { key });
                string partner = Name(key);
                var d = Decisions.Push("store_excl", Loc.T($"Exklusivangebot: {partner}", $"Exclusivity offer: {partner}"),
                    Loc.T($"{partner} möchte „{g.GetNameSimple()}“ auf dem PC für <b>{months} Monate</b> exklusiv und garantiert dafür <b>{G.MoneyShort(guarantee)}</b>.\n\n" +
                          $"Die Garantie bekommst du sofort. Danach werden deine Erlöse in {partner} damit verrechnet, bis sie eingespielt ist.\n" +
                          $"Ohne die anderen Stores erreichst du nur etwa {G.Pct(reachEx, 0)} der PC-Digitalkäufer. Viele PC-Spieler sind verärgert (Ansehen −2).\n" +
                          (cutRed > 0 ? "Epic First Run: in dieser Zeit 0 % Gebühr.\n" : "") +
                          $"Erscheint das Spiel bei einem fremden Publisher, platzt der Deal und die Garantie muss zurück.\n\nErwarteter PC-Digitalumsatz: {G.MoneyShort(exp)}.",
                          $"{partner} wants \"{g.GetNameSimple()}\" exclusive on PC for <b>{months} months</b> and guarantees <b>{G.MoneyShort(guarantee)}</b>.\n\n" +
                          $"You get the guarantee immediately. Afterwards your revenue on {partner} is offset against it until it is earned out.\n" +
                          $"Without the other stores you only reach about {G.Pct(reachEx, 0)} of PC digital buyers. Many PC players are annoyed (reputation −2).\n" +
                          (cutRed > 0 ? "Epic First Run: 0% fee during that time.\n" : "") +
                          $"If the game is released by an outside publisher, the deal is void and the guarantee must be repaid.\n\nExpected PC digital revenue: {G.MoneyShort(exp)}."),
                    Loc.T("Annehmen", "Accept"), Loc.T("Ablehnen", "Decline"));
                if (d == null) return;
                d.A = g.myID; d.B = months; d.C = Array.FindIndex(Defs, x => x.Key == key); d.X = guarantee; d.Y = cutRed; d.ExpireWeek = G.Now + 4;
                return;
            }
        }

        static void OnExclusiveOffer(Decision d, int opt)
        {
            if (opt != 0) return;
            var g = G.Game(d.A); if (!g || d.C < 0 || d.C >= Defs.Length) return;
            var gs = Get(g.myID);
            if (gs.Exclusive.Length > 0) return;
            string key = Defs[d.C].Key;
            gs.Exclusive = key;
            gs.ExclusiveUntil = -1;                // beginnt mit dem Release
            gs.Guarantee = d.X; gs.Recouped = 0; gs.CutReduction = d.Y;
            gs.Listed.Clear(); gs.Auto = false;
            gs.ExclusiveMonths = d.B;
            G.Earn(d.X, Book.DealIncome, "store.guarantee");
            Reputation.Change(-2, Loc.T("PC-Store-Exklusivität", "PC store exclusivity"));
            News.Add(Loc.T($"„{g.GetNameSimple()}“ erscheint auf dem PC zuerst exklusiv bei {Name(key)} – Garantie {G.MoneyShort(d.X)}.", $"\"{g.GetNameSimple()}\" launches on PC exclusively on {Name(key)} – guarantee {G.MoneyShort(d.X)}."), News.Own, G.PlayerId, true);
        }

        static void WeeklyExclusives()
        {
            foreach (var gs in I.Games.Values)
            {
                if (gs.Exclusive.Length == 0) continue;
                var g = G.Game(gs.GameId);
                if (!g) { gs.Exclusive = ""; continue; }
                if (gs.ExclusiveUntil < 0)
                {
                    if (g.inDevelopment) continue;
                    if (g.publisherID != G.PlayerId)
                    {
                        // Fremder Publisher: Deal geplatzt
                        double back = Math.Max(0, gs.Guarantee - gs.Recouped);
                        if (back > 0) G.Pay(back, Book.Legal, "store.breach");
                        News.Add(Loc.T($"„{g.GetNameSimple()}“ erscheint bei einem anderen Publisher – {Name(gs.Exclusive)} fordert {G.MoneyShort(back)} Garantie zurück.", $"\"{g.GetNameSimple()}\" is released by another publisher – {Name(gs.Exclusive)} claws back {G.MoneyShort(back)} guarantee."), News.Own, G.PlayerId, true);
                        gs.Exclusive = ""; gs.Guarantee = 0; gs.Auto = true;
                        continue;
                    }
                    gs.ExclusiveUntil = G.Now + Math.Max(1, gs.ExclusiveMonths) * 4;
                    continue;
                }
                if (gs.ExclusiveUntil < G.Now && gs.ExclusiveUntil >= 0 && !gs.Auto)
                {
                    gs.Auto = true; gs.CutReduction = 0;
                    News.Add(Loc.T($"Die Exklusivität von „{g.GetNameSimple()}“ bei {Name(gs.Exclusive)} ist ausgelaufen – das Spiel erscheint jetzt in allen Stores.", $"\"{g.GetNameSimple()}\"'s exclusivity on {Name(gs.Exclusive)} has ended – it now releases on all stores."), News.Own, G.PlayerId, true);
                }
            }
        }

        // ===================================================================== Eigener Store
        public static readonly string[] FeatureNames = { "Client & Bibliothek", "Profile & Erfolge", "Cloud-Speicher", "Community & Workshop", "Sale-Aktionen", "Regionalpreise & Zahlarten", "Rückerstattungen", "Streaming & Remote Play" };
        public static readonly string[] FeatureNamesEn = { "Client & library", "Profiles & achievements", "Cloud saves", "Community & workshop", "Sale events", "Regional pricing & payments", "Refunds", "Streaming & remote play" };
        public static readonly double[] FeatureFrom = { 2003, 2007, 2008, 2011, 2005, 2008, 2015, 2014 };
        public static string FeatureName(int i) => Loc.De ? FeatureNames[i] : FeatureNamesEn[i];

        public static bool OwnStoreAvailable(out string why)
        {
            why = Loc.T("Digitalvertrieb ist noch nicht freigeschaltet (2003).", "Digital distribution isn't unlocked yet (2003).");
            return DigitalUnlocked;
        }

        public static double SetupCost() => G.Lerp(2e6, 8e6, (G.YearF - 2003) / 22.0) * (G.YearF > 2025 ? Econ.Cpi() / Econ.Cpi(2025) : 1);
        public static double FeatureCost(int i, int level) => (300000 + 250000 * level) * (i == 0 ? 1.5 : 1) * Econ.Cpi() / Econ.Cpi(2010);
        public static double TeamCostMonthly() => I.Own.Features.Sum() * 4 * 9000 * Econ.Cpi() / Econ.Cpi(2015);
        public static double Quality() { var f = I.Own.Features; double q = 0; for (int i = 0; i < f.Length; i++) q += Math.Min(3, f[i]) * (i == 0 ? 2 : 1); return G.Clamp(q / 27.0 * 100, 0, 100); }

        public static string LaunchOwn(string name)
        {
            if (!On) return Loc.T("Stores sind deaktiviert.", "Stores are disabled.");
            var o = I.Own;
            if (o.Active || o.DevWeeksLeft >= 0) return Loc.T("Der Store läuft bereits.", "The store is already running.");
            if (!OwnStoreAvailable(out string why)) return why;
            double c = SetupCost();
            if (!G.CanSpend(c)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(c)}).", $"Not enough money ({G.MoneyShort(c)}).");
            G.Pay(c, Book.MiscExpense, "store.setup");
            o.SetupTotal += c; o.CostYear += c; o.CostTotal += c;
            o.Name = string.IsNullOrEmpty(name) ? G.CompanyName + " Store" : name.Trim();
            o.DevWeeksLeft = 26;
            o.Features = new int[8]; o.Features[0] = 1;
            News.Add(Loc.T($"Du entwickelst einen eigenen PC-Store: „{o.Name}“ (Start in etwa einem halben Jahr).", $"You are building your own PC store: \"{o.Name}\" (launch in about half a year)."), News.Own, G.PlayerId, true);
            return null;
        }

        public static string Upgrade(int i)
        {
            var o = I.Own;
            if (!o.Active && o.DevWeeksLeft < 0) return Loc.T("Kein eigener Store.", "No own store.");
            if (i < 0 || i >= o.Features.Length) return "?";
            if (o.Features[i] >= 3) return Loc.T("Höchste Stufe erreicht.", "Maximum level reached.");
            if (G.YearF < FeatureFrom[i]) return Loc.T($"Technisch erst ab {(int)FeatureFrom[i]} sinnvoll.", $"Only feasible from {(int)FeatureFrom[i]}.");
            double c = FeatureCost(i, o.Features[i]);
            if (!G.CanSpend(c)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(c)}).", $"Not enough money ({G.MoneyShort(c)}).");
            G.Pay(c, Book.MiscExpense, "store.dev");
            o.CostYear += c; o.CostTotal += c; o.CostMonth += c;
            o.Features[i]++;
            return null;
        }

        public static void SetCut(double cut) { I.Own.Cut = G.Clamp(cut, 0, 0.5); }

        // ---- Geschäftsbedingungen des eigenen Stores
        public static readonly int[] ListingFees = { 0, 100, 1000, 5000 };
        public static double ListingFeeAmount(int i) => ListingFees[G.Clamp(i, 0, ListingFees.Length - 1)];

        /// <summary>Durchschnittliche Gebühr nach Staffel und Startbonus.</summary>
        public static double EffectiveCut()
        {
            var o = I.Own;
            double c = o.Cut;
            if (o.FirstRun) c *= 0.85;                    // etwa 15 % des Umsatzes sind neue Spiele im Startbonus
            if (o.Tiered) c = Math.Max(0, c - 0.035);     // große Spiele zahlen weniger
            return c;
        }

        public static string SetPaidMods(bool on)
        {
            var o = I.Own;
            if (on && o.Features[3] <= 0) return Loc.T("Dafür braucht der Store die Funktion „Community & Workshop“.", "The store needs the \"Community & workshop\" feature for that.");
            if (on && !o.PaidMods && !Outsource.O.EventsShown.Contains("paidmods"))
            {
                Outsource.O.EventsShown.Add("paidmods");
                if (G.Chance(0.5))
                {
                    News.Add(Loc.T($"Shitstorm: Spieler werfen „{o.Name}“ vor, mit Mods Geld machen zu wollen.", $"Backlash: players accuse \"{o.Name}\" of cashing in on mods."), News.Own, G.PlayerId, true);
                    Reputation.Change(-2, Loc.T("Kostenpflichtige Mods", "Paid mods"));
                    o.Users *= 0.97;
                }
            }
            o.PaidMods = on;
            return null;
        }

        public static int FreeGameFreq() { var o = I.Own; return o.FreeGameFreq < 0 ? (o.FreeGames ? 3 : 0) : o.FreeGameFreq; }

        public static double RefundRate() { var o = I.Own; return o.Refunds == 2 && o.Features[6] > 0 ? 0.03 : o.Refunds == 1 ? 0.008 : 0; }

        static bool SaleWeek()
        {
            var o = I.Own;
            switch (o.SaleFreq)
            {
                case 1: return (G.Month == 6 && G.Week >= 3) || (G.Month == 12 && G.Week >= 3);   // Sommer- und Winter-Sale
                case 2: return G.Month % 3 == 0 && G.Week >= 3;                                    // vierteljährlich
                case 3: return G.Week == 2 || (G.Month % 3 == 0 && G.Week >= 3);                   // Flash-Sales und Saisonaktionen
                default: return false;
            }
        }

        /// <summary>Umsatzfaktor der Sales: viel mehr Stück zum niedrigeren Preis, dazwischen warten manche Kunden.</summary>
        public static double SaleFactor()
        {
            var o = I.Own;
            if (o.Features[4] <= 0 || o.SaleFreq <= 0) return 1;
            double d = G.Clamp(o.SaleDepth / 100.0, 0.05, 0.9);
            if (SaleWeek()) return (1 + 3 * d * (0.8 + 0.1 * o.Features[4])) * (1 - d);
            return 1 - 0.015 * o.SaleFreq - (d > 0.5 ? 0.03 : 0);
        }

        public static double CurationCostMonthly() { var o = I.Own; return (o.Curation == 2 ? 45000 : o.Curation == 1 ? 15000 : 8000) * Econ.Cpi() / Econ.Cpi(2015); }

        /// <summary>Wirkung der Geschäftsbedingungen je Monat: Katalog-Ziel, Ruf bei Entwicklern, Abwanderung und Wachstum der Kunden.</summary>
        public static void Policy(out double catAdd, out double repAdd, out double churnAdd, out double growthAdd)
        {
            var o = I.Own;
            catAdd = 0; repAdd = 0; churnAdd = 0; growthAdd = 0;
            if (o.Tiered) { catAdd += 0.05; repAdd += 0.3; }
            if (o.FirstRun) { catAdd += 0.06; repAdd += 0.5; }
            if (o.Curation == 0) { catAdd += 0.08; repAdd -= 0.1; churnAdd += 0.002; }
            else if (o.Curation == 2) { catAdd -= 0.10; repAdd += 0.2; churnAdd -= 0.0015; growthAdd += 0.001; }
            catAdd += o.ListingFee == 0 ? 0.02 : o.ListingFee == 2 ? -0.02 : o.ListingFee == 3 ? -0.06 : 0;
            if (o.ListingFee == 3) repAdd -= 0.2;
            if (o.ListingFee == 0) churnAdd += 0.0005;     // Flut an Billigspielen
            if (o.RegionalPricing && o.Features[5] > 0) growthAdd += 0.004;
            if (o.Features[4] > 0 && o.SaleFreq > 0) growthAdd += 0.0012 * o.SaleFreq * (o.SaleDepth / 33.0);
            churnAdd += o.Refunds == 0 ? 0.003 : o.Refunds == 1 ? 0.001 : (o.Features[6] > 0 ? -0.002 : 0.001);
            growthAdd += o.Affiliate * 0.08;
            if (o.DrmFree) { catAdd -= 0.03; churnAdd -= 0.001; growthAdd += 0.0008; }
            if (o.PaidPlacement) { repAdd -= 0.3; churnAdd += 0.001; }
            if (o.PaidMods && o.Features[3] > 0) { churnAdd += 0.002; repAdd += 0.1; }
        }

        public static string CloseOwn()
        {
            var o = I.Own;
            if (!o.Active) return Loc.T("Kein aktiver Store.", "No active store.");
            o.Active = false; o.DevWeeksLeft = -1; o.Users = 0; o.Share = 0; o.CatalogShare = 0; o.Exclusives.Clear();
            foreach (var gs in I.Games.Values) gs.Listed.Remove(Own);
            News.Add(Loc.T($"„{o.Name}“ wird eingestellt. Die Kunden behalten ihre Spiele, neue Käufe sind nicht mehr möglich.", $"\"{o.Name}\" shuts down. Customers keep their games, no new purchases possible."), News.Own, G.PlayerId, true);
            Reputation.Change(-2, Loc.T("Store eingestellt", "Store shut down"));
            return null;
        }

        /// <summary>Marktanteil des eigenen Stores (vor Verdrängung der anderen).</summary>
        static double OwnShareRaw()
        {
            var o = I.Own;
            double q = Quality();
            double reachUsers = o.Users / Math.Max(1, PcUsers(G.YearF));
            return G.Clamp(reachUsers * (0.35 + 0.65 * o.CatalogShare) * (0.55 + q / 220.0), 0, 0.6);
        }

        static void OwnStoreSale(gameScript g, double part, double units)
        {
            var o = I.Own;
            o.GmvMonth += part; o.GmvYear += part; o.GmvTotal += part;
            // Käufer eigener Spiele legen Konten an
            double free = Math.Max(0, 1 - o.Users / Math.Max(1, PcUsers(G.YearF)));
            o.Users += units * 0.6 * free;
        }

        /// <summary>Wöchentlich: Provisionen aus Fremdspielen, Nutzerwachstum durch Exklusivtitel und Gratisspiele.</summary>
        static void WeeklyOwn()
        {
            var o = I.Own;
            if (o.DevWeeksLeft >= 0)
            {
                o.DevWeeksLeft--;
                if (o.DevWeeksLeft < 0)
                {
                    o.Active = true; o.LaunchWeek = G.Now;
                    o.Users = Math.Max(20000, Fans() * 0.3);
                    o.CatalogShare = 0.02;
                    News.Add(Loc.T($"„{o.Name}“ ist online! Start mit {G.Num(o.Users)} Konten.", $"\"{o.Name}\" is online! Launch with {G.Num(o.Users)} accounts."), News.Own, G.PlayerId, true);
                    G.Sound(40);
                }
                return;
            }
            if (!o.Active) return;
            bool down = o.OutageUntil >= G.Now;
            // Fremdspiele: Umsatz der NPC-PC-Spiele dieser Woche
            double npcGmv = 0, exGmv = 0;
            int newReleases = 0;
            foreach (var g in G.AllGames)
            {
                if (!g.isOnMarket || g.publisherID == G.PlayerId) continue;
                if (!OnPc(g)) continue;
                if (g.weeksOnMarket == 1) newReleases++;
                if (g.sellsPerWeek == null || g.sellsPerWeek.Length == 0) continue;
                double units = Math.Max(0, g.sellsPerWeek[0]);
                if (units <= 0) continue;
                double dig = g.sellsPerWeekOnline != null && g.sellsPerWeekOnline.Length > 0 ? G.Clamp(g.sellsPerWeekOnline[0] / 100.0, 0, 1) : 0.3;
                PlatformSplit(g, out double pc, out _, out _, out _);
                double price = Econ.RetailPrice(G.YearF) * 0.85;
                double gmv = units * dig * pc * price;
                if (o.Exclusives.Contains(g.myID)) { exGmv += gmv; o.Users += units * dig * pc * 0.7 * Math.Max(0, 1 - o.Users / Math.Max(1, PcUsers(G.YearF))); }
                else npcGmv += gmv;
            }
            double thirdParty = npcGmv * o.Share * o.CatalogShare + exGmv * 0.9;
            if (down) thirdParty *= 0.3;
            thirdParty *= SaleFactor();
            if (o.RegionalPricing && o.Features[5] > 0) thirdParty *= 0.97;   // günstigere Preise in Schwellenländern
            double refunded = thirdParty * RefundRate();
            thirdParty -= refunded;
            o.RefundYear += refunded;
            double comm = thirdParty * EffectiveCut();
            o.GmvMonth += thirdParty; o.GmvYear += thirdParty; o.GmvTotal += thirdParty;
            if (comm > 0)
            {
                G.Earn(comm, Book.StoreIncome, "store.commission");
                o.CommissionMonth += comm; o.CommissionYear += comm; o.CommissionTotal += comm;
            }
            // Nebeneinnahmen und -kosten der Geschäftsbedingungen
            double extra = 0, extraCost = 0;
            if (o.ListingFee > 0 && newReleases > 0)
            {
                double fee = newReleases * o.CatalogShare * ListingFeeAmount(o.ListingFee);
                if (fee > 0) { G.Earn(fee, Book.StoreIncome, "store.listing"); extra += fee; }
            }
            if (o.PaidPlacement && thirdParty > 0) { double ads = thirdParty * 0.02; G.Earn(ads, Book.StoreIncome, "store.ads"); extra += ads; }
            if (o.PaidMods && o.Features[3] > 0 && thirdParty > 0) { double mods = thirdParty * 0.004 * o.Features[3]; G.Earn(mods, Book.StoreIncome, "store.mods"); extra += mods; }
            if (o.Affiliate > 0 && thirdParty > 0) { double aff = thirdParty * o.Affiliate; G.PayGame(aff, 12, "store.affiliate"); extraCost += aff; }
            o.CommissionMonth += extra; o.CommissionYear += extra; o.CommissionTotal += extra; o.ExtraIncomeYear += extra;
            o.CostMonth += extraCost; o.CostYear += extraCost; o.CostTotal += extraCost; o.ExtraCostYear += extraCost;
            // Gratisspiele (ab 2015): kosten Lizenzgebühren, bringen Konten
            int freq = FreeGameFreq();
            bool due = freq == 3 || (freq == 2 && G.Now % 2 == 0) || (freq == 1 && G.Week == 1);
            if (due && G.YearF >= 2015)
            {
                double tierCost = o.FreeGameTier == 0 ? 0.4 : o.FreeGameTier == 2 ? 3.0 : 1.0;
                double tierUsers = o.FreeGameTier == 0 ? 0.5 : o.FreeGameTier == 2 ? 2.4 : 1.0;
                double lic = G.Lerp(80000, 400000, G.Clamp((o.Users / 1e6) / 50.0, 0, 1)) * tierCost * Econ.Cpi() / Econ.Cpi(2019);
                if (G.CanSpend(lic, true))
                {
                    G.Pay(lic, Book.PartnerShare, "store.freegames");
                    o.CostMonth += lic; o.CostYear += lic; o.CostTotal += lic;
                    o.Users += PcUsers(G.YearF) * 0.0015 * tierUsers * Math.Max(0, 1 - o.Users / Math.Max(1, PcUsers(G.YearF)));
                    o.LastFreeGameWeek = G.Now;
                }
            }
            // Ausfall
            if (!down && G.Chance(0.004 * (1.6 - Quality() / 100.0)) && o.Users > 1e5)
            {
                o.OutageUntil = G.Now + 1;
                o.Users *= 0.99;
                News.Add(Loc.T($"Server-Ausfall bei „{o.Name}“: Käufe und Downloads waren stundenlang nicht möglich.", $"Server outage at \"{o.Name}\": purchases and downloads were impossible for hours."), News.Own, G.PlayerId, true);
            }
        }

        static void MonthlyOwn()
        {
            var o = I.Own;
            if (!o.Active) { if (o.DevWeeksLeft < 0) { o.GmvMonth = 0; o.CommissionMonth = 0; o.CostMonth = 0; } return; }
            double y = G.YearF, q = Quality();
            double users = o.Users;
            // Kosten: Server & Bandbreite, Zahlungsabwicklung, Support, Team, Marketing
            double perUser = G.Lerp(0.25, 0.03, (y - 2003) / 22.0) * Econ.Cpi() / Econ.Cpi(G.Clamp(y, 2003, 2025));
            double hosting = users * perUser;
            double payment = o.GmvMonth * 0.03 + users * 0.01;
            double team = TeamCostMonthly() + CurationCostMonthly();
            double mkt = o.MarketingMonthly;
            if (hosting > 0) G.Pay(hosting, Book.Hosting, "store.hosting");
            if (payment > 0) G.Pay(payment, Book.Fees, "store.payment");
            if (team > 0) G.Pay(team, Book.MiscExpense, "store.team");
            if (mkt > 0 && G.CanSpend(mkt, true)) G.PayGame(mkt, 12, "store.marketing"); else mkt = 0;
            double cost = hosting + payment + team + mkt;
            o.CostMonth += cost; o.CostYear += cost; o.CostTotal += cost;
            // Nutzer: Marketing, Qualität, Abwanderung
            double cpa = G.Lerp(4, 18, (y - 2003) / 22.0) * Econ.Cpi() / Econ.Cpi(G.Clamp(y, 2003, 2025));
            double room = Math.Max(0, 1 - users / Math.Max(1, PcUsers(y)));
            Policy(out double catAdd, out double repAdd, out double churnAdd, out double growthAdd);
            double cut = EffectiveCut();
            users += mkt / Math.Max(1, cpa) * room;
            users += users * (q / 100.0 * 0.012 + o.CatalogShare * 0.01 + growthAdd) * room;
            users -= users * Math.Max(0.002, 0.008 + Math.Max(0, 50 - q) / 4000.0 + (o.Cut > 0.3 ? (o.Cut - 0.3) * 0.02 : 0) + churnAdd);
            o.Users = Math.Max(1000, users);
            // Fremdentwickler: niedrige Gebühr, Reichweite, Qualität, Ruf und Geschäftsbedingungen locken
            double target = G.Clamp(0.04 + o.Share * 2.2 + (0.30 - cut) * 1.6 + q * 0.0025 + (o.Reputation - 50) * 0.003 + catAdd, 0.01, 0.95);
            o.CatalogShare += (target - o.CatalogShare) * 0.06;
            o.Reputation = G.Clamp(o.Reputation + (0.30 - cut) * 4 + (q - 50) * 0.02 + repAdd + G.Gauss() * 0.5, 0, 100);
            // Exklusivtitel laufen nach einem Jahr aus
            o.Exclusives.RemoveAll(id => { var g = G.Game(id); return !g || (g.isOnMarket && g.weeksOnMarket > 48) || (!g.isOnMarket && !g.inDevelopment); });
            double profit = o.CommissionMonth - o.CostMonth;
            o.UserHist.Add((float)o.Users); if (o.UserHist.Count > 120) o.UserHist.RemoveAt(0);
            o.ProfitHist.Add((float)profit); if (o.ProfitHist.Count > 120) o.ProfitHist.RemoveAt(0);
            o.GmvMonth = 0; o.CommissionMonth = 0; o.CostMonth = 0;
            // Valve reagiert auf ernsthafte Konkurrenz
            var steam = Info("steam");
            if (steam != null && steam.Active && o.Share > 0.1 && G.Chance(0.05) && !Outsource.O.EventsShown.Contains("valve_react"))
            {
                Outsource.O.EventsShown.Add("valve_react");
                News.Add(Loc.T($"Valve reagiert auf „{o.Name}“: Steam senkt die Gebühren für große Spiele und startet eine Sale-Offensive.", $"Valve responds to \"{o.Name}\": Steam lowers fees for big games and launches a sales push."), News.Market, I.ValveId, true);
                o.CatalogShare *= 0.9;
            }
        }

        // ---- Exklusivtitel für den eigenen Store einkaufen
        public static IEnumerable<gameScript> NpcExclusiveCandidates()
        {
            if (!On || !I.Own.Active) yield break;
            foreach (var g in G.AllGames)
            {
                if (!g.inDevelopment || g.publisherID == G.PlayerId || g.developerID == G.PlayerId || g.gameSize < 2 || !OnPc(g)) continue;
                if (I.Own.Exclusives.Contains(g.myID)) continue;
                var dev = G.Pub(g.developerID); if (!dev || G.IsMySub(dev)) continue;
                yield return g;
            }
        }

        public static double NpcExclusivePrice(gameScript g)
        {
            double exp = 0; try { exp = Math.Max(Econ.RetailPrice(G.YearF) * 200000 * (g.gameSize + 1), 0); } catch { }
            double pcDig = 0.6;
            double hype = 1 + g.hype / 80.0;
            double ownWeak = 1.5 - I.Own.Share * 2;        // je kleiner der Store, desto teurer
            return exp * pcDig * hype * Math.Max(0.6, ownWeak) * 0.5;
        }

        public static string BuyNpcExclusive(gameScript g)
        {
            if (!On || !I.Own.Active) return Loc.T("Kein eigener Store.", "No own store.");
            if (!g || !NpcExclusiveCandidates().Any(x => x.myID == g.myID)) return Loc.T("Spiel nicht verfügbar.", "Game not available.");
            double price = NpcExclusivePrice(g);
            if (!G.CanSpend(price)) return Loc.T($"Nicht genug Geld ({G.MoneyShort(price)}).", $"Not enough money ({G.MoneyShort(price)}).");
            var dev = G.Pub(g.publisherID >= 0 ? g.publisherID : g.developerID);
            double rel = dev ? dev.relation : 50;
            if (!G.Chance(G.Clamp(0.45 + rel / 300.0 + I.Own.Reputation / 300.0, 0.2, 0.95)))
            {
                I.StoreOfferWeek[g.myID] = G.Now;
                return Loc.T($"{(dev ? dev.GetName() : "Der Publisher")} lehnt ab – sie fürchten den Ärger der Steam-Kundschaft.", $"{(dev ? dev.GetName() : "The publisher")} declines – they fear the backlash from Steam users.");
            }
            G.Pay(price, Book.PartnerShare, "store.exclusive");
            I.Own.CostYear += price; I.Own.CostTotal += price; I.Own.CostMonth += price;
            I.Own.Exclusives.Add(g.myID);
            if (dev) Market.AddRev(dev.myID, price);
            I.Own.Reputation = G.Clamp(I.Own.Reputation - 1, 0, 100);
            News.Add(Loc.T($"Exklusivdeal: „{g.GetNameSimple()}“ erscheint auf dem PC zuerst in „{I.Own.Name}“ ({G.MoneyShort(price)}).", $"Exclusive deal: \"{g.GetNameSimple()}\" launches on PC first on \"{I.Own.Name}\" ({G.MoneyShort(price)})."), News.Market, G.PlayerId, true);
            return null;
        }

        // ===================================================================== Steam gehört zu Valve
        /// <summary>
        /// Der Realism Mod führt Steam als eigene Firma. Steam ist aber Valves Store: Die Firma wird nicht freigeschaltet bzw.
        /// mit Valve zusammengeführt, Valve wird ab dem Steam-Start auch Publisher.
        /// </summary>
        public static void MergeSteamIntoValve()
        {
            if (!On || !Cfg.MergeSteamValve.Value) return;
            publisherScript steam = null, valve = null;
            foreach (var p in G.Publishers)
            {
                if (p.name_EN == "Steam" && !p.isPlayer) steam = p;
                else if (p.name_EN == "Valve" && !p.isPlayer) valve = p;
            }
            if (!valve) return;
            I.ValveId = valve.myID;
            if (steam) I.SteamId = steam.myID;
            if (G.YearF >= 2003.7 && !valve.publisher) valve.publisher = true;
            if (!steam || !steam.isUnlocked || steam.Geschlossen()) return;
            if (G.IsMySub(steam)) return;   // gehört dem Spieler – nicht anfassen
            int sid = steam.myID, vid = valve.myID;
            int moved = 0;
            foreach (var g in G.AllGames)
            {
                bool ch = false;
                if (g.developerID == sid) { g.developerID = vid; g.devS_ = null; ch = true; }
                if (g.publisherID == sid) { g.publisherID = vid; g.pS_ = null; ch = true; }
                if (g.ownerID == sid) { g.ownerID = vid; g.ownerS_ = null; ch = true; }
                if (ch) moved++;
            }
            foreach (var pl in G.Platforms) if (pl.ownerID == sid) pl.ownerID = vid;
            try { foreach (var e in G.M.arrayEnginesScripts) if (e && e.ownerID == sid) e.ownerID = vid; } catch { }
            try { if (G.M.exklusivVertrag_ID == sid) G.M.exklusivVertrag_ID = vid; } catch { }
            valve.publisher = true;
            // Börsenschicht: Fusion (Aktien des Spielers werden getauscht)
            try
            {
                var cs = Market.Get(sid); var cv = Market.Get(vid);
                if (cs != null && cv != null && !cs.Closed) Market.ApplyDealTo(cs, cv, 2, 0, true);
            }
            catch (Exception e) { Plugin.Err("SteamMerge.Market", e); }
            steam.tf_geschlossen = true;
            G.InvalidateCaches();
            I.ValveMerged = true;
            Plugin.Log.LogInfo($"[Stores] Steam ({sid}) in Valve ({vid}) zusammengeführt, {moved} Spiele umgehängt.");
        }

        static void OnSteamLaunch()
        {
            if (!Cfg.MergeSteamValve.Value) return;
            MergeSteamIntoValve();
            var v = G.Pub(I.ValveId);
            if (v) { v.publisher = true; }
        }

        /// <summary>Hook vor <c>publisherScript.Unlock</c>: Steam nicht als eigene Firma freischalten.</summary>
        public static bool BlockUnlock(publisherScript p)
        {
            if (!On || !Cfg.MergeSteamValve.Value || !p || p.name_EN != "Steam") return false;
            bool valve = G.Publishers.Any(x => x.name_EN == "Valve");
            if (!valve) return false;
            var vp = G.Publishers.First(x => x.name_EN == "Valve");
            vp.publisher = true;
            I.ValveId = vp.myID; I.SteamId = p.myID;
            return true;
        }

        // ===================================================================== Takt
        public static void Weekly()
        {
            if (!On) return;
            if (I.Stores.Count == 0) UpdateStores();
            WeeklyExclusives();
            try { WeeklyOwn(); } catch (Exception e) { Plugin.Err("Stores.Own", e); }
        }

        public static void Monthly()
        {
            if (!On) return;
            UpdateStores();
            MergeSteamIntoValve();
            try { MonthlyOwn(); } catch (Exception e) { Plugin.Err("Stores.OwnMonthly", e); }
            OfferExclusives();
            if (G.Month == 1)
            {
                foreach (var s in I.Stores) { s.ShareHist.Add((float)s.Share); if (s.ShareHist.Count > 40) s.ShareHist.RemoveAt(0); }
            }
            // Alte Einträge vom Markt genommener Spiele aufräumen
            foreach (var id in I.Games.Keys.ToList()) { var g = G.Game(id); if (!g) I.Games.Remove(id); }
        }

        public static void YearStart()
        {
            if (On) { I.Own.ExtraIncomeYear = 0; I.Own.ExtraCostYear = 0; I.Own.RefundYear = 0; }
            if (!On) return;
            I.FeesLastYear = I.FeesYear; I.FeesYear = new Dictionary<string, double>();
            var o = I.Own; o.GmvYear = 0; o.CommissionYear = 0; o.CostYear = 0;
        }

        public static void AfterLoad()
        {
            if (S.X.Ind == null) S.X.Ind = new IndustryState();
            if (!On) return;
            UpdateStores();
            MergeSteamIntoValve();
        }
    }
}
