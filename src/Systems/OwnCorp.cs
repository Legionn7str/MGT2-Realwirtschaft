using System;
using System.Collections.Generic;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>Die eigene Firma an der Börse: Börsengang, Dividenden, Rückkäufe, Aktionäre.</summary>
    public static class OwnCorp
    {
        static ModState S => State.S;
        public static Company Me => Market.Player;
        public static bool IsPublic => Me != null && Me.Listed && !Me.Delisted;
        public static double MyStake => Me.Stake(G.PlayerId);
        public static double External => 1 - MyStake;

        public static void RegisterHandlers()
        {
            Decisions.Register("agm_discharge", OnAgmDecision);
            Decisions.Register("activist", OnActivistDecision);
        }

        // ------------------------------------------------------------------ Monatsdaten
        public static void CaptureMonth()
        {
            var o = S.Own; var m = G.M;
            long rev = 0, exp = 0;
            for (int i = 50; i < 100; i++) rev += m.finanzenMonatLast[i];
            for (int i = 0; i < 50; i++) exp += m.finanzenMonatLast[i];
            // Steuerzahlungen gehören meist zu einem anderen Jahr: herausrechnen, normale Steuer abziehen (seit 1.10)
            double pre = rev - exp + Taxes.TaxFlows(m.finanzenMonatLast);
            double net = Taxes.AfterTax(pre);
            if (o.MonthPreTax == null || o.MonthPreTax.Length != 12) o.MonthPreTax = new double[12];
            o.MonthRev[o.MonthRing] = rev;
            o.MonthPreTax[o.MonthRing] = pre;
            o.MonthProfit[o.MonthRing] = net;
            o.MonthRing = (o.MonthRing + 1) % 12;
            o.QProfit += net; o.QMonths++;
            if (o.QMonths >= 3) QuarterReport();
        }

        /// <summary>
        /// Alte Spielstände (vor 1.10): Die Monatsgewinne enthalten noch Steuerzahlungen. Einmalig die Zahlungen im
        /// 12-Monats-Fenster aus den Jahresbilanzen schätzen, gleichmäßig zurückrechnen und normal besteuern.
        /// </summary>
        public static void MigrateTaxRing()
        {
            var o = S?.Own; if (o == null || o.MonthPreTax != null || !G.M) return;
            o.MonthPreTax = new double[12];
            var idx = Enumerable.Range(0, 12).Where(i => o.MonthRev[i] != 0).ToList();
            double flows = 0;
            try
            {
                var m = G.M;
                int curMonths = Math.Min(idx.Count, Math.Max(0, G.Month - 1));
                int lastMonths = Math.Max(0, idx.Count - curMonths);
                double cur = Taxes.TaxFlows(m.finanzenJahr) - Taxes.TaxFlows(m.finanzenMonat);
                double last = Taxes.TaxFlows(m.finanzenJahrLast);
                flows = cur + last * lastMonths / 12.0;
            }
            catch { }
            double before = o.MonthProfit.Sum();
            foreach (int i in idx)
            {
                double pre = o.MonthProfit[i] + flows / Math.Max(1, idx.Count);
                o.MonthPreTax[i] = pre;
                o.MonthProfit[i] = Taxes.AfterTax(pre);
            }
            Plugin.Log.LogInfo($"Steuer-Umrechnung der Monatsgewinne: {idx.Count} Monate, Steuerzahlungen {flows:0} herausgerechnet, 12-Monats-Gewinn {before:0} → {o.MonthProfit.Sum():0}.");
        }

        static void QuarterReport()
        {
            var o = S.Own;
            double actual = o.QProfit;
            if (IsPublic)
            {
                double cons = o.Consensus;
                double scale = Math.Max(Math.Abs(cons), Math.Abs(actual) * 0.2 + 1);
                double surprise = (actual - cons) / scale;
                double shock = G.Clamp(surprise * 0.06, -0.15, 0.15);
                Me.PendingShock += shock;
                o.Satisfaction = G.Clamp(o.Satisfaction + surprise * 6, 0, 100);
                string verdict = shock > 0.02 ? Loc.T("übertrifft", "beats") : shock < -0.02 ? Loc.T("verfehlt", "misses") : Loc.T("trifft", "meets");
                News.Add(Loc.T($"Quartalszahlen: {G.CompanyName} {verdict} die Erwartungen (Gewinn {G.MoneyShort(actual)}, Konsens {G.MoneyShort(cons)}). Aktie {G.Pct(shock, 1, true)}.",
                               $"Quarterly results: {G.CompanyName} {verdict} expectations (profit {G.MoneyShort(actual)}, consensus {G.MoneyShort(cons)}). Stock {G.Pct(shock, 1, true)}."), News.Own, Me.Id, true);
            }
            double trend = o.MonthProfit.Sum() / 4.0;
            o.Consensus = (actual * 0.5 + trend * 0.5) * G.Rand(0.95, 1.12);
            try { o.Consensus = Guidance.AnchorConsensus(o.Consensus); Guidance.OnQuarter(); } catch (Exception e) { Plugin.Err("Guidance.Quarter", e); }
            o.QProfit = 0; o.QMonths = 0;
        }

        // ------------------------------------------------------------------ Börsengang
        public class IpoCheck
        {
            public bool Ok;
            public List<string> Missing = new List<string>();
            public double Valuation, MinValuation;
        }

        public static IpoCheck CanIpo()
        {
            var r = new IpoCheck();
            r.Valuation = Market.PlayerValuation();
            r.MinValuation = Math.Max(20e6 * Econ.Cpi(), Econ.RefBudget(3) * 1.5);
            if (IsPublic) r.Missing.Add(Loc.T("Deine Firma ist bereits börsennotiert.", "Your company is already listed."));
            if (S.Own.Ipo != null && S.Own.Ipo.Stage == 0) r.Missing.Add(Loc.T("Ein Börsengang läuft bereits.", "An IPO is already in progress."));
            if (r.Valuation < r.MinValuation) r.Missing.Add(Loc.T($"Unternehmenswert mindestens {G.MoneyShort(r.MinValuation)} (aktuell {G.MoneyShort(r.Valuation)}).", $"Company value at least {G.MoneyShort(r.MinValuation)} (currently {G.MoneyShort(r.Valuation)})."));
            int months = 0; try { months = G.M.PassedMonth(); } catch { }
            int ageWeeks = Math.Max(G.Now - S.CreatedWeek, months * 4);
            if (ageWeeks < 3 * 48) r.Missing.Add(Loc.T("Firma muss mindestens 3 Jahre bestehen.", "Company must exist for at least 3 years."));
            double prof = Market.PlayerProfitTTM();
            if (prof <= 0 && S.Market.Mood < 0.4) r.Missing.Add(Loc.T("Positiver Jahresgewinn nötig (oder ein euphorischer Markt).", "Positive annual profit required (or a euphoric market)."));
            if (S.Rep.Trust < 30) r.Missing.Add(Loc.T("Dein Ruf bei Kunden ist zu schlecht (Vertrauen < 30).", "Your reputation with customers is too poor (trust < 30)."));
            r.Ok = r.Missing.Count == 0;
            return r;
        }

        public static void PriceRange(double floatPct, out double lo, out double hi, out long newShares)
        {
            double v = Market.PlayerValuation();
            double pre = v / Math.Max(1, Me.Shares);
            lo = pre * 0.80; hi = pre * 0.95;
            newShares = (long)(Me.Shares * floatPct / (1 - floatPct));
        }

        public static void StartIpo(double floatPct)
        {
            floatPct = G.Clamp(floatPct, 0.10, 0.49);
            PriceRange(floatPct, out double lo, out double hi, out long ns);
            S.Own.Ipo = new IpoPlan
            {
                Stage = 0, StartWeek = G.Now, ListingWeek = G.Now + 4, FloatPct = floatPct, LowPrice = lo, HighPrice = hi,
                NewShares = ns, Exchange = Econ.ExchangeFor(G.CountryId, G.YearF),
            };
            G.Pay(Math.Max(250000 * Econ.Cpi(), Market.PlayerValuation() * 0.002), Book.Fees, "ipo.fee");
            News.Add(Loc.T($"{G.CompanyName} kündigt den Börsengang an ({S.Own.Ipo.Exchange}). Preisspanne {G.Price(lo)} – {G.Price(hi)}. Bookbuilding läuft 4 Wochen.",
                           $"{G.CompanyName} announces its IPO ({S.Own.Ipo.Exchange}). Price range {G.Price(lo)} – {G.Price(hi)}. Bookbuilding runs for 4 weeks."), News.Own, Me.Id, true);
        }

        static void ExecuteIpo()
        {
            var plan = S.Own.Ipo; var me = Me;
            double growth = 0;
            var o = S.Own;
            double h1 = 0, h2 = 0;
            for (int i = 0; i < 6; i++) { h1 += o.MonthRev[(o.MonthRing + 6 + i) % 12]; h2 += o.MonthRev[(o.MonthRing + i) % 12]; }
            if (h2 > 0) growth = G.Clamp(h1 / h2 - 1, -0.5, 1);
            double demand = 1 + S.Market.Mood * 0.4 + (S.Rep.Trust - 60) / 200.0 + growth * 0.3 + G.Gauss() * 0.12;
            plan.Demand = demand;
            double price = demand >= 1.15 ? plan.HighPrice * (1 + (demand - 1.15) * 0.5) : demand >= 1 ? plan.HighPrice : demand >= 0.85 ? plan.LowPrice : plan.LowPrice * demand;
            double proceeds = plan.NewShares * price;
            G.CapitalFlow(proceeds * 0.94, "Börsengang");
            me.Shares += plan.NewShares;
            me.AddHolding(Holders.FreeFloat, (long)(plan.NewShares * 0.6));
            me.AddHolding(Holders.Institutions, plan.NewShares - (long)(plan.NewShares * 0.6));
            me.Listed = true; me.Delisted = false; me.ListedWeek = G.Now;
            me.Exchange = plan.Exchange; me.Ticker = Market.MakeTicker(G.CompanyName);
            me.Price = price * (1 + Math.Max(-0.1, (demand - 1) * 0.6));
            me.PrevPrice = me.Price; me.YearOpenPrice = price; me.High52 = me.Price; me.Low52 = me.Price;
            me.HistW.Clear(); me.HistW.Add((float)me.Price);
            plan.Stage = 1; plan.TotalShares = me.Shares;
            o.Satisfaction = 60;
            o.Consensus = Market.PlayerProfitTTM() / 4.0;
            G.Sound(40);
            News.Add(Loc.T($"Börsendebüt! {G.CompanyName} ({me.Ticker}) platziert {G.Num(plan.NewShares)} Aktien zu {G.Price(price)} und nimmt {G.MoneyShort(proceeds * 0.94)} ein. Erster Kurs: {G.Price(me.Price)}.",
                           $"Market debut! {G.CompanyName} ({me.Ticker}) places {G.Num(plan.NewShares)} shares at {G.Price(price)} and raises {G.MoneyShort(proceeds * 0.94)}. First price: {G.Price(me.Price)}."), News.Own, me.Id, true);
            Funding.ConvertNotesAtIpo(price);
            try { Workforce.ConvertVsopAtIpo(); } catch (Exception e) { Plugin.Err("VSOP", e); }
        }

        // ------------------------------------------------------------------ Kapitalmaßnahmen
        public static double BuybackCost(long shares) => shares * Me.Price * 1.02;

        public static string Buyback(long shares)
        {
            if (!IsPublic) return Loc.T("Nur für börsennotierte Firmen.", "Listed companies only.");
            shares = Math.Min(shares, Me.Held(Holders.FreeFloat));
            if (shares <= 0) return Loc.T("Keine Aktien im Streubesitz.", "No free float left.");
            double cost = BuybackCost(shares);
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.CapitalFlow(-cost, "Aktienrückkauf");
            Me.AddHolding(Holders.FreeFloat, -shares);
            Me.Shares -= shares;
            Me.Price *= 1 + Math.Min(0.1, shares / (double)Math.Max(1, Me.Held(Holders.FreeFloat) + shares) * 0.3);
            S.Own.Satisfaction = G.Clamp(S.Own.Satisfaction + 4, 0, 100);
            News.Add(Loc.T($"{G.CompanyName} kauft {G.Num(shares)} eigene Aktien zurück ({G.MoneyShort(cost)}). Dein Anteil: {G.Pct(MyStake)}.", $"{G.CompanyName} buys back {G.Num(shares)} shares ({G.MoneyShort(cost)}). Your stake: {G.Pct(MyStake)}."), News.Own, Me.Id, true);
            return null;
        }

        public static string CapitalIncrease(double pct)
        {
            if (!IsPublic) return Loc.T("Nur für börsennotierte Firmen.", "Listed companies only.");
            long ns = (long)(Me.Shares * G.Clamp(pct, 0.02, 0.5));
            double price = Me.Price * 0.92;
            double proceeds = ns * price * 0.97;
            G.CapitalFlow(proceeds, "Kapitalerhöhung");
            Me.Shares += ns;
            Me.AddHolding(Holders.FreeFloat, (long)(ns * 0.6));
            Me.AddHolding(Holders.Institutions, ns - (long)(ns * 0.6));
            Me.Price *= 0.96;
            S.Own.Satisfaction = G.Clamp(S.Own.Satisfaction - 6, 0, 100);
            News.Add(Loc.T($"Kapitalerhöhung: {G.CompanyName} gibt {G.Num(ns)} neue Aktien aus und erlöst {G.MoneyShort(proceeds)}. Dein Anteil sinkt auf {G.Pct(MyStake)}.", $"Capital increase: {G.CompanyName} issues {G.Num(ns)} new shares raising {G.MoneyShort(proceeds)}. Your stake falls to {G.Pct(MyStake)}."), News.Own, Me.Id, true);
            return null;
        }

        public static double DelistCost()
        {
            long ext = Me.Shares - Me.Held(G.PlayerId);
            return ext * Me.Price * 1.2;
        }

        public static string Delist()
        {
            if (!IsPublic) return Loc.T("Nicht börsennotiert.", "Not listed.");
            double cost = DelistCost();
            if (!G.CanPay(cost)) return Loc.T("Nicht genug Geld.", "Not enough money.");
            G.CapitalFlow(-cost, "Delisting");
            Me.Holders.Clear(); Me.Holders[G.PlayerId] = Me.Shares;
            Me.Listed = false; Me.Delisted = false; Me.ListedWeek = -1;
            S.Own.Ipo = null;
            News.Add(Loc.T($"{G.CompanyName} kauft alle freien Aktien zurück und verlässt die Börse ({G.MoneyShort(cost)}).", $"{G.CompanyName} buys out all public shares and delists ({G.MoneyShort(cost)})."), News.Own, Me.Id, true);
            return null;
        }

        // ------------------------------------------------------------------ Zeitablauf
        public static void Weekly()
        {
            var o = S.Own;
            if (o.Ipo != null && o.Ipo.Stage == 0 && G.Now >= o.Ipo.ListingWeek) ExecuteIpo();
            if (!IsPublic) return;
            double idxRet = S.Market.IndexM.Count >= 12 ? S.Market.Index / S.Market.IndexM[S.Market.IndexM.Count - 12] - 1 : 0;
            double myRet = Me.HistW.Count >= 48 ? Me.Price / Me.HistW[Me.HistW.Count - 48] - 1 : Me.YearOpenPrice > 0 ? Me.Price / Me.YearOpenPrice - 1 : 0;
            double yield = Me.Price > 0 ? (o.LastDividendTotal / Math.Max(1, Me.Shares)) / Me.Price : 0;
            double target = 50 + G.Clamp((myRet - idxRet) * 60, -30, 30) + Math.Min(15, yield * 300) + (S.Rep.Trust - 60) * 0.3;
            o.Satisfaction = G.Clamp(o.Satisfaction + (target - o.Satisfaction) * 0.04, 0, 100);
        }

        public static void YearEnd()
        {
            var o = S.Own;
            if (!IsPublic) { o.LastDividendTotal = 0; return; }
            double prof = Taxes.NetYear(true);
            o.LastDividendTotal = 0;
            if (o.Payout > 0 && prof > 0)
            {
                double total = prof * o.Payout;
                double ext = total * External;
                if (G.CanPay(ext))
                {
                    G.CapitalFlow(-ext, "Dividende");
                    o.LastDividendTotal = total;
                    Me.DPS = total / Math.Max(1, Me.Shares);
                    News.Add(Loc.T($"{G.CompanyName} schüttet für {G.Year - 1} {G.Price(Me.DPS)} je Aktie aus. An externe Aktionäre fließen {G.MoneyShort(ext)}.", $"{G.CompanyName} pays {G.Price(Me.DPS)} per share. {G.MoneyShort(ext)} goes to outside shareholders."), News.Own, Me.Id, true);
                }
            }
        }

        public static void YearStart()
        {
            if (!IsPublic) return;
            var o = S.Own;
            o.LastAgmYear = G.Year;
            if (o.Satisfaction < 35 && External >= 0.5)
            {
                var d = Decisions.Push("agm_discharge", Loc.T("Hauptversammlung: Aktionäre verärgert", "AGM: shareholders upset"),
                    Loc.T($"Die Mehrheit der Aktionäre ist unzufrieden (Zufriedenheit {o.Satisfaction:0}). Sie verweigern die Entlastung des Vorstands und fordern Maßnahmen.",
                          $"The majority of shareholders is unhappy (satisfaction {o.Satisfaction:0}). They refuse to discharge the board and demand action."),
                    Loc.T("Sonderdividende zahlen (5 % der Barmittel)", "Pay special dividend (5% of cash)"),
                    Loc.T("Sparprogramm: Gehälter 1 Jahr −5 %", "Savings plan: salaries −5% for 1 year"),
                    Loc.T("Forderungen ignorieren", "Ignore demands"));
            }
            else if (o.Satisfaction < 50 && External > 0.3 && G.Chance(0.2))
            {
                var inv = Funding.RandomInvestor(4, 1, 0);
                double pct = G.Rand(0.04, 0.09);
                long sh = Math.Min((long)(Me.Shares * pct), Me.Held(Holders.FreeFloat));
                if (inv != null && sh > 0)
                {
                    Me.AddHolding(Holders.FreeFloat, -sh); Me.AddHolding(inv.Id, sh);
                    Me.RaiderId = inv.Id;
                    var d = Decisions.Push("activist", Loc.T("Aktivistischer Investor", "Activist investor"),
                        Loc.T($"{inv.Name} hat {G.Pct(pct, 1)} an {G.CompanyName} erworben und fordert höhere Ausschüttungen oder einen Aktienrückkauf.",
                              $"{inv.Name} has acquired {G.Pct(pct, 1)} of {G.CompanyName} and demands higher payouts or a share buyback."),
                        Loc.T("Ausschüttungsquote auf mind. 30 % setzen", "Raise payout ratio to at least 30%"),
                        Loc.T("Aktienrückkauf über 3 % der Aktien", "Buy back 3% of shares"),
                        Loc.T("Ablehnen", "Reject"));
                    d.A = inv.Id;
                }
            }
        }

        static void OnAgmDecision(Decision d, int opt)
        {
            var o = S.Own;
            switch (opt)
            {
                case 0:
                    double amt = Math.Max(0, G.Money * 0.05);
                    double ext = amt * External;
                    G.CapitalFlow(-ext, "Sonderdividende");
                    o.Satisfaction = G.Clamp(o.Satisfaction + 20, 0, 100);
                    News.Add(Loc.T($"Sonderdividende beschlossen ({G.MoneyShort(ext)} an externe Aktionäre).", $"Special dividend approved ({G.MoneyShort(ext)} to outside shareholders)."), News.Own, Me.Id, true);
                    break;
                case 1:
                    S.Staff.Level = Math.Max(0.6, S.Staff.Level * 0.95);
                    S.Staff.Trust = G.Clamp(S.Staff.Trust - 10, 0, 100);
                    Staff.AdjustMotivation(-8);
                    o.Satisfaction = G.Clamp(o.Satisfaction + 15, 0, 100);
                    News.Add(Loc.T("Sparprogramm beschlossen: Gehälter sinken um 5 %. Die Belegschaft ist verärgert.", "Savings plan approved: salaries cut by 5%. Staff are upset."), News.Staff, Me.Id, true);
                    break;
                default:
                    o.Satisfaction = G.Clamp(o.Satisfaction - 10, 0, 100);
                    Me.PendingShock -= 0.04;
                    S.Rep.Trust = G.Clamp(S.Rep.Trust - 3, 0, 100);
                    News.Add(Loc.T("Vorstand nicht entlastet – Aktie unter Druck.", "Board not discharged – stock under pressure."), News.Own, Me.Id, true);
                    break;
            }
        }

        static void OnActivistDecision(Decision d, int opt)
        {
            var o = S.Own;
            switch (opt)
            {
                case 0: o.Payout = Math.Max(o.Payout, 0.3); o.Satisfaction = G.Clamp(o.Satisfaction + 12, 0, 100); break;
                case 1: Buyback((long)(Me.Shares * 0.03)); o.Satisfaction = G.Clamp(o.Satisfaction + 8, 0, 100); break;
                default: o.Satisfaction = G.Clamp(o.Satisfaction - 12, 0, 100); Me.PendingShock -= 0.05; break;
            }
        }
    }
}
