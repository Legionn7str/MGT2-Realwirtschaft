using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Übersicht (seit 1.8): Wochenberichte (dauerhaft archiviert, jede Zeile führt ins passende Fenster), Jahresbilanzen
    /// mit allen Zahlen für jedes Jahr seit Einführung, Hinweise für das Cockpit und die roten Punkte der Leiste.
    /// </summary>
    public static class Reports
    {
        static ArchiveState A { get { var x = State.S?.X; if (x == null) return null; if (x.Arch == null) x.Arch = new ArchiveState(); return x.Arch; } }
        public static ArchiveState Archive => A;

        public static bool Bundle { get { try { return Cfg.WeeklyBundle.Value; } catch { return false; } } }

        // ================================================================== Datum
        public static string MonthName(int m) { try { string s = G.Txt.GetText(220 + m); if (!string.IsNullOrEmpty(s)) return s; } catch { } return m.ToString("00"); }
        public static string WeekLabel(int abs)
        {
            int y = abs / 48, m = abs % 48 / 4 + 1, w = abs % 4 + 1;
            return Loc.T($"Woche {w}, {MonthName(m)} {y}", $"Week {w}, {MonthName(m)} {y}");
        }

        // ================================================================== Ticker bündeln
        /// <summary>true = Meldung wurde für den Wochenbericht gesammelt (nicht sofort im Ticker zeigen).</summary>
        public static bool Collect(string text)
        {
            if (!Bundle || State.S == null || string.IsNullOrEmpty(text)) return false;
            var a = A; if (a == null) return false;
            if (!a.PendingTicker.Contains(text)) a.PendingTicker.Add(text);
            if (a.PendingTicker.Count > 60) a.PendingTicker.RemoveAt(0);
            return true;
        }

        // ================================================================== Wochenbericht
        static long Sum(long[] arr, int from, int to) { long s = 0; if (arr == null) return 0; for (int i = from; i < to && i < arr.Length; i++) s += arr[i]; return s; }

        public static void Weekly()
        {
            var a = A; var m = G.M; if (a == null || !m) return;
            int now = G.Now;
            if (a.Weeks.Count > 0 && a.Weeks[a.Weeks.Count - 1].Week >= now) return;
            int lastWeek = a.Weeks.Count > 0 ? a.Weeks[a.Weeks.Count - 1].Week : now - 1;

            // Einnahmen/Ausgaben der Woche aus den Monatszählern des Spiels
            int mk = G.Year * 12 + G.Month;
            long inc = Sum(m.finanzenMonat, 50, 100), exp = Sum(m.finanzenMonat, 0, 50);
            long dInc, dExp;
            if (a.SnapMonthKey == mk) { dInc = inc - a.SnapInc; dExp = exp - a.SnapExp; }
            else if (a.SnapMonthKey >= 0) { dInc = Sum(m.finanzenMonatLast, 50, 100) - a.SnapInc + inc; dExp = Sum(m.finanzenMonatLast, 0, 50) - a.SnapExp + exp; }
            else { dInc = 0; dExp = 0; }
            a.SnapInc = inc; a.SnapExp = exp; a.SnapMonthKey = mk;

            var r = new WeekReport { Week = now, Money = m.money, Income = Math.Max(0, dInc), Expenses = Math.Max(0, dExp) };
            r.MoneyDelta = a.SnapMoney == long.MinValue ? 0 : m.money - a.SnapMoney;
            a.SnapMoney = m.money;
            try { var me = Market.Player; if (me != null) { r.Value = Market.PlayerValuation(); if (OwnCorp.IsPublic) { r.SharePrice = me.Price; r.SharePrev = me.PrevPrice; } } } catch { }

            // --- Spiele
            try
            {
                var mine = G.AllGames.Where(g => Catalog.IsMine(g) && g.isOnMarket && g.sellsPerWeek != null && g.sellsPerWeek.Length > 0 && g.sellsPerWeek[0] > 0)
                                     .OrderByDescending(g => g.sellsPerWeek[0]).Take(5).ToList();
                foreach (var g in mine)
                    r.Lines.Add(new RepLine { Section = "games", Text = Loc.T($"{g.GetNameSimple()}: {g.sellsPerWeek[0]:N0} verkauft (gesamt {g.sellsTotal:N0})", $"{g.GetNameSimple()}: {g.sellsPerWeek[0]:N0} sold (total {g.sellsTotal:N0})"), Link = "game:" + g.myID });
                foreach (var kv in State.S.Tracks.Where(t => t.Value.ReleaseWeek > lastWeek && t.Value.ReleaseWeek <= now))
                {
                    var g = G.Game(kv.Key); if (!g || !Catalog.IsMine(g)) continue;
                    r.Lines.Add(new RepLine { Section = "games", Kind = g.reviewTotal >= 70 ? 1 : g.reviewTotal > 0 && g.reviewTotal < 50 ? 2 : 0, Link = "game:" + g.myID,
                        Text = Loc.T($"Release: {g.GetNameSimple()}" + (g.reviewTotal > 0 ? $" – Wertung {g.reviewTotal} %" : ""), $"Release: {g.GetNameSimple()}" + (g.reviewTotal > 0 ? $" – rating {g.reviewTotal}%" : "")) });
                }
            }
            catch (Exception e) { Plugin.Err("Reports.Games", e); }

            // --- Meldungen der Woche
            var texts = new HashSet<string>();
            foreach (var n in State.S.News.Where(n => n.Week > lastWeek && n.Week <= now))
            {
                if (!texts.Add(n.Text)) continue;
                r.Lines.Add(new RepLine { Section = "news", Text = n.Text, Link = NewsLink(n) });
            }
            foreach (var t in a.PendingTicker) if (texts.Add(t)) r.Lines.Add(new RepLine { Section = "news", Text = t });
            int bundled = a.PendingTicker.Count;
            a.PendingTicker.Clear();

            // --- Hinweise
            foreach (var al in Alerts().Take(12)) r.Lines.Add(new RepLine { Section = "alert", Text = al.Text, Link = al.Link, Kind = al.Level >= 2 ? 2 : 0 });

            a.Weeks.Add(r);
            // Ältere Berichte schlanker halten: über 10 Jahre alt höchstens 12 Zeilen
            foreach (var old in a.Weeks.Where(w => now - w.Week > 480 && w.Lines.Count > 12)) old.Lines.RemoveRange(12, old.Lines.Count - 12);

            if (Bundle && bundled > 0)
                G.TickerNow(Loc.T($"Wochenbericht: {bundled} Meldung(en) – Übersicht → Wochenberichte", $"Weekly report: {bundled} message(s) – Overview → Weekly reports"));
        }

        static string NewsLink(NewsItem n)
        {
            switch (n.Kind)
            {
                case News.Market: return n.CompanyId >= 0 && n.CompanyId != G.PlayerId ? "company:" + n.CompanyId : "w:Stock:0";
                case News.Company: return n.CompanyId >= 0 ? "company:" + n.CompanyId : "w:Stock:4";
                case News.Own: return "w:Stock:2";
                case News.Staff: return "w:Staff";
                case News.Tax: return "w:Tax";
                case News.Funding: return "w:Funding";
                case News.Subs: return "w:Subs";
                case News.Catalog: return "w:Catalog";
                case News.Pass: return "w:Pass";
            }
            return null;
        }

        public static int Unread { get { var a = A; return a == null ? 0 : a.Weeks.Count(w => w.Week > a.LastReadWeek); } }
        public static void MarkRead() { var a = A; if (a != null && a.Weeks.Count > 0) a.LastReadWeek = a.Weeks[a.Weeks.Count - 1].Week; }

        // ================================================================== Jahresbilanz
        /// <summary>Unmittelbar vor <c>ResetJahresbilanz</c>: das abgeschlossene Jahr mit allen Zahlen archivieren.</summary>
        public static void SnapshotYear()
        {
            var a = A; var m = G.M; if (a == null || !m || m.finanzenJahr == null) return;
            int year = m.month >= 13 ? m.year : m.year - 1;
            if (m.finanzenJahr.All(v => v == 0)) return;                 // neues Spiel
            if (a.Years.Any(y => y.Year == year)) return;
            var r = new YearReport { Year = year, MoneyEnd = m.money };
            Array.Copy(m.finanzenJahr, r.Arr, Math.Min(100, m.finanzenJahr.Length));
            var log = FinDetail.Log(2);
            if (log != null) foreach (var kv in log) r.Log[kv.Key] = kv.Value;
            try
            {
                var me = Market.Player;
                r.Value = Market.PlayerValuation();
                if (me != null) { r.MyStake = me.Stake(G.PlayerId); r.Debt = me.Debt; if (OwnCorp.IsPublic) { r.SharePrice = me.Price; r.MarketCap = me.MarketCap; } }
            }
            catch { }
            try { r.Employees = Staff.Workers.Count(); } catch { }
            try { r.Trust = State.S.Rep.Trust; } catch { }
            try { r.Fans = G.Genres.genres_FANS.Sum(f => (long)f); } catch { }
            try { r.Subsidiaries = G.Publishers.Count(p => G.IsMySub(p)); } catch { }
            try
            {
                var show = State.S.X.Ind?.Awards?.FirstOrDefault(s => s.Year == year);
                if (show != null) { r.AwardsWon = show.MyWins; r.AwardsNominated = show.MyNoms; }
            }
            catch { }
            try
            {
                var mine = G.AllGames.Where(g => Catalog.IsMine(g) && !g.inDevelopment).ToList();
                var rel = mine.Where(g => g.date_year == year && !g.typ_bundle && !g.typ_budget).ToList();
                r.Released = rel.Count;
                var rated = rel.Where(g => g.reviewTotal > 0).ToList();
                r.AvgReview = rated.Count > 0 ? rated.Average(g => g.reviewTotal) : 0;
                long unitsNow = mine.Sum(g => g.sellsTotal);
                r.Units = unitsNow;                 // gesamt; die Jahresmenge ergibt sich aus der Differenz zum Vorjahr
                var top = mine.Select(g => new { g, rev = g.umsatzTotal - PrevUmsatz(a, g.myID) }).Where(x => x.rev > 0).OrderByDescending(x => x.rev).Take(10);
                foreach (var x in top) r.TopGames.Add(x.g.GetNameSimple().Replace("|", "/") + "|" + x.rev + "|" + x.g.reviewTotal + "|" + x.g.myID);
                r.UmsatzByGame = mine.ToDictionary(g => g.myID, g => g.umsatzTotal);
            }
            catch (Exception e) { Plugin.Err("Reports.YearGames", e); }
            // Umsatzstände je Spiel braucht nur der jüngste Bericht (für die Jahresumsätze des Folgejahres)
            foreach (var old in a.Years) old.UmsatzByGame = null;
            a.Years.Add(r);
            Plugin.Log.LogInfo($"Jahresbilanz {year} archiviert ({a.Years.Count} Jahre im Archiv).");
        }

        static long PrevUmsatz(ArchiveState a, int gameId)
        {
            var prev = a.Years.LastOrDefault(y => y.UmsatzByGame != null && y.UmsatzByGame.Count > 0);
            return prev != null && prev.UmsatzByGame.TryGetValue(gameId, out long v) ? v : 0;
        }

        /// <summary>Laufendes Jahr als vorläufiger Bericht (nicht archiviert).</summary>
        public static YearReport Current()
        {
            var m = G.M; if (!m) return null;
            var r = new YearReport { Year = m.year, MoneyEnd = m.money };
            Array.Copy(m.finanzenJahr, r.Arr, Math.Min(100, m.finanzenJahr.Length));
            var log = FinDetail.Log(2); if (log != null) foreach (var kv in log) r.Log[kv.Key] = kv.Value;
            try { var me = Market.Player; r.Value = Market.PlayerValuation(); if (me != null) { r.MyStake = me.Stake(G.PlayerId); if (OwnCorp.IsPublic) { r.SharePrice = me.Price; r.MarketCap = me.MarketCap; } } } catch { }
            try { r.Employees = Staff.Workers.Count(); } catch { }
            try { r.Trust = State.S.Rep.Trust; } catch { }
            try { r.Fans = G.Genres.genres_FANS.Sum(f => (long)f); } catch { }
            try { r.Subsidiaries = G.Publishers.Count(p => G.IsMySub(p)); } catch { }
            try
            {
                var a = A;
                var mine = G.AllGames.Where(g => Catalog.IsMine(g) && !g.inDevelopment).ToList();
                var rel = mine.Where(g => g.date_year == m.year && !g.typ_bundle && !g.typ_budget).ToList();
                r.Released = rel.Count;
                var rated = rel.Where(g => g.reviewTotal > 0).ToList();
                r.AvgReview = rated.Count > 0 ? rated.Average(g => g.reviewTotal) : 0;
                r.Units = mine.Sum(g => g.sellsTotal);
                foreach (var x in mine.Select(g => new { g, rev = g.umsatzTotal - PrevUmsatz(a, g.myID) }).Where(x => x.rev > 0).OrderByDescending(x => x.rev).Take(10))
                    r.TopGames.Add(x.g.GetNameSimple().Replace("|", "/") + "|" + x.rev + "|" + x.g.reviewTotal + "|" + x.g.myID);
                var show = State.S.X.Ind?.Awards?.FirstOrDefault(s => s.Year == m.year);
                if (show != null) { r.AwardsWon = show.MyWins; r.AwardsNominated = show.MyNoms; }
            }
            catch { }
            return r;
        }

        // ------------------------------------------------------------------ Gruppierung nach System
        static readonly Dictionary<string, string[]> Systems = new Dictionary<string, string[]>
        {
            ["store"] = new[] { "PC-Stores & eigener Store", "PC stores & own store" }, ["esport"] = new[] { "E-Sport", "Esports" },
            ["chip"] = new[] { "Halbleiter", "Semiconductors" }, ["fab"] = new[] { "Halbleiter", "Semiconductors" },
            ["out"] = new[] { "Auslagerung", "Outsourcing" }, ["host"] = new[] { "Auslagerung", "Outsourcing" }, ["liveops"] = new[] { "Auslagerung", "Outsourcing" }, ["help"] = new[] { "Auslagerung", "Outsourcing" },
            ["con"] = new[] { "Fan-Convention", "Fan convention" }, ["ip"] = new[] { "IP-Aufträge & Lizenzen", "IP deals & licences" },
            ["tax"] = new[] { "Steuern", "Taxes" }, ["corp"] = new[] { "Konzernabteilungen", "Corporate departments" }, ["studio"] = new[] { "Studios", "Studios" },
            ["platform"] = new[] { "Plattformen", "Platforms" }, ["legal"] = new[] { "Recht & Jugendschutz", "Legal & age ratings" }, ["age"] = new[] { "Recht & Jugendschutz", "Legal & age ratings" },
            ["crowd"] = new[] { "Crowdfunding & Publishing", "Crowdfunding & publishing" }, ["pub"] = new[] { "Crowdfunding & Publishing", "Crowdfunding & publishing" },
            ["board"] = new[] { "Vorstand", "Board" }, ["trade"] = new[] { "Börse & Kapitalmarkt", "Stock & capital market" }, ["ipo"] = new[] { "Börse & Kapitalmarkt", "Stock & capital market" },
            ["invest"] = new[] { "Börse & Kapitalmarkt", "Stock & capital market" }, ["bond"] = new[] { "Börse & Kapitalmarkt", "Stock & capital market" }, ["short"] = new[] { "Börse & Kapitalmarkt", "Stock & capital market" },
            ["staff"] = new[] { "Personal", "Staff" }, ["remote"] = new[] { "Personal", "Staff" }, ["equity"] = new[] { "Personal", "Staff" },
            ["catalog"] = new[] { "Katalog", "Back catalogue" }, ["auction"] = new[] { "Insolvenzauktionen", "Insolvency auctions" }, ["ai"] = new[] { "KI-Werkzeuge", "AI tools" },
            ["stream"] = new[] { "Streamer", "Streamers" }, ["round"] = new[] { "Finanzierung", "Funding" }, ["loan"] = new[] { "Finanzierung", "Funding" }, ["grant"] = new[] { "Finanzierung", "Funding" }, ["buyback"] = new[] { "Finanzierung", "Funding" },
            ["order"] = new[] { "Tochterfirmen", "Subsidiaries" }, ["sub"] = new[] { "Tochterfirmen", "Subsidiaries" },
            ["ea"] = new[] { "Reviews & Early Access", "Reviews & early access" }, ["review"] = new[] { "Reviews & Early Access", "Reviews & early access" },
            ["adapt"] = new[] { "Film & Serien", "Film & TV" }, ["film"] = new[] { "Film & Serien", "Film & TV" }, ["bank"] = new[] { "Bank & Kredite", "Bank & loans" }, ["ctrl"] = new[] { "Controller", "Controllers" }, ["season"] = new[] { "Live-Service & Seasons", "Live service & seasons" }, ["fair"] = new[] { "Messen", "Fairs" },
            ["pass"] = new[] { "Gamepass", "Game pass" }, ["sale"] = new[] { "Steam-Sales", "Steam sales" }, ["mod"] = new[] { "Modding", "Modding" },
        };

        public static string SystemOf(FinDetail.Part p, string key)
        {
            if (p.Game) return Loc.T("Spielbetrieb", "Core business");
            if (key != null) { int dot = key.IndexOf('.'); string pre = dot > 0 ? key.Substring(0, dot) : key; if (Systems.TryGetValue(pre, out var n)) return Loc.T(n[0], n[1]); }
            return null;
        }

        public class SysLine { public string Name; public double Income, Expense; }

        /// <summary>Alle Einnahmen und Ausgaben des Jahres nach System (Spielbetrieb je Spielzeile, Mod-Systeme nach Unterposten).</summary>
        public static List<SysLine> BySystem(YearReport r)
        {
            var res = new Dictionary<string, SysLine>();
            void Add(string n, double v, bool income) { if (!res.TryGetValue(n, out var s)) res[n] = s = new SysLine { Name = n }; if (income) s.Income += v; else s.Expense += v; }
            var items = FinDetail.Items(r.Log).ToList();
            for (int i = 0; i < 100; i++)
            {
                bool income = i >= 50;
                long total = r.Arr[i]; if (total == 0) continue;
                double accounted = 0;
                foreach (var it in items.Where(x => x.Idx == i))
                {
                    accounted += it.Value;
                    int dot = it.Key.IndexOf('.'); string pre = dot > 0 ? it.Key.Substring(0, dot) : it.Key;
                    string n = Systems.TryGetValue(pre, out var nm) ? Loc.T(nm[0], nm[1]) : (FinDetail.IsModIndex(i) ? FinDetail.BookName(i) : FinDetail.Name(i, it.Key));
                    Add(n, it.Value, income);
                }
                double rest = total - accounted;
                if (Math.Abs(rest) < 1) continue;
                if (FinDetail.IsModIndex(i)) Add(FinDetail.BookName(i), rest, income);
                else Add(Loc.T("Spielbetrieb: ", "Core: ") + FinDetail.RowName(i), rest, income);
            }
            return res.Values.OrderByDescending(s => s.Income + s.Expense).ToList();
        }

        // ================================================================== Hinweise (Cockpit, rote Punkte)
        public class Alert { public string Text; public string Link; public int Level; public string Bar; public string Entry; }

        /// <summary>Menüeintrag, an dem der rote Punkt erscheint (seit 1.9): ausdrücklich gesetzt oder der Fenster-Link.</summary>
        public static string EntryKey(Alert a) => a.Entry ?? (a.Link != null && (a.Link.StartsWith("w:") || a.Link.StartsWith("act:")) ? a.Link : null);

        static List<Alert> _cache; static float _cacheTime = -10;

        public static List<Alert> AlertsCached()
        {
            if (_cache == null || Time.unscaledTime - _cacheTime > 2f) { _cache = Alerts(); _cacheTime = Time.unscaledTime; }
            return _cache;
        }

        public static int BadgeCount(string bar) { try { return AlertsCached().Count(a => a.Bar == bar); } catch { return 0; } }

        static void Try(List<Alert> l, Action<List<Alert>> f) { try { f(l); } catch { } }

        public static List<Alert> Alerts()
        {
            var l = new List<Alert>();
            var S = State.S; if (S == null || !G.M) return l;
            Try(l, x =>
            {
                int left = G.MonthsToBankruptcy;
                if (G.M.money < 0) x.Add(new Alert { Level = 2, Bar = "fin", Link = "w:Capital:1", Text = Loc.T($"Konto im Minus: {G.Money0(G.M.money)} – noch {left} Monat(e) bis zur Pleite", $"Account overdrawn: {G.Money0(G.M.money)} – {left} month(s) until bankruptcy") });
            });
            Try(l, x =>
            {
                int offers = S.Rounds.Where(r => r.Status == 0 && r.CompanyId == G.PlayerId).Sum(r => r.Offers.Count);
                if (offers > 0) x.Add(new Alert { Level = 1, Bar = "fin", Link = "w:Funding", Text = Loc.T($"{offers} Finanzierungsangebot(e) warten auf Antwort", $"{offers} funding offer(s) awaiting an answer") });
            });
            Try(l, x =>
            {
                foreach (var p in S.X.Shorts)
                {
                    var c = Market.Get(p.CompanyId); if (c == null || p.EntryPrice <= 0) continue;
                    double loss = c.Price / p.EntryPrice - 1;
                    if (loss > 0.3) x.Add(new Alert { Level = 2, Bar = "fin", Link = "w:Stock:1", Text = Loc.T($"Leerverkauf {Market.NameOf(c)}: Kurs {G.Pct(loss, 0, true)} über Einstieg", $"Short {Market.NameOf(c)}: price {G.Pct(loss, 0, true)} above entry") });
                }
            });
            Try(l, x =>
            {
                var next = SteamSales.Next(out int wk);
                if (next != null && wk - G.Now <= 4 && wk > G.Now && SteamSales.On && S.X.Sales.Plan.Count == 0 && !S.X.Sales.AutoAll && SteamSales.Eligible().Any())
                    x.Add(new Alert { Level = 1, Bar = "games", Link = "w:Sales:0", Text = Loc.T($"{next.Name} in {wk - G.Now} Woche(n) – noch keine Spiele angemeldet", $"{next.Name} in {wk - G.Now} week(s) – no games signed up yet") });
            });
            Try(l, x =>
            {
                var ev = Fairs.NextShowcase(out int wk);
                int dev = Fairs.Unannounced().Count();
                if (ev != null && wk - G.Now <= 4 && dev > 0 && Cfg.Fairs.Value)
                    x.Add(new Alert { Level = 1, Bar = "market", Link = "w:Industry:3", Text = Loc.T($"{ev.Name} in {wk - G.Now} Woche(n): {dev} Spiel(e) noch nicht angekündigt", $"{ev.Name} in {wk - G.Now} week(s): {dev} game(s) not announced yet") });
            });
            Try(l, x =>
            {
                foreach (var c in S.X.Media.Conventions.Where(c => c.Status == 0 && c.Week - G.Now <= 8 && c.Week >= G.Now))
                    x.Add(new Alert { Level = 1, Bar = "fans", Link = "w:Media:3", Text = Loc.T($"Fan-Convention „{c.Name}“ in {c.Week - G.Now} Woche(n)", $"Fan convention \"{c.Name}\" in {c.Week - G.Now} week(s)") });
            });
            Try(l, x =>
            {
                int open = S.X.Ind.Auctions.Count(a => a.EndWeek >= G.Now);
                if (open > 0 && Cfg.Auctions.Value) x.Add(new Alert { Level = 0, Bar = "market", Link = "w:Industry:6", Text = Loc.T($"{open} Insolvenzauktion(en) laufen", $"{open} insolvency auction(s) running") });
            });
            Try(l, x =>
            {
                if (!Publishing.On) return;
                int n = Publishing.NewCount;
                if (n > 0) x.Add(new Alert { Level = 0, Bar = "games", Link = "w:Publishing:0", Text = Loc.T($"Publishing-Börse: {n} neue(s) Angebot(e)", $"Publishing exchange: {n} new offer(s)") });
                foreach (var d in Publishing.P.Deals.Where(d => d.Status == 1).Take(3))
                    x.Add(new Alert { Level = 1, Bar = "games", Link = "w:Publishing:2", Text = Loc.T($"„{d.Title}“ ist bereit zur Veröffentlichung", $"\"{d.Title}\" is ready to publish") });
            });
            Try(l, x =>
            {
                foreach (var g in Fairs.MyDevGames().Where(g => g.devPoints_Gesamt <= 0 && g.points_bugs <= 0).Take(3))
                    x.Add(new Alert { Level = 1, Bar = "games", Link = "game:" + g.myID, Entry = "w:Calendar", Text = Loc.T($"„{g.GetNameSimple()}“ ist fertig entwickelt", $"\"{g.GetNameSimple()}\" is fully developed") });
            });
            Try(l, x =>
            {
                foreach (var g in G.AllGames.Where(g => Catalog.IsMine(g) && g.isOnMarket && g.weeksOnMarket <= 2 && g.reviewTotal > 0 && g.reviewTotal < 50).Take(3))
                    x.Add(new Alert { Level = 2, Bar = "games", Link = "game:" + g.myID, Entry = "w:Catalog", Text = Loc.T($"„{g.GetNameSimple()}“ startet schwach ({g.reviewTotal} %) – Katalog & Updates prüfen", $"\"{g.GetNameSimple()}\" launched weakly ({g.reviewTotal}%) – check catalogue & updates") });
            });
            Try(l, x =>
            {
                foreach (var it in S.X.Installments.Where(i => i.MonthsLeft > 0 && i.MonthsLeft <= 2))
                    x.Add(new Alert { Level = 0, Bar = "fin", Link = "w:Stock:2", Text = Loc.T($"Rückkauf-Rate an {it.Name}: noch {it.MonthsLeft} Monat(e)", $"Buyback instalment to {it.Name}: {it.MonthsLeft} month(s) left") });
            });
            Try(l, x =>
            {
                foreach (var ms in S.X.Mods.Games.Values.Where(v => v.HitUntil >= G.Now))
                {
                    var g = G.Game(ms.GameId); if (!g) continue;
                    x.Add(new Alert { Level = 1, Bar = "games", Link = "w:Sales:1", Text = Loc.T($"Fan-Mod „{ms.HitName}“ für {g.GetNameSimple()} ist ein Hit", $"Fan mod \"{ms.HitName}\" for {g.GetNameSimple()} is a hit") });
                }
            });
            Try(l, x =>
            {
                if (!Teams.On) return;
                foreach (var t in Teams.All)
                {
                    var rooms = Teams.RoomsOf(t);
                    foreach (var r in rooms.Where(r => Teams.Members(r) == 0).Take(2))
                        x.Add(new Alert { Level = 1, Bar = "prod", Link = "w:DevTeams:0", Text = Loc.T($"{t.Name}: {Teams.RoomName(r)} hat keine Mitarbeiter", $"{t.Name}: {Teams.RoomName(r)} has no staff") });
                    if (rooms.Count > 0 && !rooms.Any(r => r.typ == Teams.Dev))
                        x.Add(new Alert { Level = 1, Bar = "prod", Link = "w:DevTeams:1", Text = Loc.T($"{t.Name} hat keinen Entwicklungsraum", $"{t.Name} has no development room") });
                    if (!string.IsNullOrEmpty(t.LastNote) && G.Now - t.LastNoteWeek <= 1)
                        x.Add(new Alert { Level = 1, Bar = "prod", Link = "w:DevTeams:0", Text = t.Name + ": " + t.LastNote });
                }
            });
            Try(l, x =>
            {
                if (!SoftwareAuto.On) return;
                var c = SoftwareAuto.CopyResearched ? SoftwareAuto.BetterCopy() : null;
                if (c) x.Add(new Alert { Level = 1, Bar = "prod", Link = "act:copy", Text = Loc.T($"Besserer Kopierschutz zu haben: {c.GetName()} ({c.effekt:0} %)", $"Better copy protection available: {c.GetName()} ({c.effekt:0}%)") });
                var a = SoftwareAuto.CheatResearched ? SoftwareAuto.BetterCheat() : null;
                if (a) x.Add(new Alert { Level = 1, Bar = "prod", Link = "act:cheat", Text = Loc.T($"Besseres Anti-Cheat zu haben: {a.GetName()} ({a.effekt:0} %)", $"Better anti-cheat available: {a.GetName()} ({a.effekt:0}%)") });
            });
            Try(l, x => x.AddRange(EngineCheck.Alerts()));
            Try(l, x => x.AddRange(Bank.Alerts()));
            Try(l, x => x.AddRange(Controllers.Alerts()));
            Try(l, x => x.AddRange(Adaptations.Alerts()));
            Try(l, x => x.AddRange(F2p.Alerts()));
            Try(l, x =>
            {
                if (!MmoCare.On) return;
                foreach (var g in MmoCare.MyMmos().Where(g => g.isOnMarket))
                {
                    var i = MmoCare.Find(g.myID); if (i == null) continue;
                    if (i.Content < 30 || i.Tech < 35)
                        x.Add(new Alert { Level = 2, Bar = "games", Link = "w:Mmo:0", Text = Loc.T($"MMO „{g.GetNameSimple()}“: {(i.Content < 30 ? "kaum noch Inhalt" : "schlechter Zustand")} – Spieler wandern ab", $"MMO \"{g.GetNameSimple()}\": {(i.Content < 30 ? "running out of content" : "in bad shape")} – players are leaving") });
                    if (MmoCare.AddonsInDev(g).Count > 0 && MmoCare.Fatigue(g, i) >= 0.3)
                        x.Add(new Alert { Level = 1, Bar = "games", Link = "w:Mmo:0", Text = Loc.T($"Add-on für „{g.GetNameSimple()}“ in Arbeit – vorher großen Patch bringen", $"Add-on for \"{g.GetNameSimple()}\" in the works – ship a big patch first") });
                }
            });
            Try(l, x =>
            {
                if (!SportLicenses.On) return;
                foreach (var lg in RealLeagues.All)
                {
                    var ls = SportLicenses.StateOf(lg);
                    if (ls?.Tender == null || ls.Tender.Resolved || ls.Tender.Mine != null) continue;
                    if (SportLicenses.MineIn(lg) == null && !SportLicenses.MyGamesOf(lg.Sport).Any(g => g.date_year >= G.Year - 5)) continue;
                    x.Add(new Alert { Level = SportLicenses.MineIn(lg) != null ? 2 : 1, Bar = "games", Link = "w:Sport:0", Text = Loc.T($"Ausschreibung {lg.NameIn(G.Year)} bis {G.MonthYear(ls.Tender.CloseWeek)} – noch kein Gebot", $"Tender {lg.NameIn(G.Year)} until {G.MonthYear(ls.Tender.CloseWeek)} – no bid yet") });
                }
            });
            if (S.Decisions.Count > 0) l.Add(new Alert { Level = 1, Bar = "ov", Entry = "w:Overview:0", Text = Loc.T($"{S.Decisions.Count} Entscheidung(en) offen – erscheinen, sobald kein Menü offen ist", $"{S.Decisions.Count} decision(s) open – shown when no menu is open") });
            return l.OrderByDescending(a => a.Level).ToList();
        }
    }
}

