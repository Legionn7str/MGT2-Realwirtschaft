using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft
{
    /// <summary>
    /// Insolvenzen und Auktionen (seit 1.5). Im Spiel schließen Firmen einfach, wenn ihr Enddatum erreicht ist. Jetzt gilt:
    /// Gesunde Firmen (Gewinn, genug Geld) machen weiter. Angeschlagene Firmen sanieren sich manchmal in Eigenverwaltung
    /// und verkaufen dafür einzelne IPs. Sonst versteigert der Insolvenzverwalter über vier Wochen die ganze Firma und ihre
    /// IPs – du bietest gegen NPC-Firmen (wie THQ 2013: Saints Row an Deep Silver, Company of Heroes an Sega …).
    /// Erst wenn nichts mehr zu retten ist, wird die Firma geschlossen. Erlöse gehen an die Gläubiger, ein Rest an die
    /// Aktionäre – also auch an dich, wenn du Anteile hältst.
    /// </summary>
    public static class Auctions
    {
        static ModState S => State.S;
        static IndustryState I => State.S.X.Ind;
        public static bool On => Cfg.Auctions.Value && S != null && S.X != null && S.X.Ind != null && G.M && !G.M.multiplayer;
        static int _allowCloseId = -1;
        /// <summary>Name der Firma, deren Schließung gerade abgefangen wurde (unterdrückt die Meldung des Spiels).</summary>
        public static string SuppressRemoveNews;

        public static void RegisterHandlers()
        {
            Decisions.Register("auction_new", (d, o) => { if (o == 0) { try { UI.Windows.Industry.SetTab(6); UI.Windows.Industry.Open(); } catch { } } });
        }

        public static IEnumerable<Auction> Open => S?.X?.Ind == null ? Enumerable.Empty<Auction>() : I.Auctions.Where(a => a.Status == 0);

        /// <summary>Hook vor <c>publisherScript.CloseNpcStudio</c>: true = Spiel darf die Firma schließen.</summary>
        public static bool AllowClose(publisherScript p)
        {
            if (!On || !p) return true;
            if (_allowCloseId == p.myID) return true;
            try { SuppressRemoveNews = p.GetName(); } catch { }
            if (I.Auctions.Any(a => a.CompanyId == p.myID && a.Status == 0)) return false;
            try { Decide(p); }
            catch (Exception e) { Plugin.Err("Auctions.Decide", e); SuppressRemoveNews = null; return true; }
            return false;
        }

        static void Postpone(publisherScript p, int a, int b)
        {
            p.date_year_end = G.Year + UnityEngine.Random.Range(a, b + 1);
            p.date_month_end = UnityEngine.Random.Range(1, 13);
        }

        static void Decide(publisherScript p)
        {
            var c = Market.Get(p.myID);
            int post = I.Postponed.TryGetValue(p.myID, out var n) ? n : 0;
            bool healthy = c != null && c.LastYProfit > 0 && c.Cash > c.Debt * 0.5;
            if (c == null) healthy = p.stars >= 60 && G.Chance(0.5);
            if (healthy && post < 3 && G.Chance(0.75))
            {
                Postpone(p, 3, 9);
                I.Postponed[p.myID] = post + 1;
                return;
            }
            bool rescue = post < 3 && G.Chance(healthy ? 0.5 : 0.25);
            I.Postponed[p.myID] = post + 1;
            StartAuction(p, c, rescue);
        }

        // ===================================================================== Auktion anlegen
        static IEnumerable<gameScript> IpsOf(publisherScript p)
        {
            foreach (var g in G.AllGames)
                if (g.ownerID == p.myID && g.mainIP == g.myID && !g.schublade) yield return g;
        }

        static double IpValue(gameScript g)
        {
            long v = 0; try { v = g.GetIpWert(); } catch { }
            return Math.Max(0, v);
        }

        public static void StartAuction(publisherScript p, Company c, bool rescue)
        {
            var a = new Auction { Id = I.NextAuctionId++, CompanyId = p.myID, Name = p.GetName(), StartWeek = G.Now, EndWeek = G.Now + 4, Rescue = rescue };
            if (!rescue)
            {
                double fw = 0; try { fw = p.GetFirmenwert(); } catch { }
                double v = Math.Max(250000 * Econ.Cpi() / Econ.Cpi(2000), fw * 0.45);
                a.Lots.Add(new AuctionLot { Kind = 0, Name = Loc.T("Gesamte Firma (Studio, Personal, alle IPs)", "Entire company (studio, staff, all IPs)"), Value = v, Reserve = v * 0.25, Bid = v * 0.25 });
            }
            var ips = IpsOf(p).Select(g => new KeyValuePair<gameScript, double>(g, IpValue(g))).Where(x => x.Value > 0).OrderByDescending(x => x.Value).Take(rescue ? 2 : 8).ToList();
            foreach (var kv in ips)
            {
                double v = kv.Value;
                a.Lots.Add(new AuctionLot { Kind = 1, GameId = kv.Key.myID, Name = kv.Key.GetNameSimple(), Value = v, Reserve = v * 0.3, Bid = v * 0.3 });
            }
            if (a.Lots.Count == 0)
            {
                // Nichts zu versteigern: gleich schließen bzw. weitermachen
                if (rescue) { Postpone(p, 4, 8); return; }
                Close(p);
                return;
            }
            foreach (var lot in a.Lots) PickBidders(a, lot, p);
            I.Auctions.Add(a);
            if (I.Auctions.Count > 80) I.Auctions.RemoveAt(0);
            bool mine = c != null && c.Held(G.PlayerId) > 0;
            string lots = string.Join(", ", a.Lots.Take(5).Select(l => l.Kind == 0 ? Loc.T("die ganze Firma", "the whole company") : "„" + l.Name + "“"));
            string head = rescue
                ? Loc.T($"{a.Name} saniert sich in Eigenverwaltung und verkauft dafür IPs: {lots}.", $"{a.Name} restructures under court protection and sells IPs: {lots}.")
                : Loc.T($"{a.Name} ist insolvent. Der Insolvenzverwalter versteigert {lots}.", $"{a.Name} is insolvent. The administrator auctions {lots}.");
            News.Add(head, News.Market, p.myID, true);
            var d = Decisions.Push("auction_new", Loc.T($"Insolvenzauktion: {a.Name}", $"Insolvency auction: {a.Name}"),
                head + Loc.T($"\n\nDie Auktion läuft vier Wochen. Du kannst ein Höchstgebot hinterlegen – es wird automatisch nur so weit erhöht, wie nötig. Bezahlt wird erst bei Zuschlag." + (mine ? "\n\nDu hältst Aktien der Firma." : ""),
                             $"\n\nThe auction runs four weeks. You can set a maximum bid – it is only raised as far as needed. You only pay if you win." + (mine ? "\n\nYou hold shares in the company." : "")),
                Loc.T("Ansehen", "View"), Loc.T("Später", "Later"));
            if (d != null) d.ExpireWeek = a.EndWeek;
        }

        static void PickBidders(Auction a, AuctionLot lot, publisherScript seller)
        {
            var ip = lot.Kind == 1 ? G.Game(lot.GameId) : null;
            var cands = new List<KeyValuePair<int, double>>();
            foreach (var p in G.Publishers)
            {
                if (!p.isUnlocked || p.isPlayer || p.myID == G.PlayerId || p.myID == seller.myID || G.IsClosed(p) || G.IsMySub(p)) continue;
                if (!p.developer && !p.publisher) continue;
                var c = Market.Get(p.myID);
                double cash = c != null ? c.Cash : p.stars * 2e5;
                if (c != null && c.ParentId >= 0) { var par = Market.Get(c.ParentId); if (par != null && !par.IsPlayer) cash = Math.Max(cash, par.Cash); }
                double fit = 1;
                if (ip && p.fanGenre == ip.maingenre) fit += 0.25;
                if (lot.Kind == 0 && p.publisher) fit += 0.1;
                double max = lot.Value * G.Rand(0.45, 1.2) * fit * (0.7 + p.stars / 200.0);
                max = Math.Min(max, cash * 0.45);
                if (max < lot.Reserve * 1.02) continue;
                cands.Add(new KeyValuePair<int, double>(p.myID, max));
            }
            foreach (var kv in cands.OrderByDescending(x => x.Value * G.Rand(0.8, 1.2)).Take(3))
            {
                lot.Bidders.Add(kv.Key);
                lot.NpcMax[kv.Key] = kv.Value;
            }
        }

        // ===================================================================== Gebote
        public static double MinNext(AuctionLot l) => l.BidderId < 0 ? l.Reserve : l.Bid + Inc(l);
        static double Inc(AuctionLot l) => Math.Max(l.Reserve * 0.05, l.Bid * 0.06);

        /// <summary>Höchstgebot des Spielers hinterlegen; sofort mitbieten, wenn nötig.</summary>
        public static string SetMax(Auction a, AuctionLot l, double max)
        {
            if (a == null || l == null || a.Status != 0 || l.Status != 0) return Loc.T("Das Los ist nicht mehr offen.", "The lot is no longer open.");
            if (max < MinNext(l) && l.BidderId != G.PlayerId) return Loc.T($"Das Mindestgebot liegt bei {G.MoneyShort(MinNext(l))}.", $"The minimum bid is {G.MoneyShort(MinNext(l))}.");
            if (!G.CanPay(Math.Min(max, MinNext(l)))) return Loc.T("Du könntest das nicht bezahlen.", "You couldn't pay for that.");
            l.PlayerMax = max;
            if (l.BidderId != G.PlayerId) { l.Bid = l.BidderId < 0 ? l.Reserve : Math.Min(max, l.Bid + Inc(l)); l.BidderId = G.PlayerId; }
            return null;
        }

        static void Round(AuctionLot l)
        {
            for (int step = 0; step < 6; step++)
            {
                double need = MinNext(l);
                var rivals = new List<KeyValuePair<int, double>>();
                foreach (var kv in l.NpcMax) if (kv.Key != l.BidderId && kv.Value >= need) rivals.Add(kv);
                if (l.BidderId != G.PlayerId && l.PlayerMax >= need) rivals.Add(new KeyValuePair<int, double>(G.PlayerId, l.PlayerMax));
                if (rivals.Count == 0) return;
                var pick = rivals.OrderByDescending(x => x.Value * G.Rand(0.9, 1.1)).First();
                l.Bid = Math.Min(pick.Value, need);
                l.BidderId = pick.Key;
            }
        }

        // ===================================================================== Woche
        public static void Weekly()
        {
            if (!On) return;
            foreach (var a in I.Auctions.Where(x => x.Status == 0).ToList())
            {
                var p = G.Pub(a.CompanyId);
                if (!p) { a.Status = 1; a.Outcome = Loc.T("Firma verschwunden", "Company gone"); continue; }
                foreach (var l in a.Lots.Where(x => x.Status == 0)) Round(l);
                a.Round++;
                if (G.Now >= a.EndWeek) { try { Resolve(a, p); } catch (Exception e) { Plugin.Err("Auctions.Resolve", e); a.Status = 1; } }
            }
        }

        static int Fallback(AuctionLot l, double minPrice, out double price)
        {
            price = 0;
            var best = l.NpcMax.Where(kv => kv.Value >= minPrice).OrderByDescending(kv => kv.Value).FirstOrDefault();
            if (best.Key == 0 && best.Value <= 0) return -1;
            price = Math.Max(minPrice, l.Reserve);
            return best.Key;
        }

        static void Resolve(Auction a, publisherScript p)
        {
            var c = Market.Get(p.myID);
            var log = new List<string>();
            bool companySold = false;
            foreach (var l in a.Lots)
            {
                if (l.Status != 0) continue;
                if (companySold) { l.Status = 2; continue; }
                if (l.BidderId < 0) { l.Status = 2; continue; }
                int winner = l.BidderId; double price = l.Bid;
                if (winner == G.PlayerId && !G.CanPay(price))
                {
                    double fee = price * 0.05 * Departments.PenaltyFactor();
                    G.Pay(fee, Book.Legal, "auction.default");
                    News.Add(Loc.T($"Du konntest dein Gebot für „{l.Name}“ nicht bezahlen – {G.MoneyShort(fee)} Strafgebühr.", $"You couldn't pay your bid for \"{l.Name}\" – {G.MoneyShort(fee)} penalty."), News.Own, G.PlayerId, true);
                    winner = Fallback(l, l.Reserve, out price);
                    if (winner < 0) { l.Status = 2; continue; }
                }
                l.Status = 1; l.BidderId = winner; l.Bid = price;
                a.Proceeds += price;
                if (c != null) c.Cash += price;
                if (l.Kind == 0)
                {
                    companySold = true;
                    SellCompany(a, p, c, winner, price);
                    log.Add(Loc.T($"Firma an {Who(winner)} ({G.MoneyShort(price)})", $"company to {Who(winner)} ({G.MoneyShort(price)})"));
                }
                else
                {
                    var ip = G.Game(l.GameId);
                    if (!ip) continue;
                    if (winner == G.PlayerId) { G.PayGame(price, 31, "auction.ip"); }
                    else { var ac = Market.Get(winner); if (ac != null) { ac.Cash -= price; if (ac.Cash < 0) { ac.Debt += -ac.Cash; ac.Cash = 0; } } }
                    TransferIp(ip.mainIP >= 0 ? ip.mainIP : ip.myID, winner);
                    log.Add($"„{l.Name}“ → {Who(winner)} ({G.MoneyShort(price)})");
                    if (winner == G.PlayerId) News.Add(Loc.T($"Zuschlag: Die IP „{l.Name}“ gehört jetzt dir ({G.MoneyShort(price)}).", $"Sold: the IP \"{l.Name}\" is now yours ({G.MoneyShort(price)})."), News.Own, G.PlayerId, true);
                }
            }
            // Unverkaufte IPs gehen in den IP-Handel des Spiels
            foreach (var l in a.Lots.Where(x => x.Kind == 1 && x.Status == 2 && !companySold))
            {
                var ip = G.Game(l.GameId);
                if (ip && ip.ownerID == p.myID) ip.ipToSell = true;
            }
            string sum = log.Count > 0 ? string.Join("; ", log) : Loc.T("keine Gebote", "no bids");
            if (companySold) { a.Status = 1; }
            else if (a.Rescue)
            {
                a.Status = 2;
                Postpone(p, 5, 10);
                if (c != null)
                {
                    // Gläubiger tauschen Forderungen gegen Anteile – die alten Aktionäre gehen leer aus
                    double debt = c.Debt;
                    Market.ApplyDealTo(c, null, 1, 0, true);
                    c.Cash = Math.Max(0, a.Proceeds - debt * 0.3); c.Debt = debt * 0.3;
                    if (c.MyCost > 0) c.MyCost = 0;
                }
                News.Add(Loc.T($"{a.Name} hat sich saniert und macht weiter ({sum}).", $"{a.Name} has restructured and carries on ({sum})."), News.Market, p.myID, true);
            }
            else
            {
                a.Status = 1;
                News.Add(Loc.T($"Insolvenz {a.Name} abgeschlossen: {sum}. Die Firma wird geschlossen.", $"{a.Name} insolvency completed: {sum}. The company closes."), News.Market, p.myID, true);
                Close(p);
            }
            a.Outcome = sum;
            G.InvalidateCaches();
        }

        static string Who(int id) => id == G.PlayerId ? G.CompanyName : G.PubName(id);

        static void SellCompany(Auction a, publisherScript p, Company c, int winner, double price)
        {
            if (winner == G.PlayerId)
            {
                G.PayGame(price, 28, "auction.company");
                Market.MakeSubsidiary(p);
                try { Subsidiaries.EnsureSub(p.myID); } catch { }
                p.date_year_end = 0; p.date_month_end = 0;
                if (c != null)
                {
                    long mine = c.Held(G.PlayerId);
                    if (mine > 0 && c.MyCost > 0) Taxes.AddGain(-c.MyCost);
                    c.Holders.Clear(); c.Holders[G.PlayerId] = c.Shares;
                    c.MyCost = price; c.Debt = 0; c.Cash = 0;
                    if (c.Listed) { c.Listed = false; c.Delisted = true; c.DelistedWeek = G.Now; c.DelistReason = "acq:" + G.PlayerId; }
                }
                News.Add(Loc.T($"Zuschlag: {a.Name} gehört jetzt als Tochterfirma dir ({G.MoneyShort(price)}).", $"Sold: {a.Name} is now your subsidiary ({G.MoneyShort(price)})."), News.Own, G.PlayerId, true);
                G.Sound(40);
                return;
            }
            var acq = Market.Get(winner);
            if (c != null)
            {
                Market.ApplyDealTo(c, null, 1, 0, true);
                c.Holders.Clear(); c.Holders[winner] = c.Shares;
                c.ParentId = winner; c.Debt = 0; c.Cash = 0; c.DelistReason = "acq:" + winner;
            }
            if (acq != null) { acq.Cash -= price; if (acq.Cash < 0) { acq.Debt += -acq.Cash; acq.Cash = 0; } }
            Postpone(p, 6, 15);
            News.Add(Loc.T($"{G.PubName(winner)} übernimmt {a.Name} aus der Insolvenz ({G.MoneyShort(price)}).", $"{G.PubName(winner)} acquires {a.Name} out of insolvency ({G.MoneyShort(price)})."), News.Market, winner, true);
        }

        /// <summary>Alle Spiele einer IP gehen an den neuen Rechteinhaber.</summary>
        public static void TransferIp(int mainIp, int newOwner)
        {
            foreach (var g in G.AllGames)
            {
                if (g.mainIP != mainIp && g.myID != mainIp) continue;
                g.ownerID = newOwner; g.ownerS_ = null; g.ipToSell = false;
            }
            try { G.Games.FindGames(); } catch { }
            G.InvalidateCaches();
        }

        static void Close(publisherScript p)
        {
            _allowCloseId = p.myID;
            try
            {
                p.CloseNpcStudio();
                SuppressRemoveNews = null;
                try { G.Gui.CreateTopNewsRemovePublisher(p.GetName(), p.GetLogo()); } catch { }
            }
            finally { _allowCloseId = -1; }
            G.InvalidateCaches();
        }
    }
}
