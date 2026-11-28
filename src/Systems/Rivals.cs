using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Aktivere Rivalen: Nach dem Ende der historischen Daten (2026) kaufen große NPC-Konzerne kleinere Firmen.
    /// Die Häufigkeit folgt der Börsenstimmung und den Zinsen (Konsolidierungswellen bei billigem Geld).
    /// Hältst du Anteile am Ziel, kannst du andienen oder ein Gegenangebot abgeben (Bietergefecht).
    /// Außerdem kommen gelegentlich Kaufangebote für deine Tochterfirmen.
    /// </summary>
    public static class Rivals
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;

        public static void RegisterHandlers()
        {
            Decisions.Register("rival_bid", OnBidDecision);
            Decisions.Register("rival_subbid", OnSubBidDecision);
        }

        static IEnumerable<Company> Acquirers() => Market.Active.Where(c => !c.IsPlayer && c.ParentId < 0 && !G.IsMySub(G.Pub(c.Id)) && c.PrivateValue > 0).OrderByDescending(c => c.PrivateValue).Take(12);

        public static void Monthly()
        {
            if (S == null || !Cfg.Rivals.Value || !Cfg.StockMarket.Value) return;
            if (G.Year >= 2026)
            {
                double rate = Market.InterestRate(G.YearF);
                double intensity = G.Clamp(1 + S.Market.Mood * 0.6 + (0.06 - rate) * 8, 0.3, 2.5);
                if (G.Chance(2.0 * intensity / 12)) TryDeal();
            }
            if (G.Month == 6 || G.Month == 11) TrySubOffer();
        }

        static void TryDeal()
        {
            var acqs = Acquirers().ToList();
            if (acqs.Count == 0) return;
            var acq = acqs[UnityEngine.Random.Range(0, acqs.Count)];
            double ebitda = Math.Max(0, acq.ProfitTTM);
            double capacity = acq.Cash + ebitda * 3;
            var targets = Market.Active.Where(t => t != acq && !t.IsPlayer && t.ParentId < 0 && !G.IsMySub(G.Pub(t.Id)) && t.Stake(G.PlayerId) < 0.5
                                                   && t.PrivateValue > acq.PrivateValue * 0.02 && t.PrivateValue < acq.PrivateValue * 0.3 && t.PrivateValue * 1.35 < capacity).ToList();
            if (targets.Count == 0) return;
            var t0 = targets[UnityEngine.Random.Range(0, targets.Count)];
            double premium = G.Rand(0.25, 0.45);
            double px = (t0.Listed ? t0.Price : t0.Fair) * (1 + premium);
            double mine = t0.Stake(G.PlayerId);
            string line = $"{G.Year}: {Market.NameOf(acq)} → {Market.NameOf(t0)} ({G.MoneyShort(px * t0.Shares)})";
            if (mine >= 0.03)
            {
                var d = Decisions.Push("rival_bid", Loc.T($"Übernahmeangebot für {Market.NameOf(t0)}", $"Takeover bid for {Market.NameOf(t0)}"),
                    Loc.T($"{Market.NameOf(acq)} bietet {G.Price(px)} je Aktie für {Market.NameOf(t0)} ({G.Pct(premium, 0)} Prämie, insgesamt {G.MoneyShort(px * t0.Shares)}). Du hältst {G.Pct(mine)}.\n\nMit einem Gegenangebot (+10 %) versuchst du, die Firma selbst zu übernehmen.",
                          $"{Market.NameOf(acq)} bids {G.Price(px)} per share for {Market.NameOf(t0)} ({G.Pct(premium, 0)} premium, {G.MoneyShort(px * t0.Shares)} in total). You hold {G.Pct(mine)}.\n\nWith a counter-offer (+10%) you try to take over the company yourself."),
                    Loc.T("Aktien andienen", "Tender shares"),
                    Loc.T($"Gegenangebot: {G.Price(px * 1.1)} je Aktie", $"Counter-offer: {G.Price(px * 1.1)} per share"),
                    Loc.T("Nichts tun (Übernahme läuft weiter)", "Do nothing (takeover proceeds)"));
                if (d != null) { d.A = t0.Id; d.B = acq.Id; d.X = premium; d.Y = px; d.ExpireWeek = G.Now + 3; }
                return;
            }
            Market.ApplyDealTo(t0, acq, 0, premium, false);
            X.DealLog.Add(line); if (X.DealLog.Count > 60) X.DealLog.RemoveAt(0);
        }

        static void OnBidDecision(Decision d, int opt)
        {
            var t = Market.Get(d.A); var acq = Market.Get(d.B);
            if (t == null || acq == null || t.Closed || t.ParentId >= 0) return;
            if (opt == 1)
            {
                double myPx = d.Y * 1.1;
                var r = Market.Tender(t, myPx, true, true);
                if (r.Success)
                {
                    // Der Rivale erhöht vielleicht noch einmal
                    if (G.Chance(0.35) && t.Stake(G.PlayerId) < 0.75)
                    {
                        News.Add(Loc.T($"Bietergefecht um {Market.NameOf(t)}: {Market.NameOf(acq)} zieht sich nach deinem Gegenangebot zurück, bleibt aber Aktionär.", $"Bidding war for {Market.NameOf(t)}: {Market.NameOf(acq)} withdraws after your counter-offer but stays a shareholder."), News.Market, t.Id, true);
                    }
                    X.DealLog.Add($"{G.Year}: {G.CompanyName} ⇄ {Market.NameOf(acq)} → {Market.NameOf(t)}");
                    return;
                }
                News.Add(Loc.T($"Dein Gegenangebot für {Market.NameOf(t)} reicht nicht ({r.Msg}). {Market.NameOf(acq)} übernimmt.", $"Your counter-offer for {Market.NameOf(t)} falls short ({r.Msg}). {Market.NameOf(acq)} takes over."), News.Market, t.Id, true);
            }
            Market.ApplyDealTo(t, acq, 0, d.X, false);
            X.DealLog.Add($"{G.Year}: {Market.NameOf(acq)} → {Market.NameOf(t)}");
        }

        static void TrySubOffer()
        {
            var subs = Subsidiaries.MySubs.ToList();
            if (subs.Count == 0 || !G.Chance(0.25)) return;
            var p = subs[UnityEngine.Random.Range(0, subs.Count)];
            if (X.SubOfferWeek.TryGetValue(p.myID, out int w) && G.Now - w < 48) return;
            if (Subsidiaries.ActiveOrder(p.myID) != null && Subsidiaries.ActiveOrder(p.myID).Kind != 8) return;
            var c = Market.Get(p.myID); if (c == null) return;
            double val = Math.Max(c.PrivateValue, p.GetFirmenwert());
            var buyer = Acquirers().Where(a => a.Cash + Math.Max(0, a.ProfitTTM) * 3 > val * 1.5).OrderBy(_ => G.Rand(0, 1)).FirstOrDefault();
            if (buyer == null) return;
            X.SubOfferWeek[p.myID] = G.Now;
            double offer = val * G.Rand(1.15, 1.5);
            var d = Decisions.Push("rival_subbid", Loc.T($"Kaufangebot für {p.GetName()}", $"Offer for {p.GetName()}"),
                Loc.T($"{Market.NameOf(buyer)} möchte deine Tochter {p.GetName()} für {G.MoneyShort(offer)} kaufen (geschätzter Wert {G.MoneyShort(val)}).", $"{Market.NameOf(buyer)} wants to buy your subsidiary {p.GetName()} for {G.MoneyShort(offer)} (estimated value {G.MoneyShort(val)})."),
                Loc.T("Verkaufen", "Sell"), Loc.T("Ablehnen", "Decline"));
            if (d != null) { d.A = p.myID; d.B = buyer.Id; d.X = offer; d.ExpireWeek = G.Now + 4; }
        }

        static void OnSubBidDecision(Decision d, int opt)
        {
            if (opt != 0) return;
            var p = G.Pub(d.A); var buyer = Market.Get(d.B);
            if (!p || !G.IsMySub(p) || buyer == null) return;
            foreach (var o in S.Orders.Where(x => x.PubId == p.myID && x.Status <= 1).ToList()) Subsidiaries.Cancel(o, Loc.T("Firma verkauft", "company sold"));
            p.RemoveTochterfirma();
            var c = Market.Get(p.myID);
            if (c != null) { c.ParentId = buyer.Id; c.Holders.Clear(); c.Holders[buyer.Id] = c.Shares; }
            buyer.Cash -= d.X; if (buyer.Cash < 0) { buyer.Debt += -buyer.Cash; buyer.Cash = 0; }
            G.Earn(d.X, Book.DealIncome, "sub.sale");
            X.Sites.Remove(p.myID);
            X.DealLog.Add($"{G.Year}: {Market.NameOf(buyer)} → {p.GetName()} ({G.MoneyShort(d.X)})");
            News.Add(Loc.T($"{G.CompanyName} verkauft {p.GetName()} für {G.MoneyShort(d.X)} an {Market.NameOf(buyer)}.", $"{G.CompanyName} sells {p.GetName()} to {Market.NameOf(buyer)} for {G.MoneyShort(d.X)}."), News.Subs, p.myID, true);
        }
    }
}