namespace Realwirtschaft.UI
{
    /// <summary>Verknüpfungen aus Berichten und Hinweisen in die Fenster.</summary>
    public static class Nav
    {
        static Dictionary<string, ModWindow> _wins;

        static Dictionary<string, ModWindow> Wins()
        {
            if (_wins != null) return _wins;
            _wins = new Dictionary<string, ModWindow>();
            foreach (var f in typeof(Windows).GetFields(BindingFlags.Static | BindingFlags.Public))
                if (typeof(ModWindow).IsAssignableFrom(f.FieldType) && f.GetValue(null) is ModWindow w) _wins[f.Name] = w;
            return _wins;
        }

        public static bool Valid(string link) => !string.IsNullOrEmpty(link);

        /// <summary>Feldname eines Fensters in <see cref="Windows"/> (für Menü-Links, seit 1.9).</summary>
        public static string KeyOf(ModWindow w)
        {
            foreach (var kv in Wins()) if (kv.Value == w) return kv.Key;
            return null;
        }

        public static void Open(string link)
        {
            if (string.IsNullOrEmpty(link)) return;
            try
            {
                var p = link.Split(':');
                switch (p[0])
                {
                    case "w":
                        if (Wins().TryGetValue(p[1], out var w)) { if (p.Length > 2 && int.TryParse(p[2], out int tab)) w.SetTab(tab); w.Open(); }
                        break;
                    case "game": if (int.TryParse(p[1], out int gid)) Windows.GameInfo.Show(gid); break;
                    case "company": if (int.TryParse(p[1], out int cid)) Windows.Company.Show(cid); break;
                    case "press": if (int.TryParse(p[1], out int pid)) Windows.Mags.ShowGame(pid); break;
                    case "year": if (int.TryParse(p[1], out int y)) Windows.Overview.ShowYear(y); break;
                    case "week": if (int.TryParse(p[1], out int wk)) Windows.Overview.ShowWeek(wk); break;
                    case "menu": OpenGameMenu(p[1]); break;
                    case "act":
                        Windows.CloseAll();
                        if (p[1] == "copy") SoftwareAuto.OpenCopy(SoftwareAuto.BetterCopy());
                        else if (p[1] == "cheat") SoftwareAuto.OpenCheat(SoftwareAuto.BetterCheat());
                        break;
                }
            }
            catch (Exception e) { Plugin.Err("Nav " + link, e); }
        }

        /// <summary>Spielmenü über seinen Komponententyp öffnen (z. B. IP-Handel).</summary>
        public static void OpenGameMenu(string type)
        {
            if (!G.Gui || G.Gui.uiObjects == null) return;
            foreach (var go in G.Gui.uiObjects)
            {
                if (!go) continue;
                var mb = go.GetComponents<MonoBehaviour>().FirstOrDefault(c => c && c.GetType().Name == type);
                if (!mb) continue;
                Windows.CloseAll();
                G.Gui.ActivateMenu(go);
                var init = mb.GetType().GetMethod("Init", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (init != null) init.Invoke(mb, null);
                return;
            }
            Plugin.Log.LogWarning("Spielmenü nicht gefunden: " + type);
        }
    }
}
