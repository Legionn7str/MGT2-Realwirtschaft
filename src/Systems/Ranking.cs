using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Branchenranking (Top 25 nach Umsatz) und Jahresbericht der eigenen Firma zum Jahreswechsel.</summary>
    public static class Ranking
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static void RegisterHandlers() { Decisions.Register("annual_report", (d, o) => { if (o == 0) { UI.Windows.Ranking.SetTab(1); UI.Windows.Ranking.Open(); } }); }

        /// <summary>Bilanzzeile „Konsolen“: Verkauf eigener Konsolen und Controller. Konkurrenten verbuchen keinen
        /// Hardware-Umsatz (fremde Konsolenhersteller verdienen in der Mod nur an den Store-Gebühren), deshalb zählt diese
        /// Zeile im Ranking nicht mit – sonst wäre der Vergleich schief.</summary>
        const int HardwareRow = 59;

        static double LastYearIncome()
        {
            double r = 0; try { for (int i = 50; i < 100; i++) r += G.M.finanzenJahrLast[i]; } catch { }
            return r;
        }

        static double LastYearHardware() { try { return G.M.finanzenJahrLast[HardwareRow]; } catch { return 0; } }

        static double ArchivedHardware(int year)
        {
            try
            {
                var y = Reports.Archive?.Years.FirstOrDefault(v => v.Year == year);
                return y != null && y.Arr != null && y.Arr.Length > HardwareRow ? y.Arr[HardwareRow] : 0;
            }
            catch { return 0; }
        }

        /// <summary>Konzernumsatz des Vorjahres wie im Ranking gezählt (eigene Firma ohne Hardware plus Tochterfirmen).</summary>
        public static double GroupRevenue(out double own, out double subs)
        {
            own = LastYearIncome() - LastYearHardware(); subs = 0;
            foreach (var p in Subsidiaries.MySubs) { var c = Market.Get(p.myID); if (c != null) subs += c.LastYRev; }
            return own + subs;
        }

        /// <summary>Vergleichswert für das Wachstum im Jahresbericht, ebenfalls ohne Hardware.</summary>
        static double PrevRankRevenue(int year, double ownFallback)
        {
            var pr = X.Rankings.LastOrDefault(r => r.Year == year - 1);
            if (pr?.Player != null) return pr.ExHardware ? pr.Player.Revenue : Math.Max(0, pr.Player.Revenue - ArchivedHardware(year - 1));
            return ownFallback > 0 ? Math.Max(0, ownFallback - ArchivedHardware(year - 1)) : 0;
        }

        /// <summary>Im Januar nach dem Jahresabschluss der Schattenbilanzen.</summary>
        public static void YearStart()
        {
            if (S == null) return;
            double lastOwn = X.LastYearRevenue;
            double own = LastYearIncome();
            X.PrevYearRevenue = X.LastYearRevenue; X.LastYearRevenue = own;
            if (!Cfg.Ranking.Value) return;
            int year = G.Year - 1;
            double prevRev = PrevRankRevenue(year, lastOwn);
            var ry = Compute(year, out var me);
            X.Rankings.Add(ry);
            if (X.Rankings.Count > 40) X.Rankings.RemoveAt(0);
            string top3 = string.Join(", ", ry.Top.Take(3).Select(e => $"{e.Rank}. {e.Name} ({G.MoneyShort(e.Revenue)})"));
            string move = me.PrevRank > 0 ? (me.PrevRank > me.Rank ? $" (+{me.PrevRank - me.Rank})" : me.PrevRank < me.Rank ? $" (−{me.Rank - me.PrevRank})" : " (±0)") : "";
            News.Add(Loc.T($"Branchenranking {year}: {top3}. {G.CompanyName} auf Platz {me.Rank}{move}.", $"Industry ranking {year}: {top3}. {G.CompanyName} ranks #{me.Rank}{move}."), News.Market, -1, true);
            BuildReport(year, me, ry, prevRev);
        }

        /// <summary>Nach dem Update auf 1.16.2: gespeicherte Rankings ohne Hardware-Umsatz neu ordnen. Das Vorjahr wird mit den
        /// noch gültigen Zahlen komplett neu berechnet, ältere Jahre über die archivierte Bilanzzeile „Konsolen“ bereinigt.
        /// Läuft beim Öffnen des Fensters und wöchentlich; danach nur noch eine schnelle Prüfung.</summary>
        public static void Migrate()
        {
            if (S == null || X.Rankings.Count == 0 || X.Rankings.All(r => r.ExHardware)) return;
            try
            {
                bool changed = false;
                for (int i = 0; i < X.Rankings.Count; i++)
                {
                    var r = X.Rankings[i];
                    if (r.ExHardware) continue;
                    if (r.Year == G.Year - 1 && G.M && G.M.finanzenJahrLast != null)
                    {
                        X.Rankings[i] = Recompute(r);
                        changed = true;
                        continue;
                    }
                    var ay = Reports.Archive?.Years.FirstOrDefault(v => v.Year == r.Year);
                    if (ay == null || ay.Arr == null || ay.Arr.Length <= HardwareRow) continue;   // ohne Archiv nicht bereinigbar
                    FixOld(r, ay.Arr[HardwareRow]);
                    changed = true;
                }
                if (!changed) return;
                // Veränderungen gegenüber dem Vorjahr und Kennzahlen der Jahresberichte neu verknüpfen
                for (int i = 1; i < X.Rankings.Count; i++)
                {
                    var prev = X.Rankings[i - 1]; var cur = X.Rankings[i];
                    foreach (var e in Entries(cur))
                    {
                        var pe = prev.Top.FirstOrDefault(x => x.Id == e.Id) ?? (prev.Player != null && prev.Player.Id == e.Id ? prev.Player : null);
                        e.PrevRank = pe != null ? pe.Rank : -1;
                    }
                }
                foreach (var ry in X.Rankings)
                {
                    var rep = X.Reports.LastOrDefault(r => r.Year == ry.Year);
                    if (rep == null || ry.Player == null) continue;
                    rep.Revenue = ry.Player.Revenue; rep.Rank = ry.Player.Rank;
                    rep.MarketShare = ry.MarketTotal > 0 ? ry.Player.Revenue / ry.MarketTotal : 0;
                    var pr = X.Rankings.LastOrDefault(r => r.Year == ry.Year - 1);
                    if (pr?.Player != null && pr.ExHardware) rep.PrevRevenue = pr.Player.Revenue;
                }
                var l = X.Rankings[X.Rankings.Count - 1];
                Plugin.Log.LogInfo($"Rankings ohne Hardware-Umsatz neu geordnet ({X.Rankings.Count(r => r.ExHardware)} Jahre); {l.Year}: Platz {l.Player?.Rank}.");
            }
            catch (Exception e) { Plugin.Err("Ranking.Migrate", e); }
        }

        static IEnumerable<RankEntry> Entries(RankYear r) => r.Top.Concat(new[] { r.Player }).Where(e => e != null).Distinct();

        /// <summary>Vorjahr: mit den aktuellen Jahreszahlen neu berechnen, Gewinn und Wert aus dem alten Ranking übernehmen.</summary>
        static RankYear Recompute(RankYear old)
        {
            var ry = Compute(old.Year, out _);
            foreach (var e in Entries(ry))
            {
                var o = old.Top.FirstOrDefault(x => x.Id == e.Id) ?? (old.Player != null && old.Player.Id == e.Id ? old.Player : null);
                if (o != null) { e.Profit = o.Profit; e.Value = o.Value; }
            }
            return ry;
        }

        /// <summary>Älteres Jahr: Hardware vom eigenen Umsatz abziehen und innerhalb der gespeicherten Top 25 neu ordnen.</summary>
        static void FixOld(RankYear r, double hw)
        {
            var me = r.Player;
            if (me != null && hw > 0)
            {
                me.Revenue = Math.Max(0, me.Revenue - hw);
                r.MarketTotal = Math.Max(0, r.MarketTotal - hw);
                var others = r.Top.Where(e => !e.IsPlayer).OrderByDescending(e => e.Revenue).ToList();
                int pos = others.Count(e => e.Revenue > me.Revenue);
                var list = new List<RankEntry>(others);
                list.Insert(pos, me);
                for (int i = 0; i < list.Count; i++) list[i].Rank = i + 1;
                r.Top = list.Take(25).ToList();
            }
            r.ExHardware = true;
        }

        static RankYear Compute(int year, out RankEntry me)
        {
            var entries = new List<RankEntry>();
            foreach (var c in Market.Active)
            {
                if (c.IsPlayer || c.ParentId >= 0 || G.IsMySub(G.Pub(c.Id)) || c.LastYRev <= 0) continue;
                entries.Add(new RankEntry { Id = c.Id, Name = Market.NameOf(c), Revenue = c.LastYRev, Profit = c.LastYProfit, Value = c.Listed ? c.MarketCap : c.PrivateValue });
            }
            double group = GroupRevenue(out _, out _);
            double prof = Taxes.NetYear(true);
            me = new RankEntry { Id = G.PlayerId, Name = G.CompanyName, Revenue = group, Profit = prof, Value = Market.PlayerValuation(), IsPlayer = true };
            entries.Add(me);
            entries = entries.OrderByDescending(e => e.Revenue).ToList();
            var prev = X.Rankings.LastOrDefault(r => r.Year < year);
            for (int i = 0; i < entries.Count; i++)
            {
                entries[i].Rank = i + 1;
                var pe = prev?.Top.FirstOrDefault(x => x.Id == entries[i].Id) ?? (prev?.Player != null && prev.Player.Id == entries[i].Id ? prev.Player : null);
                entries[i].PrevRank = pe != null ? pe.Rank : -1;
            }
            return new RankYear { Year = year, MarketTotal = entries.Sum(e => e.Revenue), Top = entries.Take(25).ToList(), Player = me, ExHardware = true };
        }

        static void BuildReport(int year, RankEntry me, RankYear ry, double prevRev)
        {
            var r = new AnnualReport { Year = year, Revenue = me.Revenue, Profit = me.Profit, PrevRevenue = prevRev, Valuation = me.Value, Rank = me.Rank };
            r.Cash = G.UnlimitedMoney ? 0 : G.Money; r.Debt = Credit.PlayerDebt();
            r.MarketShare = ry.MarketTotal > 0 ? me.Revenue / ry.MarketTotal : 0;
            r.Employees = Staff.Workers.Count();
            var released = new List<gameScript>();
            foreach (var g in G.AllGames)
            {
                if (!Calendar.IsOwn(g) || g.inDevelopment) continue;
                if (S.Tracks.TryGetValue(g.myID, out var t) && t.ReleaseWeek >= 0 && G.Now - t.ReleaseWeek <= 52 && G.Now - t.ReleaseWeek >= 0) released.Add(g);
            }
            r.Releases = released.Count;
            r.Hits = released.Count(g => g.reviewTotal >= 80);
            r.Flops = released.Count(g => g.reviewTotal > 0 && g.reviewTotal < 50);
            r.AvgReview = released.Count > 0 ? released.Average(g => (double)g.reviewTotal) : 0;
            var best = released.OrderByDescending(g => g.reviewTotal).FirstOrDefault();
            if (best) { r.BestGame = best.GetNameSimple(); r.BestReview = best.reviewTotal; }
            r.Rating = Credit.Name(X.Notch);
            var gh = X.GuideHist.LastOrDefault(); if (gh != null && gh.Year == year) r.GuidanceOutcome = gh.Outcome;
            r.Dividends = S.Own.LastDividendTotal;
            foreach (var n in S.News.Where(n => (n.Kind == News.Own || n.Kind == News.Subs) && G.Now - n.Week <= 52).Reverse().Take(6)) r.Highlights.Add(n.Text);
            X.Reports.Add(r);
            if (X.Reports.Count > 40) X.Reports.RemoveAt(0);
            double growth = prevRev > 0 ? r.Revenue / prevRev - 1 : 0;
            var d = Decisions.Push("annual_report", Loc.T($"Jahresbericht {year}", $"Annual report {year}"),
                Loc.T($"Umsatz (Konzern, ohne Hardware): {G.MoneyShort(r.Revenue)}" + (prevRev > 0 ? $" ({G.Pct(growth, 1, true)})" : "") + $"\nGewinn: {G.MoneyShort(r.Profit)}\nBranchenrang: {r.Rank} · Marktanteil {G.Pct(r.MarketShare, 1)}\nUnternehmenswert: {G.MoneyShort(r.Valuation)}\nVeröffentlichungen: {r.Releases} (Hits {r.Hits}, Flops {r.Flops})" + (r.BestGame.Length > 0 ? $"\nBestes Spiel: {r.BestGame} ({r.BestReview} %)" : "") + $"\nRating: {r.Rating}",
                      $"Group revenue (excl. hardware): {G.MoneyShort(r.Revenue)}" + (prevRev > 0 ? $" ({G.Pct(growth, 1, true)})" : "") + $"\nProfit: {G.MoneyShort(r.Profit)}\nIndustry rank: {r.Rank} · market share {G.Pct(r.MarketShare, 1)}\nCompany value: {G.MoneyShort(r.Valuation)}\nReleases: {r.Releases} (hits {r.Hits}, flops {r.Flops})" + (r.BestGame.Length > 0 ? $"\nBest game: {r.BestGame} ({r.BestReview}%)" : "") + $"\nRating: {r.Rating}"),
                Loc.T("Ganzen Bericht öffnen", "Open full report"), Loc.T("Schließen", "Close"));
            if (d != null) d.ExpireWeek = G.Now + 6;
        }
    }
}
