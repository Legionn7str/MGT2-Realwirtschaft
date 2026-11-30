using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using F = Realwirtschaft.Funding;

namespace Realwirtschaft.UI
{
    /// <summary>Finanzierungsrunden: eigene Runde, in andere investieren, Verträge.</summary>
    public class FundingWindow : ModWindow
    {
        protected override string Title => Loc.T("Finanzierungsrunden", "Funding rounds");
        protected override string IconName => "iconBank";
        double _target = -1; int _stage = 1, _weeks = 8, _project = -1;
        int _confirm = -1;
        bool _eq = true, _rev = true, _conv = true, _loan = true;
        int _sel = -1, _kind = 0;
        double _amountPct = 0.3, _equity = 0.1, _revPct = 0.1, _cap = 2.0, _interest = 0.08; int _years = 3;

        public void OpenTab(int t, int roundId = -1) { Tab = t; if (roundId >= 0) _sel = roundId; Open(); }

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Meine Finanzierung", "My funding"), Loc.T("Investieren", "Invest"), Loc.T("Verträge", "Contracts") });
            if (Tab == 0) BuildMine(body); else if (Tab == 1) BuildInvest(body); else BuildContracts(body);
        }

        void BuildMine(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 5);
            var r = F.OpenPlayerRound();
            double val = Market.PlayerValuation();
            UiKit.KV(c, Loc.T("Bewertung deiner Firma (Schätzung)", "Your company valuation (estimate)"), "<b>" + G.MoneyShort(val) + "</b>", 300);
            double floor = F.PreMoneyFloor();
            if (floor > val) UiKit.KV(c, Loc.T("Mindestbewertung in Runden", "Minimum valuation in rounds"), G.MoneyShort(floor), 300, 13, Loc.T("Investoren bewerten Gründerteam und Studio mindestens so hoch (Seed-Niveau bzw. etwa 120.000 $ von heute je Mitarbeiter).", "Investors value the founding team and studio at least this high (seed level or about $120k in today's money per employee)."));
            if (r != null)
            {
                UiKit.Header(c, Loc.T($"Laufende Runde: {F.StageName(r.Stage)}", $"Running round: {F.StageName(r.Stage)}"), "iconBank");
                var pr = UiKit.HBox(c, 22, 8);
                UiKit.Label(pr, Loc.T("Eingesammelt", "Raised"), 13, 160);
                UiKit.Bar(pr, (float)(r.Raised / Math.Max(1, r.Target)), new Color(0.25f, 0.65f, 0.25f), G.MoneyShort(r.Raised) + " / " + G.MoneyShort(r.Target), 320, 16);
                UiKit.Label(pr, Loc.T($"Ende: {G.DateOf(r.EndWeek)}", $"Ends: {G.DateOf(r.EndWeek)}"), 12, -1);
                var offers = r.Offers.Where(o => o.Status == 0).ToList();
                if (offers.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine offenen Angebote. Investoren melden sich in den nächsten Wochen.", "No open offers yet. Investors will reach out in the coming weeks."));
                foreach (var o in offers)
                {
                    var row = UiKit.Row(c, 54, null, false);
                    var v = UiKit.VBox(row, 0);
                    string invType = o.InvestorId <= -100 && State.S.Investors.TryGetValue(o.InvestorId, out var inv) ? F.InvestorKindName(inv.Kind) : F.InvestorKindName(6);
                    UiKit.Label(v, "<b>" + F.InvestorName(o.InvestorId) + "</b> <size=11>(" + invType + ")</size> – " + F.KindName(o.Kind) + ": <b>" + G.MoneyShort(o.Amount) + "</b>", 14);
                    UiKit.Label(v, F.OfferTerms(o) + Loc.T($" · gültig bis {G.DateOf(o.ExpireWeek)}", $" · valid until {G.DateOf(o.ExpireWeek)}"), 12);
                    var oo = o;
                    double after = F.StakeAfter(oo), now = Market.Player.Stake(G.PlayerId);
                    bool losesMajority = oo.Kind == F.Equity && now >= 0.5 && after < 0.5;
                    if (oo.Kind == F.Equity) UiKit.Label(v, (losesMajority ? Tbl.Red(Loc.T($"Achtung: Dein Anteil fällt von {G.Pct(now)} auf {G.Pct(after)} – du verlierst die Mehrheit.", $"Warning: your stake drops from {G.Pct(now)} to {G.Pct(after)} – you lose the majority."))
                                                                      : Tbl.Gray(Loc.T($"Dein Anteil danach: {G.Pct(after)}", $"Your stake afterwards: {G.Pct(after)}"))), 12);
                    UiKit.Button(row, losesMajority && _confirm != oo.Id ? Loc.T("Annehmen …", "Accept …") : Loc.T("Annehmen", "Accept"), () =>
                    {
                        if (losesMajority && _confirm != oo.Id)
                        {
                            _confirm = oo.Id; Rebuild();
                            Notify(Loc.T($"Damit hält {F.InvestorName(oo.InvestorId)} mehr als du. Zum Bestätigen noch einmal auf „Annehmen“ klicken.", $"{F.InvestorName(oo.InvestorId)} would then hold more than you. Click \"Accept\" again to confirm."));
                            return;
                        }
                        _confirm = -1;
                        Result(F.AcceptPlayerOffer(r, oo), Loc.T("Angebot angenommen.", "Offer accepted."));
                    }, 120, 30);
                    UiKit.Button(row, Loc.T("Nachverhandeln", "Negotiate"), () => { var msg = F.Counter(oo); Rebuild(); Notify(msg, oo.Status == 0); }, 150, 30);
                    UiKit.Button(row, Loc.T("Ablehnen", "Decline"), () => { oo.Status = 2; Rebuild(); }, 110, 30);
                }
                UiKit.Button(c, Loc.T("Runde beenden", "End round"), () => { F.CancelRound(r); Rebuild(); }, 200, 30);
            }
            else
            {
                UiKit.Header(c, Loc.T("Neue Finanzierungsrunde starten", "Start a new funding round"), "iconKreditPlus");
                UiKit.Para(c, Loc.T("Hole dir Kapital von Fonds, Banken oder großen Publishern, ohne übernommen zu werden. Je nach Instrument gibst du Anteile ab, teilst Umsätze oder zahlst Zinsen. Gute Zahlen, ein guter Ruf und eine euphorische Börse bringen bessere Angebote.",
                                    "Raise capital from funds, banks or big publishers without being acquired. Depending on the instrument you give up equity, share revenue or pay interest. Good numbers, reputation and a euphoric market bring better offers."), 13);
                if (_target < 0) _target = Math.Max(Econ.RefBudget(3), val * 0.1);
                double maxT = Math.Max(val * 0.6, Econ.RefBudget(4) * 2);
                double minT = Math.Max(1e5 * Econ.Cpi(), maxT * 0.005);
                SliderRow(c, Loc.T("Zielsumme", "Target amount"), Mathf.Log((float)minT), Mathf.Log((float)maxT), Mathf.Log((float)G.Clamp(_target, minT, maxT)), false, v => G.MoneyShort(Math.Exp(v)), v => _target = Math.Exp(v), 260, 260);
                DropRow(c, Loc.T("Phase", "Stage"), Enumerable.Range(0, 6).Select(F.StageName).ToList(), _stage, v => _stage = v, 260);
                SliderRow(c, Loc.T("Dauer der Roadshow", "Roadshow length"), 4, 16, _weeks, true, v => G.Weeks((int)v), v => _weeks = (int)v, 260, 260);
                var projects = G.AllGames.Where(g => g.developerID == G.PlayerId && g.inDevelopment).ToList();
                var popts = new List<string> { Loc.T("– ganze Firma –", "– whole company –") }; popts.AddRange(projects.Select(g => g.GetNameSimple()));
                DropRow(c, Loc.T("Projektbezug", "Project link"), popts, Math.Max(0, projects.FindIndex(g => g.myID == _project) + 1), v => _project = v == 0 ? -1 : projects[v - 1].myID, 260);
                var tg = UiKit.HBox(c, 28, 8);
                UiKit.Toggle(tg, F.KindName(F.Equity), _eq, v => _eq = v, 200);
                UiKit.Toggle(tg, F.KindName(F.RevShare), _rev, v => _rev = v, 220);
                UiKit.Toggle(tg, F.KindName(F.Convertible), _conv, v => _conv = v, 200);
                UiKit.Toggle(tg, F.KindName(F.Loan), _loan, v => _loan = v, 160);
                UiKit.Label(c, Loc.T($"Kosten der Runde (Anwälte, Banken): ca. {G.MoneyShort(Math.Max(20000 * Econ.Cpi(), _target * 0.01))}", $"Round costs (lawyers, banks): about {G.MoneyShort(Math.Max(20000 * Econ.Cpi(), _target * 0.01))}"), 12);
                UiKit.BigButton(c, Loc.T("Runde starten", "Start round"), "iconKreditPlus", () => Result(F.StartPlayerRound(_target, _stage, _eq, _rev, _conv, _loan, _project, _weeks), Loc.T("Runde gestartet – Angebote folgen.", "Round started – offers will follow.")), 260, 38);
            }
            UiKit.Header(c, Loc.T("Grants & Förderung", "Grants & funding"), "iconSubvention");
            double rate = Econ.GamesFunding(G.CountryId, G.YearF, out double capG, out string name);
            UiKit.Label(c, rate > 0 ? Loc.T($"{name}: bis zu {G.Pct(rate, 0)} der Projektkosten, max. {G.MoneyShort(capG)} – Antrag im Steuerfenster.", $"{name}: up to {G.Pct(rate, 0)} of project costs, max {G.MoneyShort(capG)} – apply in the tax window.") : Loc.T("In deinem Land gibt es aktuell keine Spieleförderung.", "There is currently no games funding in your country."), 13);
        }

