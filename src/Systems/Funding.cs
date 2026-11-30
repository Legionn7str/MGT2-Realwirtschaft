using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Finanzierungsrunden: Der Spieler sucht Geldgeber, NPC-Studios suchen Geld – und der Spieler kann investieren.
    /// Instrumente: Eigenkapital, Umsatzbeteiligung, Wandeldarlehen, Darlehen, Förderung.
    /// </summary>
    public static class Funding
    {
        static ModState S => State.S;
        public const int Equity = 0, RevShare = 1, Convertible = 2, Loan = 3, Grant = 4;

        public static string KindName(int k)
        {
            switch (k)
            {
                case Equity: return Loc.T("Eigenkapital", "Equity");
                case RevShare: return Loc.T("Umsatzbeteiligung", "Revenue share");
                case Convertible: return Loc.T("Wandeldarlehen", "Convertible note");
                case Loan: return Loc.T("Darlehen", "Loan");
                default: return Loc.T("Förderung", "Grant");
            }
        }

        public static string InvestorKindName(int k)
        {
            switch (k)
            {
                case 0: return Loc.T("Risikokapital", "Venture capital");
                case 1: return Loc.T("Private Equity", "Private equity");
                case 2: return Loc.T("Staatsfonds", "Sovereign fund");
                case 3: return Loc.T("Business Angels", "Business angels");
                case 4: return Loc.T("Pensionsfonds", "Pension fund");
                case 5: return Loc.T("Kreditgeber", "Lender");
                default: return Loc.T("Strategischer Investor", "Strategic investor");
            }
        }

        public static string StageName(int s)
        {
            string[] de = { "Seed", "Serie A", "Serie B", "Serie C", "Pre-IPO", "Projektfinanzierung" };
            string[] en = { "Seed", "Series A", "Series B", "Series C", "Pre-IPO", "Project financing" };
            s = Math.Max(0, Math.Min(5, s));
            return Loc.De ? de[s] : en[s];
        }

        public static void RegisterHandlers()
        {
            Decisions.Register("vc_exit", OnVcExit);
            Decisions.Register("fund_info", (d, o) => { });
        }

        public static void Init()
        {
            for (int i = 0; i < RealData.FundNames.Length; i++)
            {
                int id = -100 - i;
                if (S.Investors.ContainsKey(id)) continue;
                int kind = RealData.FundKinds[i];
                S.Investors[id] = new Investor
                {
                    Id = id, Name = RealData.FundNames[i], Kind = kind,
                    Risk = kind == 0 || kind == 3 ? G.Rand(0.6, 0.9) : kind == 4 || kind == 5 ? G.Rand(0.1, 0.35) : G.Rand(0.3, 0.6),
                    Activism = kind == 1 ? G.Rand(0.5, 0.9) : kind == 2 || kind == 4 ? G.Rand(0.1, 0.3) : G.Rand(0.2, 0.6),
                };
            }
        }

        /// <summary>Kapazität eines Investors (wächst mit der Inflation).</summary>
        public static double Capacity(Investor inv)
        {
            double[] baseCap = { 20e6, 80e6, 500e6, 2e6, 150e6, 60e6, 0 };
            return baseCap[Math.Max(0, Math.Min(6, inv.Kind))] * Econ.Cpi() / Econ.Cpi(2015) * (0.6 + inv.Risk * 0.8);
        }

        public static Investor RandomInvestor(params int[] kinds)
        {
            var list = S.Investors.Values.Where(i => kinds.Length == 0 || kinds.Contains(i.Kind)).ToList();
            return list.Count == 0 ? null : list[UnityEngine.Random.Range(0, list.Count)];
        }

        public static string InvestorName(int id)
        {
            if (S.Investors.TryGetValue(id, out var inv)) return inv.Name;
            return G.PubName(id);
        }

        // ===================================================================== Spieler sucht Geld
        public static FundingRound OpenPlayerRound()
            => S.Rounds.FirstOrDefault(r => r.CompanyId == G.PlayerId && r.Status == 0);

        public static string StartPlayerRound(double target, int stage, bool eq, bool rev, bool conv, bool loan, int projectGameId, int weeks)
        {
            if (OpenPlayerRound() != null) return Loc.T("Es läuft bereits eine Finanzierungsrunde.", "A funding round is already running.");
            if (target <= 0) return Loc.T("Bitte eine Zielsumme angeben.", "Please enter a target amount.");
            if (!eq && !rev && !conv && !loan) return Loc.T("Mindestens ein Instrument zulassen.", "Allow at least one instrument.");
            var r = new FundingRound
            {
                Id = S.NextRoundId++, CompanyId = G.PlayerId, StartWeek = G.Now, EndWeek = G.Now + Math.Max(4, weeks), Target = target, Stage = stage,
                AllowEquity = eq, AllowRevShare = rev, AllowConvertible = conv, AllowLoan = loan, ProjectGameId = projectGameId,
                PreMoney = Math.Max(Market.PlayerValuation(), PreMoneyFloor()),
            };
            S.Rounds.Add(r);
            G.Pay(Math.Max(20000 * Econ.Cpi(), target * 0.01), Book.FundingCosts, "round.costs");
            News.Add(Loc.T($"{G.CompanyName} startet eine Finanzierungsrunde ({StageName(stage)}) über {G.MoneyShort(target)}.", $"{G.CompanyName} launches a funding round ({StageName(stage)}) for {G.MoneyShort(target)}."), News.Funding, G.PlayerId, true);
            return null;
        }

        /// <summary>
        /// Mindestbewertung einer eigenen Finanzierungsrunde (seit 1.10): Auch ohne Umsatz sind Gründerteam und Studio
        /// etwas wert – typische Seed-Runde eines kleinen Studios (heute etwa 1,5 Mio. $) oder rund 120.000 $ je
        /// Mitarbeiter (Wert eines eingespielten Teams). Verhindert Runden wie „60 % für 50.000 $“.
        /// </summary>
        public static double PreMoneyFloor()
        {
            int staff = 0; try { staff = G.Employees.Count(); } catch { }
            return Math.Max(1.5e6 * Econ.Cpi(), staff * 120000 * Econ.Cpi());
        }

        static double PlayerAttractiveness()
        {
            double a = 0.5;
            double prof = Market.PlayerProfitTTM(), rev = Market.PlayerRevenueTTM();
            if (rev > 0) a += G.Clamp(prof / rev, -0.5, 0.5) * 0.6;
            a += S.Market.Mood * 0.25;
            a += (S.Rep.Trust - 60) / 150.0;
            try { a += G.M.GetStudioLevel(G.M.studioPoints) * 0.02; } catch { }
            return G.Clamp(a, 0.05, 1.2);
        }

        static double ProjectRevenueEstimate(FundingRound r)
        {
            var g = G.Game(r.ProjectGameId);
            if (g) return Econ.RefBudget(g.gameSize) * (1.5 + g.hype / 100.0 * 2);
            return Math.Max(Market.PlayerRevenueTTM(), r.Target) * 2.5;
        }

        static void GeneratePlayerOffer(FundingRound r)
        {
            double attr = PlayerAttractiveness();
            var kinds = new List<int>();
            if (r.AllowEquity) kinds.Add(Equity);
            if (r.AllowRevShare) kinds.Add(RevShare);
            if (r.AllowConvertible) kinds.Add(Convertible);
            if (r.AllowLoan) kinds.Add(Loan);
            int kind = kinds[UnityEngine.Random.Range(0, kinds.Count)];
            Investor inv;
            int investorId;
            // Strategische Investoren: große NPC-Publisher
            if ((kind == Equity || kind == RevShare) && G.Chance(0.35))
            {
                var big = Market.Active.Where(c => !c.IsPlayer && c.Cash > r.Target * 0.3 && G.Pub(c.Id) && G.Pub(c.Id).publisher && !G.IsMySub(G.Pub(c.Id))).OrderByDescending(c => c.Cash).Take(8).ToList();
                if (big.Count > 0) { investorId = big[UnityEngine.Random.Range(0, big.Count)].Id; inv = null; }
                else { inv = RandomInvestor(0, 1, 2, 3); investorId = inv.Id; }
            }
            else
            {
                inv = kind == Loan ? RandomInvestor(5, 4) : kind == Convertible ? RandomInvestor(0, 3, 5) : RandomInvestor(0, 1, 2, 4);
                investorId = inv.Id;
            }
            double cap = inv != null ? Capacity(inv) : Market.Get(investorId).Cash * 0.3;
            double remaining = Math.Max(r.Target * 0.15, r.Target - r.Raised);
            double amount = Math.Min(cap, remaining * G.Rand(0.25, 1.0) * (0.6 + attr * 0.5));
            if (amount < r.Target * 0.05) return;
            var o = new Offer { Id = S.NextOfferId++, InvestorId = investorId, Kind = kind, Amount = amount, ExpireWeek = G.Now + 3 };
            double pre = r.PreMoney * G.Rand(0.75, 1.05) * (0.7 + attr * 0.4);
            if (kind == Equity) { amount = Math.Min(amount, pre * MaxOfferEquity / (1 - MaxOfferEquity)); o.Amount = amount; if (amount < r.Target * 0.05) return; }
            switch (kind)
            {
                case Equity:
                    o.EquityPct = G.Clamp(amount / (pre + amount), 0.005, MaxOfferEquity);
                    o.BoardSeat = o.EquityPct >= 0.1;
                    break;
                case RevShare:
                    double est = ProjectRevenueEstimate(r);
                    o.CapMultiple = G.Rand(1.6, 2.8) - attr * 0.4;
                    o.RevPct = G.Clamp(amount * o.CapMultiple / Math.Max(1, est) * G.Rand(0.9, 1.3), 0.01, 0.5);
                    o.TermWeeks = 48 * UnityEngine.Random.Range(3, 6);
                    break;
                case Convertible:
                    o.Interest = G.Rand(0.03, 0.08) + (1 - attr) * 0.03;
                    o.Discount = G.Rand(0.12, 0.25);
                    o.TermWeeks = 48 * UnityEngine.Random.Range(2, 4);
                    break;
                case Loan:
                    o.Interest = Market.InterestRate(G.YearF) + G.Rand(0.015, 0.06) + (1 - attr) * 0.04;
                    o.TermWeeks = 48 * UnityEngine.Random.Range(2, 6);
                    break;
            }
            r.Offers.Add(o);
            News.Add(Loc.T($"Neues Angebot von {InvestorName(investorId)}: {G.MoneyShort(amount)} ({KindName(kind)}).", $"New offer from {InvestorName(investorId)}: {G.MoneyShort(amount)} ({KindName(kind)})."), News.Funding, G.PlayerId, true);
        }

        /// <summary>Höchster Anteil, den ein einzelnes Eigenkapital-Angebot verlangt (seit 1.7.3, vorher 60 %).</summary>
        public const double MaxOfferEquity = 0.35;

        /// <summary>Dein Anteil nach Annahme eines Eigenkapital-Angebots.</summary>
        public static double StakeAfter(Offer o)
        {
            var me = Market.Player;
            double mine = me.Stake(G.PlayerId);
            return o.Kind == Equity ? mine * (1 - o.EquityPct) : mine;
        }

        // ------------------------------------------------------------------ Rückkauf von Investorenanteilen (seit 1.7.3)
        public static bool CanBuyBackFrom(int holder) => holder != G.PlayerId && (holder <= -100 || holder >= 0) && Market.Player.Held(holder) > 0;

        /// <summary>Aufschlag auf den fairen Wert: im ersten Jahr 60 %, nach fünf Jahren 15 %, danach 10 %.</summary>
        public static double BuybackPremium(int holder)
        {
            var k = S.Contracts.Where(x => x.Kind == Equity && x.Investee == G.PlayerId && x.Investor == holder).OrderBy(x => x.StartWeek).FirstOrDefault();
            double years = k != null ? (G.Now - k.StartWeek) / 48.0 : 5;
            return years >= 5 ? 0.10 : 0.60 - 0.45 * years / 5.0;
        }

        public static long BuybackShares(int holder, double part) => (long)Math.Round(Market.Player.Held(holder) * G.Clamp(part, 0, 1));
        public static double BuybackPrice(int holder, double part)
        {
            var me = Market.Player;
            return BuybackShares(holder, part) / (double)Math.Max(1, me.Shares) * Market.PlayerValuation() * (1 + BuybackPremium(holder));
        }

        static string CheckBuyBack(int holder, double part, out long sh, out double price)
        {
            sh = 0; price = 0;
            var me = Market.Player;
            if (me.Listed) return Loc.T("An der Börse geht das über den Aktienrückkauf.", "When listed, use the share buyback.");
            if (!CanBuyBackFrom(holder)) return Loc.T("Von diesem Anteilseigner kannst du nichts zurückkaufen.", "You can't buy back from this shareholder.");
            sh = BuybackShares(holder, part);
            if (sh <= 0) return Loc.T("Zu wenige Anteile.", "Too few shares.");
            price = BuybackPrice(holder, part);
            return null;
        }

        /// <summary>Anteile übertragen, Verträge und Ausstiegsforderungen bereinigen, Meldung.</summary>
        static void ApplyBuyBack(int holder, long sh, double price, string how)
        {
            var me = Market.Player;
            double before = me.Stake(G.PlayerId);
            me.AddHolding(holder, -sh); me.Shares -= sh;
            foreach (var k in S.Contracts.Where(x => x.Active && x.Kind == Equity && x.Investee == G.PlayerId && x.Investor == holder))
            {
                if (me.Held(holder) <= 0) k.Active = false; else k.EquityPct = me.Stake(holder);
            }
            foreach (var d in S.Decisions.Where(x => x.Type == "vc_exit").ToList())
            {
                var kk = S.Contracts.FirstOrDefault(x => x.Id == d.A);
                if (kk != null && kk.Investor == holder && me.Held(holder) <= 0) S.Decisions.Remove(d);
            }
            News.Add(Loc.T($"{G.CompanyName} kauft {InvestorName(holder)} Anteile für {G.MoneyShort(price)} ab ({how}). Dein Anteil steigt von {G.Pct(before)} auf {G.Pct(me.Stake(G.PlayerId))}.",
                           $"{G.CompanyName} buys back shares from {InvestorName(holder)} for {G.MoneyShort(price)} ({how}). Your stake rises from {G.Pct(before)} to {G.Pct(me.Stake(G.PlayerId))}."), News.Funding, G.PlayerId, true);
        }

        public static string BuyBack(int holder, double part)
        {
            string err = CheckBuyBack(holder, part, out long sh, out double price); if (err != null) return err;
            if (!G.CanPay(price)) return Loc.T($"Dafür fehlen dir {G.MoneyShort(price - G.Money)}.", $"You are {G.MoneyShort(price - G.Money)} short.");
            G.CapitalFlow(-price, Loc.T("Rückkauf Investorenanteil", "Investor stake buyback"));
            if (holder >= 0) { var ic = Market.Get(holder); if (ic != null) ic.Cash += price; }
            ApplyBuyBack(holder, sh, price, Loc.T("bar", "cash"));
            return null;
        }

        // ------------------------------------------------------------------ Rückkauf in Raten (seit 1.8)
        public const int InstallmentMonths = 24;
        public const double DownPayment = 0.25;
        public static double InstallmentRate() => Market.InterestRate(G.YearF) + 0.03;

        public static string BuyBackInstallments(int holder, double part)
        {
            string err = CheckBuyBack(holder, part, out long sh, out double price); if (err != null) return err;
            double down = price * DownPayment;
            if (!G.CanPay(down)) return Loc.T($"Für die Anzahlung fehlen dir {G.MoneyShort(down - G.Money)}.", $"You are {G.MoneyShort(down - G.Money)} short of the down payment.");
            G.CapitalFlow(-down, Loc.T("Rückkauf Anzahlung", "Buyback down payment"));
            if (holder >= 0) { var ic = Market.Get(holder); if (ic != null) ic.Cash += down; }
            S.X.Installments.Add(new Installment { Holder = holder, Rest = price - down, Rate = InstallmentRate(), MonthsLeft = InstallmentMonths, Name = InvestorName(holder) });
            ApplyBuyBack(holder, sh, price, Loc.T($"{G.Pct(DownPayment, 0)} sofort, Rest in {InstallmentMonths} Monatsraten", $"{G.Pct(DownPayment, 0)} now, the rest in {InstallmentMonths} monthly instalments"));
            return null;
        }

        public static void InstallmentsMonthly()
        {
            if (State.S == null) return;
            foreach (var it in S.X.Installments.ToList())
            {
                if (it.MonthsLeft <= 0 || it.Rest <= 1) { S.X.Installments.Remove(it); continue; }
                double interest = it.Rest * it.Rate / 12.0, principal = it.Rest / it.MonthsLeft;
                G.Pay(interest, Book.Interest, "buyback.interest");
                G.CapitalFlow(-principal, Loc.T("Rückkauf-Rate", "Buyback instalment"));
                if (it.Holder >= 0) { var ic = Market.Get(it.Holder); if (ic != null) ic.Cash += interest + principal; }
                it.Rest -= principal; it.Paid += interest + principal; it.MonthsLeft--;
                if (it.MonthsLeft <= 0)
                {
                    News.Add(Loc.T($"Letzte Rückkauf-Rate an {it.Name} bezahlt.", $"Last buyback instalment paid to {it.Name}."), News.Funding, G.PlayerId);
                    S.X.Installments.Remove(it);
                }
            }
        }

        // ------------------------------------------------------------------ Rückkauf mit Depot-Aktien (seit 1.8)
        /// <summary>Aktien aus dem Depot, mit denen der Investor sich bezahlen lässt (5 % Abschlag auf den Kurs).</summary>
        public static IEnumerable<Company> PayableStocks() => Market.Listed.Where(c => !c.IsPlayer && c.Held(G.PlayerId) > 0 && c.Stake(G.PlayerId) < 0.5 && c.Price > 0);
        public static long SharesNeeded(Company pay, double price) => (long)Math.Ceiling(price / Math.Max(0.0001, pay.Price * 0.95));

        public static string BuyBackWithShares(int holder, double part, int payCompanyId)
        {
            string err = CheckBuyBack(holder, part, out long sh, out double price); if (err != null) return err;
            var pay = Market.Get(payCompanyId);
            if (pay == null || !PayableStocks().Contains(pay)) return Loc.T("Diese Aktien kannst du nicht dafür einsetzen.", "You can't use these shares for it.");
            long need = SharesNeeded(pay, price), held = pay.Held(G.PlayerId);
            if (need > held) return Loc.T($"Dafür brauchst du {need:N0} Aktien von {Market.NameOf(pay)}, du hast {held:N0}.", $"You need {need:N0} shares of {Market.NameOf(pay)}, you hold {held:N0}.");
            double costPart = pay.MyCost * need / Math.Max(1, held);
            pay.MyCost -= costPart;
            pay.AddHolding(G.PlayerId, -need);
            pay.AddHolding(holder, need);
            Taxes.AddGain(need * pay.Price - costPart);
            ApplyBuyBack(holder, sh, price, Loc.T($"bezahlt mit {need:N0} Aktien von {Market.NameOf(pay)}", $"paid with {need:N0} shares of {Market.NameOf(pay)}"));
            return null;
        }

        public static string OfferTerms(Offer o)
        {
            switch (o.Kind)
            {
                case Equity: return Loc.T($"{G.Pct(o.EquityPct)} Anteile" + (o.BoardSeat ? ", Sitz im Aufsichtsrat" : ""), $"{G.Pct(o.EquityPct)} equity" + (o.BoardSeat ? ", board seat" : ""));
                case RevShare: return Loc.T($"{G.Pct(o.RevPct)} vom Umsatz bis {o.CapMultiple:0.0}× ({G.MoneyShort(o.Amount * o.CapMultiple)}), max. {o.TermWeeks / 48} Jahre", $"{G.Pct(o.RevPct)} of revenue up to {o.CapMultiple:0.0}× ({G.MoneyShort(o.Amount * o.CapMultiple)}), max {o.TermWeeks / 48} years");
                case Convertible: return Loc.T($"{G.Pct(o.Interest)} Zinsen, {G.Pct(o.Discount, 0)} Rabatt bei Börsengang, {o.TermWeeks / 48} Jahre", $"{G.Pct(o.Interest)} interest, {G.Pct(o.Discount, 0)} IPO discount, {o.TermWeeks / 48} years");
                case Loan: return Loc.T($"{G.Pct(o.Interest)} Zinsen p. a., {o.TermWeeks / 48} Jahre Laufzeit", $"{G.Pct(o.Interest)} interest p.a., {o.TermWeeks / 48}-year term");
                default: return Loc.T("Zuschuss, Rückzahlung nur bei Nichterfüllung", "Grant, repayable only if conditions are missed");
            }
        }

        public static string AcceptPlayerOffer(FundingRound r, Offer o)
        {
            if (o.Status != 0) return Loc.T("Angebot nicht mehr gültig.", "Offer no longer valid.");
            o.Status = 1;
            r.Raised += o.Amount;
            var me = Market.Player;
            var k = new Contract
            {
                Id = S.NextContractId++, Kind = o.Kind, Investor = o.InvestorId, Investee = G.PlayerId, Amount = o.Amount,
                RevPct = o.RevPct, Cap = o.Amount * o.CapMultiple, Interest = o.Interest, Discount = o.Discount, EquityPct = o.EquityPct,
                StartWeek = G.Now, EndWeek = o.TermWeeks > 0 ? G.Now + o.TermWeeks : -1, ProjectGameId = r.ProjectGameId,
                Outstanding = o.Kind == Loan || o.Kind == Convertible ? o.Amount : 0, BoardSeat = o.BoardSeat,
            };
            S.Contracts.Add(k);
            if (o.Kind == Equity)
            {
                long ns = (long)(me.Shares * o.EquityPct / (1 - o.EquityPct));
                me.Shares += ns;
                me.AddHolding(o.InvestorId, ns);
            }
            if (o.InvestorId >= 0) { var ic = Market.Get(o.InvestorId); if (ic != null) ic.Cash -= o.Amount; }
            G.CapitalFlow(o.Amount, "Finanzierung");
            News.Add(Loc.T($"{InvestorName(o.InvestorId)} investiert {G.MoneyShort(o.Amount)} in {G.CompanyName} ({KindName(o.Kind)}).", $"{InvestorName(o.InvestorId)} invests {G.MoneyShort(o.Amount)} in {G.CompanyName} ({KindName(o.Kind)})."), News.Funding, G.PlayerId, true);
            if (r.Raised >= r.Target) CloseRound(r);
            return null;
        }

        /// <summary>Nachverhandeln: bessere Konditionen oder der Investor zieht sich zurück.</summary>
        public static string Counter(Offer o)
        {
            if (o.Status != 0) return Loc.T("Angebot nicht mehr gültig.", "Offer no longer valid.");
            o.CounterTries++;
            double attr = PlayerAttractiveness();
            double p = G.Clamp(0.35 + attr * 0.4 - o.CounterTries * 0.15, 0.05, 0.85);
            if (G.Chance(p))
            {
                switch (o.Kind)
                {
                    case Equity: o.EquityPct *= 0.85; o.BoardSeat = o.EquityPct >= 0.1; break;
                    case RevShare: o.RevPct *= 0.85; o.CapMultiple = Math.Max(1.2, o.CapMultiple - 0.2); break;
                    case Convertible: o.Interest = Math.Max(0.01, o.Interest - 0.01); o.Discount = Math.Max(0.05, o.Discount - 0.03); break;
                    case Loan: o.Interest = Math.Max(0.01, o.Interest - 0.01); break;
                }
                o.ExpireWeek = G.Now + 2;
                return Loc.T("Der Investor verbessert sein Angebot.", "The investor improves the offer.");
            }
            o.Status = 2;
            return Loc.T("Der Investor zieht sein Angebot zurück.", "The investor withdraws the offer.");
        }

        static void CloseRound(FundingRound r)
        {
            r.Status = r.Raised > 0 ? 1 : 2;
            foreach (var o in r.Offers) if (o.Status == 0) o.Status = 3;
            if (r.CompanyId == G.PlayerId)
                News.Add(r.Raised > 0 ? Loc.T($"Finanzierungsrunde abgeschlossen: {G.MoneyShort(r.Raised)} von {G.MoneyShort(r.Target)} eingesammelt.", $"Funding round closed: {G.MoneyShort(r.Raised)} of {G.MoneyShort(r.Target)} raised.")
                                      : Loc.T("Finanzierungsrunde ohne Ergebnis beendet.", "Funding round ended without result."), News.Funding, G.PlayerId, true);
        }

        public static void CancelRound(FundingRound r) { CloseRound(r); r.Status = r.Raised > 0 ? 1 : 3; }

        // ===================================================================== NPC-Runden
        public static IEnumerable<FundingRound> OpenNpcRounds => S.Rounds.Where(r => r.CompanyId != G.PlayerId && r.Status == 0);

        public static void NpcNeedsMoney(Company c)
        {
            if (S.Rounds.Any(r => r.CompanyId == c.Id && r.Status == 0)) return;
            if (G.Now - c.LastFundingWeek < 48) return;
            OpenNpcRound(c, distressed: true);
        }

        static void OpenNpcRound(Company c, bool distressed)
        {
            var p = G.Pub(c.Id); if (!p || G.IsMySub(p) || c.Closed) return;
            c.LastFundingWeek = G.Now;
            int size = Math.Min(Econ.MaxSize(G.Year), p.stars >= 70 ? 4 : p.stars >= 40 ? 3 : 2);
            double target = Econ.RefBudget(size) * G.Rand(0.8, 2.0);
            if (distressed) target = Math.Max(target, c.Debt * 0.5);
            int stage = c.Listed ? 5 : c.FoundedYear > G.Year - 3 ? 0 : c.FoundedYear > G.Year - 8 ? 1 : 2;
            var dev = G.AllGames.FirstOrDefault(g => g.developerID == c.Id && g.inDevelopment);
            var r = new FundingRound
            {
                Id = S.NextRoundId++, CompanyId = c.Id, StartWeek = G.Now, EndWeek = G.Now + 8, Target = target, Stage = stage,
                ProjectGameId = dev ? dev.myID : -1, PreMoney = c.PrivateValue,
                Purpose = distressed ? Loc.T("Liquidität sichern", "Secure liquidity") : dev ? Loc.T("Finanzierung von ", "Financing ") + dev.GetNameSimple() : Loc.T("Wachstum", "Growth"),
            };
            r.AllowEquity = !c.Listed; r.AllowRevShare = true; r.AllowConvertible = !c.Listed; r.AllowLoan = true;
            S.Rounds.Add(r);
            News.Add(Loc.T($"{Market.NameOf(c)} sucht {G.MoneyShort(target)} ({StageName(stage)}) – {r.Purpose}.", $"{Market.NameOf(c)} seeks {G.MoneyShort(target)} ({StageName(stage)}) – {r.Purpose}."), News.Funding, c.Id, c.Stake(G.PlayerId) > 0 || G.Chance(0.3));
        }

        /// <summary>Bewertet ein Spielerangebot für eine NPC-Runde. Ergebnis sofort.</summary>
        public static string PlayerInvest(FundingRound r, int kind, double amount, double equityPct, double revPct, double capMult, double interest, int years, out bool accepted)
        {
            accepted = false;
            var c = Market.Get(r.CompanyId); var p = G.Pub(r.CompanyId);
            if (c == null || !p || c.Closed) return Loc.T("Firma existiert nicht mehr.", "Company no longer exists.");
            if (amount <= 0) return Loc.T("Betrag fehlt.", "Amount missing.");
            if (!G.CanPay(amount)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            bool desperate = c.Debt > c.RevTTM * 0.8 || c.Cash < c.CostTTM / 12;
            double val = Math.Max(c.PrivateValue, 1);
            double score;
            switch (kind)
            {
                case Equity:
                    if (!r.AllowEquity) return Loc.T("Diese Firma gibt keine Anteile ab.", "This company doesn't sell equity.");
                    double impliedPre = amount / Math.Max(0.0001, equityPct) - amount;
                    score = impliedPre / val - (desperate ? 0.55 : 0.85);
                    if (equityPct > 0.49 && !desperate) score -= 0.3;
                    break;
                case RevShare:
                    double est = r.ProjectGameId >= 0 ? Econ.RefBudget(G.Game(r.ProjectGameId) ? G.Game(r.ProjectGameId).gameSize : 3) * 3 : Math.Max(c.RevTTM, 1) * 3;
                    double fairPct = amount * capMult / est;
                    score = (fairPct * 1.25 - revPct) / Math.Max(0.01, fairPct) + (capMult < 2.5 ? 0.1 : -0.2) + (desperate ? 0.3 : 0);
                    break;
                case Convertible:
                    score = (interest - 0.02) * 4 + (desperate ? 0.3 : 0) - 0.1;
                    break;
                default:
                    double mkt = Market.InterestRate(G.YearF) + 0.03;
                    score = (mkt + 0.03 - interest) * 8 + (desperate ? 0.4 : 0);
                    break;
            }
            score += (p.relation - 50) / 200.0 + G.Rand(-0.1, 0.1);
            if (score < 0) return Loc.T($"{p.GetName()} lehnt ab – die Konditionen sind zu schlecht für das Studio.", $"{p.GetName()} declines – the terms are too harsh for the studio.");
            accepted = true;
            var k = new Contract
            {
                Id = S.NextContractId++, Kind = kind, Investor = G.PlayerId, Investee = c.Id, Amount = amount, RevPct = revPct,
                Cap = amount * capMult, Interest = interest, EquityPct = equityPct, StartWeek = G.Now, EndWeek = years > 0 && kind != Equity ? G.Now + years * 48 : -1,
                ProjectGameId = kind == RevShare ? r.ProjectGameId : -1, Outstanding = kind == Loan || kind == Convertible ? amount : 0,
            };
            S.Contracts.Add(k);
            G.CapitalFlow(-amount, "Investition");
            c.Cash += amount;
            if (c.Cash > 0 && c.Debt > 0) { double pay = Math.Min(c.Debt, c.Cash * 0.5); c.Debt -= pay; c.Cash -= pay; }
            if (kind == Equity)
            {
                long ns = (long)(c.Shares * equityPct / (1 - equityPct));
                c.Shares += ns; c.AddHolding(G.PlayerId, ns); c.MyCost += amount;
                Market.CheckThresholds(c, 0, c.Stake(G.PlayerId));
            }
            r.Raised += amount;
            if (r.Raised >= r.Target) CloseRound(r);
            News.Add(Loc.T($"{G.CompanyName} investiert {G.MoneyShort(amount)} in {p.GetName()} ({KindName(kind)}).", $"{G.CompanyName} invests {G.MoneyShort(amount)} in {p.GetName()} ({KindName(kind)})."), News.Funding, c.Id, true);
            p.relation = UnityEngine.Mathf.Clamp(p.relation + 10, 0, 100);
            return Loc.T($"{p.GetName()} nimmt dein Angebot an!", $"{p.GetName()} accepts your offer!");
        }

        // ===================================================================== Laufende Verträge
        public static void OnGameRevenue(gameScript g, double rev)
        {
            if (S == null) return;
            foreach (var k in S.Contracts)
            {
                if (!k.Active || k.Kind != RevShare || k.Investor != G.PlayerId) continue;
                if (k.Investee != g.developerID && k.Investee != g.publisherID) continue;
                if (k.ProjectGameId >= 0 && k.ProjectGameId != g.myID) continue;
                double share = k.Investee == g.publisherID ? 1.0 : 0.3;
                double pay = Math.Min(rev * share * k.RevPct, Math.Max(0, k.Cap - k.Repaid));
                if (pay <= 0) continue;
                k.Repaid += pay;
                G.Earn(pay, Book.RevenueShareIncome, "invest.revshare");
                var c = Market.Get(k.Investee); if (c != null) c.Cash -= pay;
                if (k.Repaid >= k.Cap - 1) { k.Active = false; News.Add(Loc.T($"Umsatzbeteiligung an {G.PubName(k.Investee)} vollständig ausgezahlt ({G.MoneyShort(k.Repaid)}).", $"Revenue share from {G.PubName(k.Investee)} fully paid out ({G.MoneyShort(k.Repaid)})."), News.Funding, k.Investee, true); }
            }
        }

        public static void PayoutHolder(int holder, double amount, Company from)
        {
            if (holder >= 0 && holder != G.PlayerId) { var c = Market.Get(holder); if (c != null) c.Cash += amount; }
            foreach (var k in S.Contracts.Where(x => x.Active && x.Kind == Equity && x.Investor == holder && x.Investee == from.Id)) k.Active = false;
        }

        public static void ConvertNotesAtIpo(double ipoPrice)
        {
            var me = Market.Player;
            foreach (var k in S.Contracts.Where(x => x.Active && x.Kind == Convertible && x.Investee == G.PlayerId && !x.Converted))
            {
                double px = ipoPrice * (1 - k.Discount);
                long ns = (long)((k.Outstanding) / Math.Max(0.01, px));
                me.Shares += ns; me.AddHolding(k.Investor, ns);
                k.Converted = true; k.Active = false; k.Outstanding = 0;
                News.Add(Loc.T($"Wandeldarlehen von {InvestorName(k.Investor)} in {G.Num(ns)} Aktien umgewandelt.", $"Convertible note from {InvestorName(k.Investor)} converted into {G.Num(ns)} shares."), News.Funding, G.PlayerId, true);
            }
        }

        public static void OnCompanyClosed(Company c)
        {
            foreach (var k in S.Contracts.Where(x => x.Active && x.Investee == c.Id))
            {
                k.Active = false; k.Defaulted = true;
                if (k.Investor == G.PlayerId && (k.Kind == Loan || k.Kind == Convertible))
                {
                    double rec = k.Outstanding * 0.2;
                    if (rec > 0) G.CapitalFlow(rec, "Insolvenzquote");
                    Taxes.AddGain(-(k.Outstanding - rec));
                    News.Add(Loc.T($"Ausfall: {Market.NameOf(c)} kann dein Darlehen nicht zurückzahlen. Quote: {G.MoneyShort(rec)}.", $"Default: {Market.NameOf(c)} can't repay your loan. Recovery: {G.MoneyShort(rec)}."), News.Funding, c.Id, true);
                }
            }
        }

        public static void Weekly()
        {
            if (!Cfg.Funding.Value) return;
            foreach (var r in S.Rounds.Where(x => x.Status == 0).ToList())
            {
                foreach (var o in r.Offers) if (o.Status == 0 && G.Now > o.ExpireWeek) o.Status = 3;
                if (r.CompanyId == G.PlayerId)
                {
                    double attr = PlayerAttractiveness();
                    if (G.Chance(0.25 + attr * 0.35)) GeneratePlayerOffer(r);
                }
                else
                {
                    // NPC-Investoren beteiligen sich nach und nach
                    var c = Market.Get(r.CompanyId);
                    if (c == null || c.Closed) { r.Status = 2; continue; }
                    if (G.Chance(0.2))
                    {
                        double amt = (r.Target - r.Raised) * G.Rand(0.2, 0.6);
                        r.Raised += amt; c.Cash += amt;
                        var inv = RandomInvestor(0, 1, 3);
                        if (inv != null && r.AllowEquity && !c.Listed)
                        {
                            double pct = amt / (Math.Max(1, c.PrivateValue) + amt);
                            long ns = (long)(c.Shares * pct / Math.Max(0.01, 1 - pct));
                            c.Shares += ns; c.AddHolding(inv.Id, ns);
                        }
                    }
                }
                if (G.Now >= r.EndWeek || r.Raised >= r.Target) CloseRound(r);
            }
            // Neue NPC-Runden
            foreach (var c in Market.Active.ToList())
            {
                if (c.IsPlayer || c.Listed || c.ParentId >= 0) continue;
                var p = G.Pub(c.Id); if (!p || G.IsMySub(p) || !p.developer) continue;
                if (G.Now - c.LastFundingWeek < 96) continue;
                double prob = p.stars < 60 ? 0.0025 : 0.0012;
                if (G.Chance(prob)) OpenNpcRound(c, false);
            }
            // Darlehen-Fälligkeiten
            foreach (var k in S.Contracts.Where(x => x.Active && x.EndWeek >= 0 && G.Now >= x.EndWeek).ToList()) Mature(k);
        }

        static void Mature(Contract k)
        {
            switch (k.Kind)
            {
                case Loan:
                case Convertible:
                    if (k.Investee == G.PlayerId)
                    {
                        G.CapitalFlow(-k.Outstanding, "Tilgung");
                        News.Add(Loc.T($"Darlehen von {InvestorName(k.Investor)} zurückgezahlt ({G.MoneyShort(k.Outstanding)}).", $"Loan from {InvestorName(k.Investor)} repaid ({G.MoneyShort(k.Outstanding)})."), News.Funding, G.PlayerId, true);
                    }
                    else if (k.Investor == G.PlayerId)
                    {
                        var c = Market.Get(k.Investee);
                        double pay = k.Outstanding;
                        if (c != null && c.Cash + c.RevTTM * 0.1 < pay * 0.5) { pay *= 0.5; News.Add(Loc.T($"{G.PubName(k.Investee)} kann nur die Hälfte zurückzahlen.", $"{G.PubName(k.Investee)} can only repay half."), News.Funding, k.Investee, true); }
                        if (c != null) c.Cash -= pay;
                        G.CapitalFlow(pay, "Rückzahlung");
                        Taxes.AddGain(pay - k.Outstanding);
                    }
                    k.Outstanding = 0; k.Active = false;
                    break;
                case RevShare:
                    k.Active = false;
                    break;
            }
        }

        /// <summary>Monatlich: Zinsen, Umsatzbeteiligung des Spielers, Exit-Wünsche von Investoren.</summary>
        public static void MonthPost()
        {
            if (!Cfg.Funding.Value) return;
            var m = G.M;
            double gameRev = m.finanzenMonatLast[50] + m.finanzenMonatLast[57] + m.finanzenMonatLast[58] + m.finanzenMonatLast[62];
            foreach (var k in S.Contracts.Where(x => x.Active))
            {
                if (k.Kind == Loan || k.Kind == Convertible)
                {
                    double interest = k.Outstanding * k.Interest / 12.0;
                    if (k.Investee == G.PlayerId) G.PayGame(interest, 20, "round.interest");
                    else if (k.Investor == G.PlayerId)
                    {
                        var c = Market.Get(k.Investee);
                        if (c != null) { c.Cash -= interest; G.Earn(interest, Book.InterestIncome, "loan.interest"); }
                    }
                }
                if (k.Kind == RevShare && k.Investee == G.PlayerId)
                {
                    double basis = gameRev;
                    var pg = G.Game(k.ProjectGameId);
                    if (pg) basis = Math.Max(0, pg.umsatzTotal - k.Outstanding); // Outstanding als letzter Umsatzstand
                    if (pg) k.Outstanding = pg.umsatzTotal;
                    double pay = Math.Min(basis * k.RevPct, k.Cap - k.Repaid);
                    if (pay > 0)
                    {
                        G.Pay(pay, Book.RevenueSharePaid, "round.revshare");
                        k.Repaid += pay;
                        if (k.Investor >= 0) { var ic = Market.Get(k.Investor); if (ic != null) ic.WeekRev += pay; }
                        if (k.Repaid >= k.Cap - 1) { k.Active = false; News.Add(Loc.T($"Umsatzbeteiligung an {InvestorName(k.Investor)} erfüllt.", $"Revenue share to {InvestorName(k.Investor)} fulfilled."), News.Funding, G.PlayerId, true); }
                    }
                }
            }
            // Risikokapitalgeber wollen nach einigen Jahren aussteigen
            var me = Market.Player;
            if (!me.Listed)
                foreach (var k in S.Contracts.Where(x => x.Active && x.Kind == Equity && x.Investee == G.PlayerId && G.Now - x.StartWeek > 48 * 5))
                {
                    if (S.Decisions.Any(d => d.Type == "vc_exit" && d.A == k.Id)) continue;
                    if (!G.Chance(0.05)) continue;
                    long sh = me.Held(k.Investor);
                    double price = sh * me.Fair;
                    var d = Decisions.Push("vc_exit", Loc.T("Investor möchte aussteigen", "Investor wants to exit"),
                        Loc.T($"{InvestorName(k.Investor)} hält {G.Pct(me.Stake(k.Investor))} an {G.CompanyName} und möchte seinen Anteil zu Geld machen.", $"{InvestorName(k.Investor)} holds {G.Pct(me.Stake(k.Investor))} of {G.CompanyName} and wants to cash out."),
                        Loc.T($"Anteile zurückkaufen ({G.MoneyShort(price)})", $"Buy back the stake ({G.MoneyShort(price)})"),
                        Loc.T("Börsengang in Aussicht stellen (Zufriedenheit hält 2 Jahre)", "Promise an IPO (keeps them patient for 2 years)"),
                        Loc.T("An anderen Investor verkaufen lassen", "Let them sell to another investor"));
                    d.A = k.Id; d.X = price;
                }
        }

        static void OnVcExit(Decision d, int opt)
        {
            var k = S.Contracts.FirstOrDefault(x => x.Id == d.A); if (k == null) return;
            var me = Market.Player;
            long sh = me.Held(k.Investor);
            switch (opt)
            {
                case 0:
                    if (!G.CanPay(d.X)) { News.Add(Loc.T("Rückkauf gescheitert – nicht genug Geld.", "Buyback failed – not enough money."), News.Funding, G.PlayerId, true); return; }
                    G.CapitalFlow(-d.X, "Rückkauf Investorenanteil");
                    me.AddHolding(k.Investor, -sh); me.Shares -= sh; k.Active = false;
                    break;
                case 1: k.StartWeek = G.Now - 48 * 3; break;
                default:
                    var other = RandomInvestor(1, 2, 4);
                    if (other != null) { me.AddHolding(k.Investor, -sh); me.AddHolding(other.Id, sh); k.Active = false; S.Contracts.Add(new Contract { Id = S.NextContractId++, Kind = Equity, Investor = other.Id, Investee = G.PlayerId, Amount = d.X, EquityPct = me.Stake(other.Id), StartWeek = G.Now }); }
                    break;
            }
        }
    }
}
