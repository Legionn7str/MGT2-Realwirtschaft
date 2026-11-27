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

        static double LastYearIncome()
        {
            double r = 0; try { for (int i = 50; i < 100; i++) r += G.M.finanzenJahrLast[i]; } catch { }
            return r;
        }

        public static double GroupRevenue(out double own, out double subs)
        {
            own = LastYearIncome(); subs = 0;
            foreach (var p in Subsidiaries.MySubs) { var c = Market.Get(p.myID); if (c != null) subs += c.LastYRev; }
            return own + subs;
        }

        /// <summary>Im Januar nach dem Jahresabschluss der Schattenbilanzen.</summary>
        public static void YearStart()
        {
            if (S == null) return;
            double prevRev = X.LastYearRevenue;
            double own = LastYearIncome();
            X.PrevYearRevenue = X.LastYearRevenue; X.LastYearRevenue = own;
            if (!Cfg.Ranking.Value) return;
            int year = G.Year - 1;
            var entries = new List<RankEntry>();
            foreach (var c in Market.Active)
            {
                if (c.IsPlayer || c.ParentId >= 0 || G.IsMySub(G.Pub(c.Id)) || c.LastYRev <= 0) continue;
                entries.Add(new RankEntry { Id = c.Id, Name = Market.NameOf(c), Revenue = c.LastYRev, Profit = c.LastYProfit, Value = c.Listed ? c.MarketCap : c.PrivateValue });
            }
            double group = GroupRevenue(out _, out _);
            long prof = 0; try { prof = G.M.finanzenJahrLast_GetGewinn(); } catch { }
            var me = new RankEntry { Id = G.PlayerId, Name = G.CompanyName, Revenue = group, Profit = prof, Value = Market.PlayerValuation(), IsPlayer = true };
            entries.Add(me);
            entries = entries.OrderByDescending(e => e.Revenue).ToList();
            var prev = X.Rankings.LastOrDefault();
            for (int i = 0; i < entries.Count; i++)
            {
                entries[i].Rank = i + 1;
                var pe = prev?.Top.FirstOrDefault(x => x.Id == entries[i].Id) ?? (prev?.Player != null && prev.Player.Id == entries[i].Id ? prev.Player : null);
                entries[i].PrevRank = pe != null ? pe.Rank : -1;
            }
            var ry = new RankYear { Year = year, MarketTotal = entries.Sum(e => e.Revenue), Top = entries.Take(25).ToList(), Player = me };
            X.Rankings.Add(ry);
            if (X.Rankings.Count > 40) X.Rankings.RemoveAt(0);
            string top3 = string.Join(", ", entries.Take(3).Select(e => $"{e.Rank}. {e.Name} ({G.MoneyShort(e.Revenue)})"));
            string move = me.PrevRank > 0 ? (me.PrevRank > me.Rank ? $" (+{me.PrevRank - me.Rank})" : me.PrevRank < me.Rank ? $" (−{me.Rank - me.PrevRank})" : " (±0)") : "";
            News.Add(Loc.T($"Branchenranking {year}: {top3}. {G.CompanyName} auf Platz {me.Rank}{move}.", $"Industry ranking {year}: {top3}. {G.CompanyName} ranks #{me.Rank}{move}."), News.Market, -1, true);
            BuildReport(year, me, ry, prevRev);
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
                Loc.T($"Umsatz (Konzern): {G.MoneyShort(r.Revenue)}" + (prevRev > 0 ? $" ({G.Pct(growth, 1, true)})" : "") + $"\nGewinn: {G.MoneyShort(r.Profit)}\nBranchenrang: {r.Rank} · Marktanteil {G.Pct(r.MarketShare, 1)}\nUnternehmenswert: {G.MoneyShort(r.Valuation)}\nVeröffentlichungen: {r.Releases} (Hits {r.Hits}, Flops {r.Flops})" + (r.BestGame.Length > 0 ? $"\nBestes Spiel: {r.BestGame} ({r.BestReview} %)" : "") + $"\nRating: {r.Rating}",
                      $"Group revenue: {G.MoneyShort(r.Revenue)}" + (prevRev > 0 ? $" ({G.Pct(growth, 1, true)})" : "") + $"\nProfit: {G.MoneyShort(r.Profit)}\nIndustry rank: {r.Rank} · market share {G.Pct(r.MarketShare, 1)}\nCompany value: {G.MoneyShort(r.Valuation)}\nReleases: {r.Releases} (hits {r.Hits}, flops {r.Flops})" + (r.BestGame.Length > 0 ? $"\nBest game: {r.BestGame} ({r.BestReview}%)" : "") + $"\nRating: {r.Rating}"),
                Loc.T("Ganzen Bericht öffnen", "Open full report"), Loc.T("Schließen", "Close"));
            if (d != null) d.ExpireWeek = G.Now + 6;
        }
    }
}