        void BuildInvest(RectTransform body)
        {
            var rounds = F.OpenNpcRounds.ToList();
            var cols = UiKit.HBox(body, -1, 12); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 4, 0, 470, 0);
            UiKit.Label(left, "<b>" + Loc.T("Studios, die gerade Geld suchen", "Studios currently raising money") + "</b>", 14);
            UiKit.Scroll(left, out var lc, 3);
            if (rounds.Count == 0) UiKit.NoEntry(lc, Loc.T("Gerade sucht kein Studio Kapital. Neue Runden erscheinen in den Nachrichten.", "No studio is raising right now. New rounds appear in the news."));
            if (_sel < 0 && rounds.Count > 0) _sel = rounds[0].Id;
            foreach (var r in rounds)
            {
                var co = Market.Get(r.CompanyId);
                int id = r.Id;
                var row = UiKit.Row(lc, 46, () => { _sel = id; Rebuild(); }, r.Id == _sel);
                UiKit.Icon(row, G.PubLogo(r.CompanyId), 34);
                var v = UiKit.VBox(row, 0);
                UiKit.Label(v, "<b>" + G.PubName(r.CompanyId) + "</b> – " + F.StageName(r.Stage) + ": " + G.MoneyShort(r.Target), 13);
                UiKit.Label(v, r.Purpose + Loc.T($" · noch bis {G.DateOf(r.EndWeek)}", $" · until {G.DateOf(r.EndWeek)}"), 11);
            }
            var right = UiKit.VBox(cols, 4);
            var rr = rounds.FirstOrDefault(x => x.Id == _sel);
            if (rr == null) return;
            UiKit.Scroll(right, out var rc, 5);
            var c = Market.Get(rr.CompanyId); var p = G.Pub(rr.CompanyId);
            UiKit.Header(rc, G.PubName(rr.CompanyId), "iconDeveloper");
            if (c != null)
            {
                UiKit.KV(rc, Loc.T("Bewertung (Schätzung)", "Valuation (estimate)"), G.MoneyShort(c.PrivateValue), 240);
                UiKit.KV(rc, Loc.T("Umsatz / Gewinn (12 M.)", "Revenue / profit (12 m)"), G.MoneyShort(c.RevTTM) + " / " + G.Colored(G.MoneyShort(c.ProfitTTM), c.ProfitTTM), 240);
                UiKit.KV(rc, Loc.T("Barmittel / Schulden", "Cash / debt"), G.MoneyShort(c.Cash) + " / " + G.MoneyShort(c.Debt), 240);
                UiKit.KV(rc, Loc.T("Studiostärke", "Studio strength"), p ? p.stars.ToString("0") : "–", 240);
                var pg = G.Game(rr.ProjectGameId);
                if (pg) UiKit.KV(rc, Loc.T("Projekt", "Project"), pg.GetNameSimple() + " (" + G.SizeName(pg.gameSize) + ", " + G.GenreName(pg.maingenre) + ")", 240);
                UiKit.Button(rc, Loc.T("Firmendetails", "Company details"), () => Windows.Company.Show(c.Id), 200, 28);
            }
            UiKit.Separator(rc);
            UiKit.Header(rc, Loc.T("Dein Angebot", "Your offer"), "iconDollar");
            var kinds = new List<int>();
            if (rr.AllowEquity) kinds.Add(F.Equity);
            if (rr.AllowRevShare) kinds.Add(F.RevShare);
            if (rr.AllowConvertible) kinds.Add(F.Convertible);
            if (rr.AllowLoan) kinds.Add(F.Loan);
            if (!kinds.Contains(_kind)) _kind = kinds[0];
            DropRow(rc, Loc.T("Instrument", "Instrument"), kinds.Select(F.KindName).ToList(), kinds.IndexOf(_kind), v => { _kind = kinds[v]; Rebuild(); }, 220);
            double amount = rr.Target * _amountPct;
            Text sum = null;
            SliderRow(rc, Loc.T("Betrag (Anteil der Zielsumme)", "Amount (share of target)"), 5, 100, (float)(_amountPct * 100), true, v => G.MoneyShort(rr.Target * v / 100), v => { _amountPct = v / 100; if (sum) sum.text = OfferSummary(rr); }, 220, 220);
            if (_kind == F.Equity)
                SliderRow(rc, Loc.T("Geforderte Anteile", "Equity asked"), 1, 60, (float)(_equity * 100), true, v => G.Pct(v / 100, 0), v => { _equity = v / 100; if (sum) sum.text = OfferSummary(rr); }, 220, 220);
            if (_kind == F.RevShare)
            {
                SliderRow(rc, Loc.T("Umsatzanteil", "Revenue share"), 1, 50, (float)(_revPct * 100), true, v => G.Pct(v / 100, 0), v => { _revPct = v / 100; if (sum) sum.text = OfferSummary(rr); }, 220, 220);
                SliderRow(rc, Loc.T("Deckel (Vielfaches)", "Cap (multiple)"), 1.2f, 4f, (float)_cap, false, v => v.ToString("0.0") + "×", v => { _cap = v; if (sum) sum.text = OfferSummary(rr); }, 220, 220);
            }
            if (_kind == F.Loan || _kind == F.Convertible)
                SliderRow(rc, Loc.T("Zinssatz", "Interest rate"), 1, 20, (float)(_interest * 100), true, v => G.Pct(v / 100, 0), v => { _interest = v / 100; if (sum) sum.text = OfferSummary(rr); }, 220, 220);
            if (_kind != F.Equity)   // Anteile gelten unbefristet – Laufzeit nur für Darlehen, Wandeldarlehen und Umsatzbeteiligung
                SliderRow(rc, Loc.T("Laufzeit", "Term"), 1, 8, _years, true, v => Loc.T(v + " Jahre", v + " years"), v => _years = (int)v, 220, 220);
            sum = UiKit.Para(rc, OfferSummary(rr), 13);
            UiKit.BigButton(rc, Loc.T("Angebot abgeben", "Submit offer"), "iconDollar", () =>
            {
                string msg = F.PlayerInvest(rr, _kind, rr.Target * _amountPct, _equity, _revPct, _cap, _interest, _years, out bool ok);
                Rebuild(); Notify(msg, ok);
            }, 260, 38);
        }

        string OfferSummary(FundingRound r)
        {
            double amount = r.Target * _amountPct;
            var c = Market.Get(r.CompanyId);
            switch (_kind)
            {
                case F.Equity:
                    double pre = amount / Math.Max(0.001, _equity) - amount;
                    return Loc.T($"Du bietest {G.MoneyShort(amount)} für {G.Pct(_equity, 0)} – das bewertet das Studio vorab mit {G.MoneyShort(pre)} (Schätzung: {G.MoneyShort(c?.PrivateValue ?? 0)}).",
                                 $"You offer {G.MoneyShort(amount)} for {G.Pct(_equity, 0)} – valuing the studio pre-money at {G.MoneyShort(pre)} (estimate: {G.MoneyShort(c?.PrivateValue ?? 0)}).");
                case F.RevShare:
                    return Loc.T($"Du bekommst {G.Pct(_revPct, 0)} der Umsätze, bis {G.MoneyShort(amount * _cap)} zurückgeflossen sind. Risiko: Floppt das Spiel, siehst du wenig.",
                                 $"You receive {G.Pct(_revPct, 0)} of revenue until {G.MoneyShort(amount * _cap)} has come back. Risk: if the game flops, you see little.");
                default:
                    return Loc.T($"Zinsen: {G.MoneyShort(amount * _interest)} pro Jahr. Bei einer Pleite bekommst du nur einen Bruchteil zurück.",
                                 $"Interest: {G.MoneyShort(amount * _interest)} per year. In a bankruptcy you only get a fraction back.");
            }
        }

        void BuildContracts(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            var list = State.S.Contracts.OrderByDescending(k => k.Active).ThenByDescending(k => k.StartWeek).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Finanzierungsverträge.", "No financing contracts yet."));
            foreach (var k in list)
            {
                bool mineIn = k.Investor == G.PlayerId;
                var row = UiKit.Row(c, 44, null, k.Active && mineIn);
                var v = UiKit.VBox(row, 0);
                string who = mineIn ? Loc.T("Du → ", "You → ") + G.PubName(k.Investee) : F.InvestorName(k.Investor) + Loc.T(" → du", " → you");
                UiKit.Label(v, "<b>" + who + "</b> · " + F.KindName(k.Kind) + " · " + G.MoneyShort(k.Amount) + (k.Active ? "" : k.Defaulted ? Loc.T(" · <color=#A40000>ausgefallen</color>", " · <color=#A40000>defaulted</color>") : Loc.T(" · beendet", " · ended")), 13);
                string detail;
                switch (k.Kind)
                {
                    case F.Equity: detail = Loc.T($"{G.Pct(k.EquityPct)} Anteile seit {G.MonthYear(k.StartWeek)}", $"{G.Pct(k.EquityPct)} equity since {G.MonthYear(k.StartWeek)}"); break;
                    case F.RevShare: detail = Loc.T($"{G.Pct(k.RevPct)} Umsatz, ausgezahlt {G.MoneyShort(k.Repaid)} von {G.MoneyShort(k.Cap)}", $"{G.Pct(k.RevPct)} revenue, paid {G.MoneyShort(k.Repaid)} of {G.MoneyShort(k.Cap)}"); break;
                    default: detail = Loc.T($"{G.Pct(k.Interest)} Zinsen, offen {G.MoneyShort(k.Outstanding)}, fällig {(k.EndWeek >= 0 ? G.MonthYear(k.EndWeek) : "–")}", $"{G.Pct(k.Interest)} interest, open {G.MoneyShort(k.Outstanding)}, due {(k.EndWeek >= 0 ? G.MonthYear(k.EndWeek) : "–")}"); break;
                }
                UiKit.Label(v, detail, 12);
            }
        }
    }

    /// <summary>Gamepass-Lizenzen.</summary>
    public class PassWindow : ModWindow
    {
        protected override string Title => Loc.T("Gamepass-Lizenzen", "Game pass licensing") + (G.Pass && G.Pass.gamePass_aktiv ? " – " + G.Pass.GetName() : "");
        protected override string IconName => "iconGamePass";
        int _sel = -1, _model = 0, _dur = 2, _sort; string _search = ""; double _offer = 1.0;
        static readonly int[] Durations = { 6, 12, 24, 36, 0 };

        protected override void Build(RectTransform body)
        {
            if (!PassDeals.PassActive)
            {
                UiKit.NoEntry(body, Loc.T("Du hast noch keinen eigenen Gamepass. Richte ihn im Spiel ein (Publishing → Gamepass), dann kannst du hier fremde Spiele lizenzieren.", "You don't have a game pass yet. Set it up in the game (Publishing → Game pass), then license other companies' games here."));
                return;
            }
            TabBar(body, new[] { Loc.T("Spiele lizenzieren", "License games"), Loc.T("Aktive Deals", "Active deals"), Loc.T("Übersicht", "Overview") });
            if (Tab == 0) BuildLicense(body); else if (Tab == 1) BuildDeals(body); else BuildOverview(body);
        }

        void BuildLicense(RectTransform body)
        {
            var filter = UiKit.HBox(body, 32, 8);
            UiKit.Dropdown(filter, new[] { Loc.T("Beste Wertung", "Best rating"), Loc.T("Neueste", "Newest"), Loc.T("Angekündigt (Day-One)", "Announced (day one)"), Loc.T("Meistverkauft", "Best selling") }, _sort, v => { _sort = v; Rebuild(); }, 240);
            UiKit.Input(filter, _search, s => { _search = s ?? ""; Rebuild(); }, 240, 30, Loc.T("Suchen…", "Search…"));
            var cols = UiKit.HBox(body, -1, 12); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 3, 0, 560, 0);
            UiKit.Scroll(left, out var lc, 3);
            var list = PassDeals.Candidates().ToList();
            if (!string.IsNullOrEmpty(_search)) list = list.Where(g => g.GetNameSimple().IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            switch (_sort)
            {
                case 1: list = list.OrderByDescending(g => g.date_year * 12 + g.date_month).ToList(); break;
                case 2: list = list.Where(g => g.inDevelopment).OrderByDescending(g => g.hype).ToList(); break;
                case 3: list = list.OrderByDescending(g => g.sellsTotal).ToList(); break;
                default: list = list.OrderByDescending(g => g.reviewTotal).ToList(); break;
            }
            if (_sel < 0 && list.Count > 0) _sel = list[0].myID;
            foreach (var g in list.Take(120))
            {
                int id = g.myID;
                bool deal = PassDeals.DealFor(id) != null;
                var row = UiKit.Row(lc, 40, () => { _sel = id; _offer = 1.0; Rebuild(); }, id == _sel || deal);
                UiKit.Icon(row, G.PubLogo(g.publisherID >= 0 ? g.publisherID : g.developerID), 30);
                var v = UiKit.VBox(row, 0);
                string st = g.inDevelopment ? Loc.T("angekündigt", "announced") : g.isOnMarket ? Loc.T("im Handel", "on sale") : Loc.T("Katalog", "catalogue");
                UiKit.Label(v, "<b>" + g.GetNameSimple() + "</b>" + (deal ? Loc.T(" · im Pass", " · in pass") : ""), 13);
                UiKit.Label(v, G.PubName(g.publisherID >= 0 ? g.publisherID : g.developerID) + " · " + (g.inDevelopment ? Loc.T("Hype ", "hype ") + g.hype.ToString("0") : g.reviewTotal + " %") + " · " + st + " · " + (g.date_year > 0 ? g.date_year.ToString() : ""), 11);
            }
            var right = UiKit.VBox(cols, 4);
            var sel = G.Game(_sel);
            if (!sel) return;
            UiKit.Header(right, sel.GetNameSimple(), "iconGamePassKatalog");
            UiKit.KV(right, "Publisher", G.PubName(sel.publisherID >= 0 ? sel.publisherID : sel.developerID), 180);
            UiKit.KV(right, Loc.T("Wertung / Hype", "Rating / hype"), (sel.reviewTotal > 0 ? sel.reviewTotal + " %" : "–") + " / " + sel.hype.ToString("0"), 180);
            UiKit.KV(right, Loc.T("Verkäufe", "Units sold"), G.Num(sel.sellsTotal), 180);
            var ex = PassDeals.DealFor(sel.myID);
            if (ex != null) { UiKit.Label(right, Loc.T("Dieses Spiel ist bereits lizenziert.", "This game is already licensed."), 14); return; }
            if (PassDeals.Refuses(sel, out string why)) { UiKit.Label(right, "<color=#A40000>" + why + "</color>", 14); return; }
            DropRow(right, Loc.T("Abrechnung", "Payment model"), new[] { 0, 1, 2 }.Select(PassDeals.ModelName).ToList(), _model, v => { _model = v; Rebuild(); }, 160, 260);
            DropRow(right, Loc.T("Laufzeit", "Duration"), Durations.Select(d => d > 0 ? Loc.T(d + " Monate", d + " months") : Loc.T("unbegrenzt", "unlimited")).ToList(), _dur, v => { _dur = v; Rebuild(); }, 160, 260);
            double ask = PassDeals.Ask(sel, _model, Durations[_dur], out _);
            string unit = _model == 0 ? "" : _model == 1 ? Loc.T(" je Spieler und Monat", " per player per month") : Loc.T(" pro Monat", " per month");
            UiKit.KV(right, Loc.T("Forderung des Publishers", "Publisher's ask"), "<b>" + (_model == 1 ? G.Price(ask) : G.MoneyShort(ask)) + unit + "</b>", 220);
            Text info = null;
            SliderRow(right, Loc.T("Dein Angebot", "Your offer"), 50, 130, (float)(_offer * 100), true, v => G.Pct(v / 100, 0), v => { _offer = v / 100; if (info) info.text = OfferInfo(ask, unit); }, 160, 220);
            info = UiKit.Para(right, OfferInfo(ask, unit), 13);
            UiKit.Para(right, Loc.T("Effekt: Neue Spiele – besonders Day-One-Titel – ziehen neue Abonnenten an. Spiele im Pass verkaufen sich dafür im Handel schlechter, und der Publisher verlangt dafür einen Ausgleich.",
                                    "Effect: new games – especially day-one titles – attract subscribers. Games in the pass sell less at retail, so the publisher wants compensation."), 12, new Color(0.3f, 0.3f, 0.3f));
            UiKit.BigButton(right, Loc.T("Angebot senden", "Send offer"), "iconGamePass", () =>
            {
                string msg = PassDeals.Sign(sel, _model, Durations[_dur], ask * _offer, out bool ok);
                Rebuild(); Notify(msg, ok);
            }, 240, 38);
        }

        string OfferInfo(double ask, string unit)
        {
            double p = 1 / (1 + Math.Exp(-(_offer - 0.93) / 0.07));
            return Loc.T($"Angebot: {(_model == 1 ? G.Price(ask * _offer) : G.MoneyShort(ask * _offer))}{unit} · Annahmechance ca. {G.Pct(p, 0)}", $"Offer: {(_model == 1 ? G.Price(ask * _offer) : G.MoneyShort(ask * _offer))}{unit} · acceptance chance about {G.Pct(p, 0)}");
        }

        void BuildDeals(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            var deals = State.S.PassDeals.OrderByDescending(d => d.Active).ThenByDescending(d => d.StartWeek).ToList();
            if (deals.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Lizenzdeals.", "No licensing deals yet."));
            foreach (var d in deals)
            {
                var g = G.Game(d.GameId);
                var row = UiKit.Row(c, 44, null, d.Active);
                var v = UiKit.VBox(row, 0);
                UiKit.Label(v, "<b>" + (g ? g.GetNameSimple() : "?") + "</b> · " + G.PubName(d.PubId) + (d.DayOne ? " · Day-One" : "") + (d.PendingRelease ? Loc.T(" · wartet auf Release", " · awaiting release") : "") + (d.Active ? "" : Loc.T(" · beendet", " · ended")), 13);
                string price = d.Model == PassDeals.PerPlayer ? G.Price(d.Price) + Loc.T("/Spieler", "/player") : G.MoneyShort(d.Price) + (d.Model == PassDeals.MonthlyFee ? Loc.T("/Monat", "/month") : "");
                UiKit.Label(v, PassDeals.ModelName(d.Model) + ": " + price + Loc.T($" · seit {G.MonthYear(d.StartWeek)} · bis {(d.EndWeek >= 0 ? G.MonthYear(d.EndWeek) : "unbegrenzt")} · bezahlt {G.MoneyShort(d.PaidTotal)} · Spieler letzte Woche {G.Num(d.LastPlayers)}", $" · since {G.MonthYear(d.StartWeek)} · until {(d.EndWeek >= 0 ? G.MonthYear(d.EndWeek) : "unlimited")} · paid {G.MoneyShort(d.PaidTotal)} · players last week {G.Num(d.LastPlayers)}"), 12);
                if (d.Active)
                {
                    var dd = d;
                    UiKit.Button(row, Loc.T("Aus dem Pass nehmen", "Remove from pass"), () => { PassDeals.End(dd, Loc.T("vom Spieler beendet", "ended by player")); Rebuild(); }, 200, 30,
                        dd.Model == PassDeals.OneTime ? Loc.T("Die Einmalzahlung wird nicht erstattet.", "The one-time fee is not refunded.") : null);
                }
            }
        }

        void BuildOverview(RectTransform body)
        {
            var gp = G.Pass;
            var s = State.S.PassInfo;
            var top = UiKit.HBox(body, 200, 14);
            var info = UiKit.VBox(top, 3, 0, 460, 0);
            UiKit.KV(info, Loc.T("Abonnenten", "Subscribers"), "<b>" + G.Num(gp.gamePass_Abos) + "</b>", 230);
            UiKit.KV(info, Loc.T("Abopreis", "Subscription price"), G.Price(gp.gamePass_AboPreis), 230);
            UiKit.KV(info, Loc.T("Spiele im Pass", "Games in pass"), gp.gamePass_AmountGamesAktiv + " / " + gp.gamePass_AmountGames, 230);
            UiKit.KV(info, Loc.T("Lizenzierte Fremdspiele", "Licensed third-party games"), State.S.PassDeals.Count(d => d.Active && !d.PendingRelease).ToString(), 230);
            UiKit.KV(info, Loc.T("Zusätzliche Abos durch Deals", "Extra subscribers via deals"), G.Num(s.ExtraSubsTotal), 230);
            var ar = UiKit.HBox(info, 22, 8);
            UiKit.Label(ar, Loc.T("Attraktivität", "Attractiveness"), 14, 230);
            UiKit.Bar(ar, (float)(s.Attractiveness / 100), UiKit.ValueColor(s.Attractiveness / 100), s.Attractiveness.ToString("0"), 200, 16);
            UiKit.LineChart(top, s.AttrHist, 500, 196, UiKit.Blue, Loc.T("Attraktivität (monatlich)", "Attractiveness (monthly)"), null, null, null, null, x => x.ToString("0"));
            UiKit.Para(body, Loc.T("Die Attraktivität ergibt sich aus Qualität, Größe und Aktualität der Spiele im Pass. Neuzugänge geben einen zeitlich begrenzten Schub – Day-One-Titel den größten. Liegt die Attraktivität über ~45, wächst der Pass zusätzlich, darunter kündigen mehr Abonnenten.",
                                   "Attractiveness comes from the quality, size and freshness of games in the pass. New additions give a temporary boost – day-one titles the largest. Above ~45 the pass grows extra, below it more subscribers cancel."), 13);
        }
    }
}
