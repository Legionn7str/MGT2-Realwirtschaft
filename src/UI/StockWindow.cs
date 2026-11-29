using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Börse: Markt, Depot, eigene Firma, CEOs, Nachrichten.</summary>
    public class StockWindow : ModWindow
    {
        protected override string Title => Loc.T("Börse", "Stock Market") + " – " + (State.S?.Market.Phase ?? "");
        protected override string IconName => "iconAktien";
        bool _onlyMine; string _search = "";
        double _ipoFloat = 0.25, _payout = -1, _buyback = 0.02, _capInc = 0.1;
        int _payMode;


        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Markt", "Market"), Loc.T("Mein Depot", "Portfolio"), Loc.T("Meine Firma", "My company"), Loc.T("CEOs", "CEOs"), Loc.T("Nachrichten", "News") });
            switch (Tab)
            {
                case 0: BuildMarket(body); break;
                case 1: BuildDepot(body); break;
                case 2: BuildOwn(body); break;
                case 3: BuildCeos(body); break;
                default: BuildNews(body); break;
            }
        }

        static string Chg(double now, double then)
        {
            if (then <= 0) return "–";
            double c = now / then - 1;
            return G.Colored(G.Pct(c, 1, true), c);
        }

        // ------------------------------------------------------------------ Markt
        void BuildMarket(RectTransform body)
        {
            var m = State.S.Market;
            var top = UiKit.HBox(body, 180, 14);
            var hist = m.IndexW.Count >= 2 ? m.IndexW : m.IndexM;
            UiKit.LineChart(top, hist, 560, 176, UiKit.Blue, Loc.T("Spiele-Index (MGT Games Index)", "Games index (MGT Games Index)"), null, null,
                m.IndexW.Count >= 2 ? Loc.T("vor 2 Jahren", "2 years ago") : "", Loc.T("heute", "today"), x => x.ToString("N0"));
            var info = UiKit.VBox(top, 2);
            UiKit.KV(info, Loc.T("Indexstand", "Index level"), m.Index.ToString("N0") + "  " + Chg(m.Index, m.IndexPrev), 170);
            double yearAgo = m.IndexM.Count >= 12 ? m.IndexM[m.IndexM.Count - 12] : (m.IndexW.Count > 0 ? m.IndexW[0] : m.Index);
            UiKit.KV(info, Loc.T("12 Monate", "12 months"), Chg(m.Index, yearAgo), 170);
            UiKit.KV(info, Loc.T("Marktphase", "Market phase"), string.IsNullOrEmpty(m.Phase) ? Loc.T("normal", "normal") : m.Phase, 170);
            UiKit.KV(info, Loc.T("Markt-KGV", "Market P/E"), m.PE.ToString("0.0"), 170, 14, Loc.T("Durchschnittliches Kurs-Gewinn-Verhältnis – bestimmt, wie teuer Gewinne an der Börse bewertet werden.", "Average price/earnings ratio – sets how richly profits are valued."));
            UiKit.KV(info, Loc.T("Stimmung", "Sentiment"), m.Mood > 0.3 ? Loc.T("Euphorie", "Euphoria") : m.Mood > 0.05 ? Loc.T("optimistisch", "optimistic") : m.Mood < -0.3 ? Loc.T("Panik", "Panic") : m.Mood < -0.05 ? Loc.T("pessimistisch", "pessimistic") : Loc.T("neutral", "neutral"), 170);
            UiKit.KV(info, Loc.T("Börsennotierte Firmen", "Listed companies"), Market.Listed.Count().ToString(), 170);

            var filter = UiKit.HBox(body, 32, 8);
            UiKit.Label(filter, Tbl.Gray(Loc.T("Spaltenköpfe anklicken zum Sortieren", "Click column headers to sort")), 13, 300);
            UiKit.Toggle(filter, Loc.T("Nur meine Beteiligungen", "Only my holdings"), _onlyMine, v => { _onlyMine = v; Rebuild(); }, 230);
            UiKit.Input(filter, _search, s => { _search = s ?? ""; Rebuild(); }, 220, 30, Loc.T("Suchen…", "Search…"));

            var head = UiKit.HBox(body, 26, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(head, "", 12, 26);
            SortHead(head, Loc.T("Firma", "Company"), 250, "market", 1);
            SortHead(head, Loc.T("Kurs", "Price"), 90, "market", 2, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Woche", "Week"), 75, "market", 3, TextAnchor.MiddleRight);
            SortHead(head, "52 W.", 75, "market", 4, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Marktkap.", "Mkt cap"), 120, "market", 5, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("KGV", "P/E"), 60, "market", 6, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Div.", "Div."), 60, "market", 7, TextAnchor.MiddleRight);
            SortHead(head, Loc.T("Mein Anteil", "My stake"), 95, "market", 8, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>CEO</b>", 13, -1);
            UiKit.Scroll(body, out var content);
            var list = Market.Listed.Where(c => !c.IsPlayer || OwnCorp.IsPublic).ToList();
            if (OwnCorp.IsPublic && !list.Contains(Market.Player)) list.Add(Market.Player);
            if (_onlyMine) list = list.Where(c => c.Held(G.PlayerId) > 0 || c.IsPlayer).ToList();
            if (!string.IsNullOrEmpty(_search)) list = list.Where(c => Market.NameOf(c).IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0 || c.Ticker.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            int sk = SortKey("market", 5, out bool desc);
            double Pe(Company c) { double e = (c.IsPlayer ? Market.PlayerProfitTTM() : c.ProfitTTM) / Math.Max(1, c.Shares); return e > 0 ? c.Price / e : 9999; }
            switch (sk)
            {
                case 1: list = Order(list, c => Market.NameOf(c), !desc).ToList(); break;
                case 2: list = Order(list, c => c.Price, desc).ToList(); break;
                case 3: list = Order(list, c => c.PrevPrice > 0 ? c.Price / c.PrevPrice : 1, desc).ToList(); break;
                case 4: list = Order(list, c => Change52(c), desc).ToList(); break;
                case 6: list = Order(list, Pe, !desc).ToList(); break;
                case 7: list = Order(list, c => c.Price > 0 ? c.DPS / c.Price : 0, desc).ToList(); break;
                case 8: list = Order(list, c => c.Stake(G.PlayerId), desc).ToList(); break;
                default: list = Order(list, c => c.MarketCap, desc).ToList(); break;
            }
            if (list.Count == 0) UiKit.NoEntry(content, Loc.T("Keine börsennotierten Firmen gefunden.", "No listed companies found."));
            foreach (var c in list.Take(150)) CompanyRow(content, c);
        }

        static double Change52(Company c)
        {
            if (c.HistW.Count < 2) return 0;
            float then = c.HistW[Math.Max(0, c.HistW.Count - 48)];
            return then > 0 ? c.Price / then - 1 : 0;
        }

        public static void CompanyRow(Transform parent, Company c)
        {
            double stake = c.Stake(G.PlayerId);
            var row = UiKit.Row(parent, 32, () => Windows.Company.Show(c.Id), c.IsPlayer || stake >= 0.5);
            UiKit.Icon(row, G.PubLogo(c.Id), 26);
            UiKit.Label(row, Market.NameOf(c) + " <size=11><color=#555555>" + c.Ticker + "</color></size>", 14, 250);
            UiKit.Label(row, G.Price(c.Price), 14, 90, TextAnchor.MiddleRight);
            UiKit.Label(row, Chg(c.Price, c.PrevPrice), 13, 75, TextAnchor.MiddleRight);
            UiKit.Label(row, G.Colored(G.Pct(Change52(c), 0, true), Change52(c)), 13, 75, TextAnchor.MiddleRight);
            UiKit.Label(row, G.MoneyShort(c.MarketCap), 13, 120, TextAnchor.MiddleRight);
            double eps = (c.IsPlayer ? Market.PlayerProfitTTM() : c.ProfitTTM) / Math.Max(1, c.Shares);
            UiKit.Label(row, eps > 0 ? (c.Price / eps).ToString("0.0") : "–", 13, 60, TextAnchor.MiddleRight);
            UiKit.Label(row, c.DPS > 0 && c.Price > 0 ? G.Pct(c.DPS / c.Price) : "–", 13, 60, TextAnchor.MiddleRight);
            UiKit.Label(row, stake > 0 ? "<b>" + G.Pct(stake, stake < 0.1 ? 2 : 1) + "</b>" : "–", 13, 95, TextAnchor.MiddleRight);
            var ceo = Ceos.Of(c);
            UiKit.Label(row, c.IsPlayer ? G.Gui ? Loc.T("Du", "You") : "" : ceo != null ? ceo.Name : "–", 12, -1);
        }

        // ------------------------------------------------------------------ Depot
        void BuildDepot(RectTransform body)
        {
            var pos = State.S.Companies.Values.Where(c => !c.IsPlayer && c.Held(G.PlayerId) > 0 && !c.Closed).ToList();
            double value = pos.Sum(c => c.Held(G.PlayerId) * (c.Listed ? c.Price : c.Fair));
            double cost = pos.Sum(c => c.MyCost);
            double divs = State.S.Companies.Values.Sum(c => c.MyDividends);
            var sum = UiKit.HBox(body, 60, 20);
            var a = UiKit.VBox(sum, 2);
            UiKit.KV(a, Loc.T("Depotwert", "Portfolio value"), "<b>" + G.MoneyShort(value) + "</b>", 200);
            UiKit.KV(a, Loc.T("Einstandswert", "Cost basis"), G.MoneyShort(cost), 200);
            var b = UiKit.VBox(sum, 2);
            UiKit.KV(b, Loc.T("Gewinn / Verlust", "Gain / loss"), G.Colored(G.MoneyShort(value - cost) + "  (" + (cost > 0 ? G.Pct(value / cost - 1, 1, true) : "–") + ")", value - cost), 200);
            UiKit.KV(b, Loc.T("Erhaltene Dividenden", "Dividends received"), G.MoneyShort(divs), 200);
            var head = UiKit.HBox(body, 22, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(head, "", 12, 26);
            UiKit.Label(head, "<b>" + Loc.T("Firma", "Company") + "</b>", 13, 240);
            UiKit.Label(head, "<b>" + Loc.T("Aktien", "Shares") + "</b>", 13, 110, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Anteil", "Stake") + "</b>", 13, 80, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Wert", "Value") + "</b>", 13, 120, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Einstand", "Cost") + "</b>", 13, 120, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>G/V</b>", 13, 120, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Status", "Status") + "</b>", 13, -1);
            UiKit.Scroll(body, out var content);
            if (pos.Count == 0) UiKit.NoEntry(content, Loc.T("Du hältst noch keine Beteiligungen. Kaufe Aktien im Markt oder investiere in Finanzierungsrunden.", "You don't hold any stakes yet. Buy shares in the market or invest in funding rounds."));
            foreach (var c in pos.OrderByDescending(x => x.Held(G.PlayerId) * x.Price))
            {
                long sh = c.Held(G.PlayerId);
                double v = sh * (c.Listed ? c.Price : c.Fair);
                var row = UiKit.Row(content, 32, () => Windows.Company.Show(c.Id), c.Stake(G.PlayerId) >= 0.5);
                UiKit.Icon(row, G.PubLogo(c.Id), 26);
                UiKit.Label(row, Market.NameOf(c), 14, 240);
                UiKit.Label(row, G.Num(sh), 13, 110, TextAnchor.MiddleRight);
                UiKit.Label(row, G.Pct(c.Stake(G.PlayerId), 2), 13, 80, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(v), 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(c.MyCost), 13, 120, TextAnchor.MiddleRight);
                UiKit.Label(row, G.Colored(G.MoneyShort(v - c.MyCost), v - c.MyCost), 13, 120, TextAnchor.MiddleRight);
                string st = c.Listed ? c.Ticker : Loc.T("privat", "private");
                if (c.Stake(G.PlayerId) >= 0.5) st += Loc.T(" · Tochter", " · subsidiary");
                UiKit.Label(row, st, 12, -1);
            }
            var shorts = ShortSelling.Positions;
            if (shorts.Count > 0)
            {
                UiKit.Header(content, Loc.T("Leerverkäufe", "Short positions"), "iconKreditMinus");
                foreach (var sp in shorts.ToList())
                {
                    var c = Market.Get(sp.CompanyId); if (c == null) continue;
                    var spos = sp;
                    double pnl = ShortSelling.Pnl(sp);
                    var row = UiKit.Row(content, 34, () => Windows.Company.Show(c.Id), false, null, pnl < 0 ? new Color(1f, 0.9f, 0.88f) : new Color(0.88f, 0.96f, 0.86f));
                    UiKit.Icon(row, G.PubLogo(c.Id), 26);
                    UiKit.Label(row, Market.NameOf(c) + Tbl.Gray(Loc.T(" · leer", " · short")), 14, 240);
                    UiKit.Label(row, "−" + G.Num(sp.Shares), 13, 110, TextAnchor.MiddleRight);
                    UiKit.Label(row, G.Price(sp.EntryPrice) + " → " + G.Price(c.Price), 13, 200, TextAnchor.MiddleRight);
                    UiKit.Label(row, G.Colored(G.MoneyShort(pnl), pnl), 13, 120, TextAnchor.MiddleRight);
                    UiKit.Button(row, Loc.T("Eindecken", "Cover"), () => Result(ShortSelling.Cover(spos, spos.Shares), Loc.T("Position geschlossen.", "Position closed.")), 130, 28);
                }
            }
            var contracts = State.S.Contracts.Where(k => k.Active && k.Investor == G.PlayerId && k.Kind != Realwirtschaft.Funding.Equity).ToList();
            if (contracts.Count > 0)
            {
                UiKit.Header(content, Loc.T("Weitere Finanzierungsverträge", "Other financing contracts"), "iconBank");
                foreach (var k in contracts)
                {
                    var row = UiKit.Row(content, 28, () => Windows.Funding.OpenTab(2));
                    UiKit.Label(row, G.PubName(k.Investee), 13, 240);
                    UiKit.Label(row, Realwirtschaft.Funding.KindName(k.Kind), 13, 160);
                    UiKit.Label(row, G.MoneyShort(k.Amount), 13, 120, TextAnchor.MiddleRight);
                    UiKit.Label(row, k.Kind == Realwirtschaft.Funding.RevShare ? Loc.T($"erhalten {G.MoneyShort(k.Repaid)} / {G.MoneyShort(k.Cap)}", $"received {G.MoneyShort(k.Repaid)} / {G.MoneyShort(k.Cap)}") : Loc.T($"{G.Pct(k.Interest)} Zinsen, offen {G.MoneyShort(k.Outstanding)}", $"{G.Pct(k.Interest)} interest, open {G.MoneyShort(k.Outstanding)}"), 12, -1);
                }
            }
        }

        // ------------------------------------------------------------------ eigene Firma
        void BuildOwn(RectTransform body)
        {
            var me = Market.Player;
            var o = State.S.Own;
            var top = UiKit.HBox(body, 210, 14);
            var left = UiKit.VBox(top, 2, 0, 470, 0);
            UiKit.Header(left, G.CompanyName + (OwnCorp.IsPublic ? " (" + me.Ticker + ", " + me.Exchange + ")" : Loc.T(" – nicht börsennotiert", " – not listed")), "iconAktien");
            double val = Market.PlayerValuation();
            UiKit.KV(left, Loc.T("Unternehmenswert (Schätzung)", "Company value (estimate)"), "<b>" + G.MoneyShort(OwnCorp.IsPublic ? me.MarketCap : val) + "</b>", 240);
            UiKit.KV(left, Loc.T("Umsatz (12 Monate)", "Revenue (12 months)"), G.MoneyShort(Market.PlayerRevenueTTM()), 240);
            UiKit.KV(left, Loc.T("Gewinn (12 Monate)", "Profit (12 months)"), G.Colored(G.MoneyShort(Market.PlayerProfitTTM()), Market.PlayerProfitTTM()), 240);
            UiKit.KV(left, Loc.T("Dein Anteil", "Your stake"), G.Pct(OwnCorp.MyStake), 240);
            UiKit.KV(left, Loc.T("Kundenvertrauen", "Customer trust"), State.S.Rep.Trust.ToString("0") + " / 100", 240);
            if (OwnCorp.IsPublic)
            {
                UiKit.KV(left, Loc.T("Aktienkurs", "Share price"), G.Price(me.Price) + "  " + Chg(me.Price, me.PrevPrice), 240);
                UiKit.KV(left, Loc.T("Konsens nächstes Quartal", "Consensus next quarter"), G.MoneyShort(o.Consensus), 240, 14, Loc.T("Gewinn, den Analysten im laufenden Quartal erwarten. Übertriffst du ihn, steigt die Aktie.", "Profit analysts expect this quarter. Beat it and the stock rises."));
                var hist = me.HistW.Count >= 2 ? me.HistW : me.HistM;
                UiKit.LineChart(top, hist, 520, 206, UiKit.Green, Loc.T("Kursverlauf", "Share price"), null, null, null, Loc.T("heute", "today"));
            }
            else
            {
                var right = UiKit.VBox(top, 2);
                UiKit.Header(right, Loc.T("Anteilseigner", "Shareholders"), "iconPlayer");
                foreach (var h in me.Holders.OrderByDescending(x => x.Value).Take(8))
                    UiKit.KV(right, G.HolderName(h.Key), G.Pct((double)h.Value / me.Shares), 260);
            }
            if (!OwnCorp.IsPublic && me.Holders.Keys.Any(Realwirtschaft.Funding.CanBuyBackFrom))
            {
                UiKit.Separator(body);
                UiKit.Header(body, Loc.T("Anteile von Investoren zurückkaufen", "Buy back investor stakes"), "iconKreditMinus");
                var payStocks = Realwirtschaft.Funding.PayableStocks().OrderByDescending(x => x.Held(G.PlayerId) * x.Price).Take(12).ToList();
                var modes = new List<string> { Loc.T("Bar bezahlen", "Pay cash"), Loc.T($"In Raten: {G.Pct(Realwirtschaft.Funding.DownPayment, 0)} sofort, Rest in {Realwirtschaft.Funding.InstallmentMonths} Monaten ({G.Pct(Realwirtschaft.Funding.InstallmentRate(), 1)} Zins)", $"Instalments: {G.Pct(Realwirtschaft.Funding.DownPayment, 0)} now, rest over {Realwirtschaft.Funding.InstallmentMonths} months ({G.Pct(Realwirtschaft.Funding.InstallmentRate(), 1)} interest)") };
                modes.AddRange(payStocks.Select(x => Loc.T("Mit Aktien von ", "With shares of ") + Market.NameOf(x) + " (" + G.MoneyShort(x.Held(G.PlayerId) * x.Price) + ")"));
                if (_payMode >= modes.Count) _payMode = 0;
                DropRow(body, Loc.T("Bezahlung", "Payment"), modes, _payMode, v => { _payMode = v; Rebuild(); }, 120, 520);
                foreach (var h in me.Holders.Where(x => Realwirtschaft.Funding.CanBuyBackFrom(x.Key)).OrderByDescending(x => x.Value).ToList())
                {
                    int id = h.Key;
                    var row = UiKit.HBox(body, 32, 8);
                    UiKit.Label(row, $"<b>{G.HolderName(id)}</b> · {G.Pct(me.Stake(id))}" + Tbl.Gray(Loc.T($" · Aufschlag {G.Pct(Realwirtschaft.Funding.BuybackPremium(id), 0)}", $" · premium {G.Pct(Realwirtschaft.Funding.BuybackPremium(id), 0)}")), 13, 360);
                    foreach (double part in new[] { 0.5, 1.0 })
                    {
                        double pp = part; double price = Realwirtschaft.Funding.BuybackPrice(id, part);
                        string lbl = (part < 1 ? Loc.T("Hälfte", "Half") : Loc.T("Alles", "All")) + " (" + G.MoneyShort(price) + ")";
                        string tip = _payMode >= 2 ? Loc.T($"Kostet {G.Num(Realwirtschaft.Funding.SharesNeeded(payStocks[_payMode - 2], price))} Aktien von {Market.NameOf(payStocks[_payMode - 2])} (5 % Abschlag auf den Kurs).", $"Costs {G.Num(Realwirtschaft.Funding.SharesNeeded(payStocks[_payMode - 2], price))} shares of {Market.NameOf(payStocks[_payMode - 2])} (5% below the price).") : null;
                        UiKit.Button(row, lbl, () =>
                        {
                            string err = _payMode == 0 ? Realwirtschaft.Funding.BuyBack(id, pp) : _payMode == 1 ? Realwirtschaft.Funding.BuyBackInstallments(id, pp) : Realwirtschaft.Funding.BuyBackWithShares(id, pp, payStocks[_payMode - 2].Id);
                            Result(err, Loc.T("Anteile zurückgekauft.", "Stake bought back."));
                        }, 200, 30, tip);
                    }
                }
                foreach (var it in State.S.X.Installments)
                    UiKit.Label(body, Tbl.Gray(Loc.T($"Raten an {it.Name}: noch {G.MoneyShort(it.Rest)} in {it.MonthsLeft} Monaten", $"Instalments to {it.Name}: {G.MoneyShort(it.Rest)} left over {it.MonthsLeft} months")), 12);
                UiKit.Para(body, Tbl.Gray(Loc.T("Investoren verkaufen zum geschätzten Unternehmenswert plus Aufschlag: im ersten Jahr 60 %, nach fünf Jahren nur noch 15 %. Der Rückkauf läuft als Kapitalfluss, nicht als Ausgabe.", "Investors sell at the estimated company value plus a premium: 60% in the first year, only 15% after five years. The buyback is a capital flow, not an expense.")), 11);
            }
            UiKit.Separator(body);
            UiKit.Scroll(body, out var content, 6);
            if (!OwnCorp.IsPublic)
            {
                if (o.Ipo != null && o.Ipo.Stage == 0)
                {
                    UiKit.Header(content, Loc.T("Börsengang läuft", "IPO in progress"), "iconAktien");
                    UiKit.KV(content, Loc.T("Börse", "Exchange"), o.Ipo.Exchange);
                    UiKit.KV(content, Loc.T("Preisspanne", "Price range"), G.Price(o.Ipo.LowPrice) + " – " + G.Price(o.Ipo.HighPrice));
                    UiKit.KV(content, Loc.T("Neue Aktien", "New shares"), G.Num(o.Ipo.NewShares) + " (" + G.Pct(o.Ipo.FloatPct, 0) + ")");
                    UiKit.KV(content, Loc.T("Erster Handelstag", "First trading day"), G.DateOf(o.Ipo.ListingWeek));
                    return;
                }
                var chk = OwnCorp.CanIpo();
                UiKit.Header(content, Loc.T("Börsengang (IPO)", "Initial public offering"), "iconAktien");
                UiKit.Para(content, Loc.T("Mit einem Börsengang verkaufst du einen Teil deiner Firma an Anleger und bekommst dafür frisches Kapital. Danach erwarten die Aktionäre Wachstum, gute Quartalszahlen und Dividenden. Bleibst du über 50 %, behältst du die Kontrolle.",
                                          "An IPO sells part of your company to investors in exchange for fresh capital. Afterwards shareholders expect growth, good quarterly results and dividends. Stay above 50% to keep control."), 13);
                if (!chk.Ok) foreach (var m in chk.Missing) UiKit.Label(content, "<color=#A40000>• " + m + "</color>", 14);
                else UiKit.Label(content, "<color=#1E7B1E>" + Loc.T("✔ Alle Voraussetzungen erfüllt.", "✔ All requirements met.") + "</color>", 14);
                Text info = null;
                SliderRow(content, Loc.T("Anteil für Anleger (Free Float)", "Share for investors (free float)"), 10, 49, (float)(_ipoFloat * 100), true, v => G.Pct(v / 100.0, 0), v => { _ipoFloat = v / 100.0; UpdateIpoInfo(info); });
                info = UiKit.Para(content, "", 14);
                UpdateIpoInfo(info);
                var row = UiKit.HBox(content, 36, 8);
                var b = UiKit.Button(row, Loc.T("Börsengang starten", "Start IPO"), () => { OwnCorp.StartIpo(_ipoFloat); Rebuild(); }, 240, 34);
                UiKit.SetInteractable(b, chk.Ok);
                return;
            }
            // börsennotiert
            UiKit.Header(content, Loc.T("Aktionärsstruktur", "Shareholder structure"), "iconPlayer");
            var parts = me.Holders.OrderByDescending(x => x.Value).Select(x => new KeyValuePair<string, double>(G.HolderName(x.Key), x.Value)).ToList();
            var sr = UiKit.HBox(content, 26, 8); UiKit.StackBar(sr, parts, 900, 22);
            int i = 0;
            foreach (var p in parts.Take(8))
            {
                var r = UiKit.HBox(content, 20, 6);
                var sw = UiKit.Icon(r, null, 14); sw.color = UiKit.StackColor(i++);
                UiKit.Label(r, p.Key, 13, 300); UiKit.Label(r, G.Pct(p.Value / me.Shares), 13, -1);
            }
            UiKit.Separator(content);
            var satRow = UiKit.HBox(content, 26, 8);
            UiKit.Label(satRow, Loc.T("Aktionärszufriedenheit", "Shareholder satisfaction"), 14, 240);
            UiKit.Bar(satRow, (float)(o.Satisfaction / 100), UiKit.ValueColor(o.Satisfaction / 100), o.Satisfaction.ToString("0"), 220, 18);
            UiKit.Label(satRow, o.Satisfaction < 35 ? Loc.T("<color=#A40000>Unruhe – Hauptversammlung könnte unangenehm werden</color>", "<color=#A40000>Unrest – the AGM could get rough</color>") : "", 13, -1);

            UiKit.Header(content, Loc.T("Dividendenpolitik", "Dividend policy"), "iconDollar");
            if (_payout < 0) _payout = o.Payout;
            SliderRow(content, Loc.T("Ausschüttungsquote vom Jahresgewinn", "Payout ratio of annual profit"), 0, 80, (float)(_payout * 100), true, v => G.Pct(v / 100.0, 0), v => { _payout = v / 100.0; o.Payout = _payout; });
            UiKit.Label(content, Loc.T($"Letzte Dividende: {G.Price(me.DPS)} je Aktie. Nur der Anteil externer Aktionäre ({G.Pct(OwnCorp.External)}) verlässt die Firma.", $"Last dividend: {G.Price(me.DPS)} per share. Only outside shareholders' part ({G.Pct(OwnCorp.External)}) leaves the company."), 13);

            UiKit.Header(content, Loc.T("Kapitalmaßnahmen", "Capital measures"), "iconBank");
            Text bbInfo = null;
            SliderRow(content, Loc.T("Aktienrückkauf (Anteil aller Aktien)", "Buyback (share of all stock)"), 1, 20, (float)(_buyback * 100), true, v => G.Pct(v / 100.0, 0), v => { _buyback = v / 100.0; if (bbInfo) bbInfo.text = BuybackInfo(); });
            var bbRow = UiKit.HBox(content, 34, 8);
            bbInfo = UiKit.Label(bbRow, BuybackInfo(), 13, 520);
            UiKit.Button(bbRow, Loc.T("Rückkauf durchführen", "Execute buyback"), () => Result(OwnCorp.Buyback((long)(me.Shares * _buyback)), Loc.T("Rückkauf durchgeführt.", "Buyback executed.")), 220, 32);
            Text ciInfo = null;
            SliderRow(content, Loc.T("Kapitalerhöhung (neue Aktien)", "Capital increase (new shares)"), 2, 30, (float)(_capInc * 100), true, v => G.Pct(v / 100.0, 0), v => { _capInc = v / 100.0; if (ciInfo) ciInfo.text = CapInfo(); });
            var ciRow = UiKit.HBox(content, 34, 8);
            ciInfo = UiKit.Label(ciRow, CapInfo(), 13, 520);
            UiKit.Button(ciRow, Loc.T("Kapital erhöhen", "Raise capital"), () => Result(OwnCorp.CapitalIncrease(_capInc), Loc.T("Kapitalerhöhung durchgeführt.", "Capital increase done.")), 220, 32);
            var dlRow = UiKit.HBox(content, 34, 8);
            UiKit.Label(dlRow, Loc.T($"Delisting: alle externen Aktien mit 20 % Prämie zurückkaufen ({G.MoneyShort(OwnCorp.DelistCost())}).", $"Delisting: buy back all outside shares at a 20% premium ({G.MoneyShort(OwnCorp.DelistCost())})."), 13, 520);
            UiKit.Button(dlRow, Loc.T("Von der Börse nehmen", "Delist"), () => Result(OwnCorp.Delist(), Loc.T("Firma von der Börse genommen.", "Company delisted.")), 220, 32);
        }

        string BuybackInfo()
        {
            var me = Market.Player;
            long sh = (long)(me.Shares * _buyback);
            return Loc.T($"{G.Num(sh)} Aktien für ca. {G.MoneyShort(OwnCorp.BuybackCost(sh))} – dein Anteil steigt.", $"{G.Num(sh)} shares for about {G.MoneyShort(OwnCorp.BuybackCost(sh))} – your stake rises.");
        }

        string CapInfo()
        {
            var me = Market.Player;
            long ns = (long)(me.Shares * _capInc);
            double proceeds = ns * me.Price * 0.92 * 0.97;
            double after = me.Held(G.PlayerId) / (double)(me.Shares + ns);
            return Loc.T($"Erlös ca. {G.MoneyShort(proceeds)}, dein Anteil sinkt auf {G.Pct(after)}.", $"Proceeds about {G.MoneyShort(proceeds)}, your stake falls to {G.Pct(after)}.");
        }

        void UpdateIpoInfo(Text t)
        {
            if (!t) return;
            OwnCorp.PriceRange(_ipoFloat, out double lo, out double hi, out long ns);
            t.text = Loc.T($"Preisspanne ca. {G.Price(lo)} – {G.Price(hi)} · {G.Num(ns)} neue Aktien · Erlös ca. {G.MoneyShort(ns * lo * 0.94)} – {G.MoneyShort(ns * hi * 0.94)} (nach 6 % Bankgebühren) · Dein Anteil danach: {G.Pct(1 - _ipoFloat)}",
                           $"Price range about {G.Price(lo)} – {G.Price(hi)} · {G.Num(ns)} new shares · proceeds about {G.MoneyShort(ns * lo * 0.94)} – {G.MoneyShort(ns * hi * 0.94)} (after 6% bank fees) · your stake afterwards: {G.Pct(1 - _ipoFloat)}");
        }

        // ------------------------------------------------------------------ CEOs
        void BuildCeos(RectTransform body)
        {
            var head = UiKit.HBox(body, 22, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(head, "", 12, 26);
            UiKit.Label(head, "<b>CEO</b>", 13, 200);
            UiKit.Label(head, "<b>" + Loc.T("Firma", "Company") + "</b>", 13, 200);
            UiKit.Label(head, "<b>" + Loc.T("Seit", "Since") + "</b>", 13, 90);
            UiKit.Label(head, "<b>" + Loc.T("Profil", "Profile") + "</b>", 13, 150);
            UiKit.Label(head, "<b>V / M / F / C</b>", 13, 130, TextAnchor.MiddleCenter);
            UiKit.Label(head, "<b>Ø " + Loc.T("Wertung", "Rating") + "</b>", 13, 80, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Druck", "Pressure") + "</b>", 13, -1);
            UiKit.Scroll(body, out var content);
            var list = State.S.Ceos.Values.Where(x => x.CompanyId >= 0 && Market.Get(x.CompanyId) != null && !Market.Get(x.CompanyId).Closed)
                .OrderByDescending(x => Market.Get(x.CompanyId).Listed ? Market.Get(x.CompanyId).MarketCap : Market.Get(x.CompanyId).PrivateValue).Take(200);
            foreach (var x in list)
            {
                var c = Market.Get(x.CompanyId);
                var row = UiKit.Row(content, 30, () => Windows.Company.Show(c.Id), c.Stake(G.PlayerId) >= 0.5,
                    Loc.T($"Vision {x.Vision} · Management {x.Mgmt} · Finanzen {x.Finance} · Charisma {x.Charisma}\nAlter {x.Age} · Ansehen {x.Reputation:0}", $"Vision {x.Vision} · Management {x.Mgmt} · Finance {x.Finance} · Charisma {x.Charisma}\nAge {x.Age} · Reputation {x.Reputation:0}"));
                UiKit.Icon(row, G.PubLogo(c.Id), 24);
                UiKit.Label(row, (x.Real ? "<b>" + x.Name + "</b>" : x.Name), 13, 200);
                UiKit.Label(row, Market.NameOf(c), 13, 200);
                UiKit.Label(row, x.StartWeek >= 0 ? G.MonthYear(x.StartWeek) : (x.PlanStartYear > 0 ? x.PlanStartYear.ToString() : "–"), 12, 90);
                UiKit.Label(row, Ceos.Profile(x), 12, 150);
                UiKit.Label(row, $"{x.Vision} / {x.Mgmt} / {x.Finance} / {x.Charisma}", 12, 130, TextAnchor.MiddleCenter);
                UiKit.Label(row, x.Games > 0 ? x.AvgReview.ToString("0") + " %" : "–", 12, 80, TextAnchor.MiddleRight);
                UiKit.Bar(row, (float)(c.Pressure / 100), UiKit.ValueColor(1 - c.Pressure / 100), c.Pressure.ToString("0"), 110, 16);
            }
            UiKit.Label(body, Loc.T("Fett = reale Person zu ihrer echten Amtszeit. V = Vision, M = Management, F = Finanzen, C = Charisma.", "Bold = real person during their real tenure. V = vision, M = management, F = finance, C = charisma."), 12);
        }

        // ------------------------------------------------------------------ Nachrichten
        void BuildNews(RectTransform body)
        {
            UiKit.Scroll(body, out var content, 2);
            var items = News.Latest(150).ToList();
            if (items.Count == 0) UiKit.NoEntry(content, Loc.T("Noch keine Meldungen.", "No news yet."));
            foreach (var n in items)
            {
                var row = UiKit.Row(content, 28, n.CompanyId >= 0 && Market.Get(n.CompanyId) != null && n.CompanyId != G.PlayerId ? (Action)(() => Windows.Company.Show(n.CompanyId)) : null, n.Kind == News.Own);
                UiKit.Label(row, G.MonthYear(n.Week), 12, 90);
                UiKit.Label(row, n.Text, 13, -1);
            }
        }
    }
}
