using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Leerverkäufe (seit 1.8): geliehene Aktien verkaufen und später günstiger zurückkaufen. Leihgebühr nach Größe der Firma
    /// und Anteil der leerverkauften Aktien, Dividendenausgleich, Nachschuss ab +50 %, Zwangseindeckung ab +150 % und
    /// Short Squeeze bei hohem Leerverkaufsanteil und guten Nachrichten. Geht die Firma pleite, bleibt der Erlös.
    /// </summary>
    public static class ShortSelling
    {
        public static bool On { get { try { return Cfg.ShortSelling.Value && Cfg.StockMarket.Value && G.M && !G.M.multiplayer; } catch { return false; } } }
        static List<ShortPos> L { get { var x = State.S?.X; if (x == null) return new List<ShortPos>(); if (x.Shorts == null) x.Shorts = new List<ShortPos>(); return x.Shorts; } }
        public static List<ShortPos> Positions => L;

        public static void RegisterHandlers() { Decisions.Register("short_margin", OnMargin); }

        public static long ShortedShares(Company c) => L.Where(p => p.CompanyId == c.Id).Sum(p => p.Shares);
        static double Liquid(Company c) => Math.Max(1.0, c.Held(Holders.FreeFloat) + c.Held(Holders.Institutions));
        public static double ShortInterest(Company c) => ShortedShares(c) / Liquid(c);
        public static long Borrowable(Company c) => Math.Max(0, (long)(Liquid(c) * 0.25) - ShortedShares(c));

        public static double FeeRate(Company c)
        {
            double cap = c.MarketCap / Math.Max(0.2, Econ.Cpi());
            double b = cap > 5e9 ? 0.01 : cap > 1e9 ? 0.02 : cap > 2e8 ? 0.04 : 0.08;
            return b + ShortInterest(c) * 0.3;
        }

        public static string CanShort(Company c)
        {
            if (!On) return Loc.T("Leerverkäufe sind in diesem Spielstand aus.", "Short selling is off in this save.");
            if (c == null || !c.Listed || c.Delisted || c.Closed) return Loc.T("Nur börsennotierte Firmen.", "Listed companies only.");
            if (c.IsPlayer) return Loc.T("Eigene Aktien kannst du nicht leerverkaufen.", "You can't short your own shares.");
            if (c.Stake(G.PlayerId) >= 0.25) return Loc.T("Bei einer Beteiligung ab 25 % sind Leerverkäufe unzulässig.", "Not allowed with a stake of 25% or more.");
            try { var p = G.Pub(c.Id); if (p && (G.IsMySub(p) || p.IsTochterfirma())) return Loc.T("Nicht bei Tochterfirmen.", "Not for subsidiaries."); } catch { }
            if (Borrowable(c) <= 0) return Loc.T("Keine Aktien mehr leihbar.", "No more shares to borrow.");
            return null;
        }

        public static ShortPos Of(Company c) => L.FirstOrDefault(p => p.CompanyId == c.Id);

        public static string Open(Company c, long shares)
        {
            string why = CanShort(c); if (why != null) return why;
            shares = Math.Min(shares, Borrowable(c));
            if (shares <= 0) return Loc.T("Keine Aktien leihbar.", "No shares to borrow.");
            double proceeds = Market.QuoteSell(c, shares, out double fee);
            if (!G.CanPay(proceeds * 0.5 + fee)) return Loc.T($"Als Sicherheit brauchst du mindestens {G.MoneyShort(proceeds * 0.5)} auf dem Konto.", $"You need at least {G.MoneyShort(proceeds * 0.5)} in the account as collateral.");
            double impact = Market.Impact(c, shares);
            G.CapitalFlow(proceeds, Loc.T("Leerverkauf", "Short sale"));
            G.Pay(fee, Book.Fees, "trade.fee");
            c.Price *= 1 - impact * 0.5; c.PendingShock += impact * 0.2;
            var p = Of(c);
            if (p == null) L.Add(p = new ShortPos { Id = State.S.X.NextShortId++, CompanyId = c.Id, OpenWeek = G.Now });
            p.Shares += shares; p.Proceeds += proceeds;
            p.EntryPrice = p.Proceeds / Math.Max(1, p.Shares);
            p.FeeRate = FeeRate(c);
            News.Add(Loc.T($"{G.CompanyName} verkauft {shares:N0} Aktien von {Market.NameOf(c)} leer.", $"{G.CompanyName} shorts {shares:N0} shares of {Market.NameOf(c)}."), News.Market, c.Id);
            return null;
        }

        public static string Cover(ShortPos p, long shares, bool forced = false)
        {
            var c = Market.Get(p.CompanyId); if (c == null) { L.Remove(p); return null; }
            shares = Math.Min(shares, p.Shares); if (shares <= 0) return null;
            double cost = Market.QuoteBuy(c, shares, out double fee);
            if (!forced && !G.CanPay(cost + fee)) return Loc.T($"Zum Eindecken fehlen dir {G.MoneyShort(cost + fee - G.Money)}.", $"You are {G.MoneyShort(cost + fee - G.Money)} short of covering.");
            double impact = Market.Impact(c, shares);
            double part = p.Proceeds * shares / Math.Max(1, p.Shares);
            G.CapitalFlow(-cost, Loc.T("Eindeckung", "Short cover"));
            G.Pay(fee, Book.Fees, "trade.fee");
            Taxes.AddGain(part - cost);
            c.Price *= 1 + impact * 0.5; c.PendingShock -= impact * 0.2;
            p.Shares -= shares; p.Proceeds -= part;
            if (p.Shares <= 0) L.Remove(p);
            News.Add(Loc.T($"{G.CompanyName} deckt {shares:N0} Aktien von {Market.NameOf(c)} ein" + (forced ? " (Zwangseindeckung)" : "") + $": Ergebnis {G.MoneyShort(part - cost)}.",
                           $"{G.CompanyName} covers {shares:N0} shares of {Market.NameOf(c)}" + (forced ? " (forced)" : "") + $": result {G.MoneyShort(part - cost)}."), News.Market, c.Id, forced);
            return null;
        }

        public static double Pnl(ShortPos p) { var c = Market.Get(p.CompanyId); return c == null ? 0 : p.Proceeds - p.Shares * c.Price - p.FeesPaid; }

        public static void Weekly()
        {
            if (State.S == null) return;
            foreach (var p in L.ToList())
            {
                var c = Market.Get(p.CompanyId);
                if (c == null) { L.Remove(p); continue; }
                if (c.Closed)
                {
                    Taxes.AddGain(p.Proceeds);
                    News.Add(Loc.T($"{Market.NameOf(c)} ist pleite – dein Leerverkauf bringt den vollen Erlös von {G.MoneyShort(p.Proceeds)}.", $"{Market.NameOf(c)} is bankrupt – your short keeps the full proceeds of {G.MoneyShort(p.Proceeds)}."), News.Market, c.Id, true);
                    L.Remove(p); continue;
                }
                if (!c.Listed || c.Delisted) { Cover(p, p.Shares, true); continue; }
                double ratio = c.Price / Math.Max(0.0001, p.EntryPrice);
                if (ratio >= 2.5) { Cover(p, p.Shares, true); continue; }
                if (ratio >= 1.5 && !p.MarginWarned && !State.S.Decisions.Any(d => d.Type == "short_margin" && d.A == p.Id))
                {
                    p.MarginWarned = true;
                    double margin = p.Shares * c.Price * 0.02;
                    var d = Decisions.Push("short_margin", Loc.T("Nachschuss gefordert", "Margin call"),
                        Loc.T($"Die Aktie von {Market.NameOf(c)} steht {G.Pct(ratio - 1, 0)} über deinem Einstieg. Dein Broker verlangt mehr Sicherheit für den Leerverkauf ({p.Shares:N0} Aktien, offener Verlust {G.MoneyShort(-Pnl(p))}).",
                              $"{Market.NameOf(c)} trades {G.Pct(ratio - 1, 0)} above your entry. Your broker wants more collateral for the short ({p.Shares:N0} shares, open loss {G.MoneyShort(-Pnl(p))})."),
                        Loc.T($"Nachschuss leisten (Gebühr {G.MoneyShort(margin)})", $"Post collateral (fee {G.MoneyShort(margin)})"),
                        Loc.T("Position schließen", "Close the position"));
                    d.A = p.Id; d.X = margin; d.ExpireWeek = G.Now + 2;
                }
                else if (ratio < 1.3) p.MarginWarned = false;
                // Short Squeeze
                double wk = c.PrevPrice > 0 ? c.Price / c.PrevPrice - 1 : 0;
                if (ShortInterest(c) > 0.08 && wk > 0.06 && G.Chance(0.25))
                {
                    c.PendingShock += G.Rand(0.15, 0.4);
                    News.Add(Loc.T($"Short Squeeze bei {Market.NameOf(c)}: Leerverkäufer müssen sich eindecken, der Kurs springt.", $"Short squeeze at {Market.NameOf(c)}: short sellers scramble to cover, the price jumps."), News.Market, c.Id, true);
                }
            }
        }

        public static void Monthly()
        {
            if (State.S == null) return;
            double fees = 0, divs = 0;
            foreach (var p in L)
            {
                var c = Market.Get(p.CompanyId); if (c == null) continue;
                p.FeeRate = FeeRate(c);
                double f = p.Shares * c.Price * p.FeeRate / 12.0;
                double dv = c.DPS > 0 ? p.Shares * c.DPS / 12.0 : 0;
                p.FeesPaid += f + dv; fees += f; divs += dv;
            }
            if (fees > 0) G.Pay(fees, Book.Fees, "short.fee");
            if (divs > 0) G.Pay(divs, Book.Fees, "short.dividend");
        }

        static void OnMargin(Decision d, int opt)
        {
            var p = L.FirstOrDefault(x => x.Id == d.A); if (p == null) return;
            if (opt == 0) { G.Pay(d.X, Book.Fees, "short.margin"); p.FeesPaid += d.X; }
            else Cover(p, p.Shares, true);
        }
    }

    /// <summary>
    /// Tochterfirmen an die Börse bringen (seit 1.8): Anteile einer Tochter platzieren (10–49 %, die Mehrheit bleibt),
    /// später weitere Anteile verkaufen. Minderheitsaktionäre erhalten jeden Monat ihren Anteil am Gewinn, den die Tochter
    /// an dich abführt.
    /// </summary>
    public static class SubIpo
    {
        public static bool On { get { try { return Cfg.SubIpo.Value && Cfg.StockMarket.Value && G.M && !G.M.multiplayer; } catch { return false; } } }

        public static IEnumerable<publisherScript> Subs()
        {
            foreach (var p in G.Publishers) if (G.IsMySub(p) && Market.Get(p.myID) != null) yield return p;
        }

        public static double PricePerShare(Company c, publisherScript p) => Market.Valuation(c, p) / Math.Max(1, c.Shares);

        public static string Ipo(publisherScript p, double pct)
        {
            if (!On) return Loc.T("Der Tochter-Börsengang ist in diesem Spielstand aus.", "Subsidiary IPOs are off in this save.");
            var c = Market.Get(p.myID); if (c == null) return "?";
            if (c.Listed && !c.Delisted) return Loc.T("Die Tochter ist schon börsennotiert.", "The subsidiary is already listed.");
            if (G.YearF < 1980) return Loc.T("Börsengänge von Spielefirmen gibt es erst ab 1980.", "Game company IPOs only start in 1980.");
            long held = c.Held(G.PlayerId);
            if (held < c.Shares * 0.5) return Loc.T("Du hältst nicht die Mehrheit.", "You don't hold the majority.");
            pct = G.Clamp(pct, 0.1, 0.49);
            long sell = Math.Min((long)(c.Shares * pct), held - c.Shares / 2 - 1);
            if (sell <= 0) return Loc.T("Zu wenige Anteile.", "Too few shares.");
            double pre = PricePerShare(c, p);
            double ipoPrice = pre * G.Rand(0.85, 0.95);
            c.Delisted = false; c.Closed = false;
            Market.List(c, p, true);
            double gross = sell * ipoPrice, fee = gross * 0.06;
            double costPart = c.MyCost * sell / Math.Max(1, held);
            c.MyCost -= costPart;
            c.AddHolding(G.PlayerId, -sell);
            c.AddHolding(Holders.FreeFloat, (long)(sell * 0.6));
            c.AddHolding(Holders.Institutions, sell - (long)(sell * 0.6));
            G.CapitalFlow(gross, Loc.T("Börsengang Tochter", "Subsidiary IPO"));
            G.Pay(fee, Book.Fees, "ipo.sub");
            Taxes.AddGain(gross - fee - costPart);
            c.Price = ipoPrice * (1 + G.Rand(-0.05, 0.2) + State.S.Market.Mood * 0.1);
            c.PrevPrice = c.Price; c.YearOpenPrice = c.Price; c.High52 = c.Price; c.Low52 = c.Price;
            c.HistW.Clear(); c.HistW.Add((float)c.Price);
            c.ViaStock = true;
            c.SubUmsatzSeen = p.tf_umsatz_allTime;
            News.Add(Loc.T($"Börsengang: {G.CompanyName} bringt die Tochter {Market.NameOf(c)} an die {c.Exchange} ({c.Ticker}) und platziert {G.Pct((double)sell / c.Shares, 0)} für {G.MoneyShort(gross)}.",
                           $"IPO: {G.CompanyName} takes its subsidiary {Market.NameOf(c)} public on {c.Exchange} ({c.Ticker}), placing {G.Pct((double)sell / c.Shares, 0)} for {G.MoneyShort(gross)}."), News.Own, c.Id, true);
            return null;
        }

        /// <summary>Weitere Anteile über die Börse platzieren. Unter 50 % wird die Tochter eigenständig.</summary>
        public static string Place(Company c, double pctOfTotal)
        {
            if (c == null || !c.Listed) return "?";
            long sh = Math.Min((long)(c.Shares * pctOfTotal), c.Held(G.PlayerId));
            if (sh <= 0) return Loc.T("Zu wenige Anteile.", "Too few shares.");
            return Market.Sell(c, sh);
        }

        public static void Monthly()
        {
            if (!On || State.S == null) return;
            double total = 0;
            foreach (var p in Subs().ToList())
            {
                var c = Market.Get(p.myID); if (c == null || !c.Listed) continue;
                if (c.SubUmsatzSeen < 0) { c.SubUmsatzSeen = p.tf_umsatz_allTime; continue; }
                long delta = p.tf_umsatz_allTime - c.SubUmsatzSeen;
                c.SubUmsatzSeen = p.tf_umsatz_allTime;
                double minority = 1 - c.Stake(G.PlayerId);
                if (delta <= 0 || minority <= 0.001) continue;
                double pay = delta * minority;
                c.Cash += pay; c.MinorityPaid += pay; total += pay;
            }
            if (total > 0) G.Pay(total, Book.RevenueSharePaid, "sub.minority");
        }
    }
}
