using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Firmendetails: Kurs, Kennzahlen, Aktionäre, CEO, Handel und Übernahme.</summary>
    public class CompanyDetail : ModWindow
    {
        int _id = -1;
        bool _long;
        double _qty = 0.01;          // Anteil an allen Aktien
        double _premium = 0.25;
        bool _majority = true;
        double _lobby;
        int _cand = -1;
        bool _takeoverFocus;

        protected override string Title { get { var c = Market.Get(_id); return c != null ? Market.NameOf(c) : ""; } }
        protected override string IconName => "iconPublisher";
        protected override Vector2 Size => new Vector2(1140, 800);

        public void Show(int id) { _id = id; _takeoverFocus = false; _cand = -1; Open(); }

        protected override void Build(RectTransform body)
        {
            var c = Market.Get(_id);
            if (c == null) { UiKit.NoEntry(body, "?"); return; }
            if (c.IsPlayer) { Close(); Windows.Stock.SetTab(2); Windows.Stock.Open(); return; }
            var p = G.Pub(c.Id);
            var cols = UiKit.HBox(body, -1, 14);
            UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 4, 0, 560, 0);
            var right = UiKit.VBox(cols, 4);
            BuildLeft(left, c, p);
            UiKit.Scroll(right, out var rc, 5);
            BuildRight(rc, c, p);
        }

        void BuildLeft(RectTransform left, Company c, publisherScript p)
        {
            var head = UiKit.HBox(left, 54, 10);
            UiKit.Icon(head, G.PubLogo(c.Id), 50);
            var hv = UiKit.VBox(head, 0);
            string kind = p ? (p.developer && p.publisher ? Loc.T("Entwickler & Publisher", "Developer & publisher") : p.publisher ? "Publisher" : Loc.T("Entwickler", "Developer")) : "";
            UiKit.Label(hv, "<b>" + Market.NameOf(c) + "</b>  " + (c.Listed ? "<color=#1E4F9A>" + c.Ticker + " · " + c.Exchange + "</color>" : "<color=#666666>" + (c.Delisted ? Loc.T("nicht mehr börsennotiert", "delisted") : Loc.T("privat", "private")) + "</color>"), 17);
            string stars = p ? new string('★', Mathf.Clamp(Mathf.RoundToInt(p.stars / 20f), 0, 5)) : "";
            UiKit.Label(hv, kind + "  <color=#C08A00>" + stars + "</color>" + (p && G.IsMySub(p) ? Loc.T("  · deine Tochterfirma", "  · your subsidiary") : "") + (c.ParentId >= 0 ? Loc.T("  · gehört zu ", "  · owned by ") + G.PubName(c.ParentId) : ""), 13);

            if (c.Listed)
            {
                var tg = UiKit.HBox(left, 28, 6);
                UiKit.Button(tg, Loc.T("2 Jahre (wöchentlich)", "2 years (weekly)"), () => { _long = false; Rebuild(); }, 200, 26);
                UiKit.Button(tg, Loc.T("Gesamt (monatlich)", "All (monthly)"), () => { _long = true; Rebuild(); }, 200, 26);
                var data = _long && c.HistM.Count > 2 ? (IList<float>)c.HistM : c.HistW;
                var row = UiKit.HBox(left, 200, 0);
                UiKit.LineChart(row, data, 556, 196, UiKit.Blue, Loc.T("Kurs", "Price"), null, null, _long && c.HistMStart >= 0 ? G.MonthYear(c.HistMStart) : null, Loc.T("heute", "today"));
            }
            double rev = c.RevTTM, prof = c.ProfitTTM;
            UiKit.KV(left, Loc.T("Kurs / Wert je Aktie", "Price / value per share"), (c.Listed ? G.Price(c.Price) + "   " : "") + Loc.T("fair ca. ", "fair approx. ") + G.Price(c.Fair), 230);
            UiKit.KV(left, c.Listed ? Loc.T("Marktkapitalisierung", "Market cap") : Loc.T("Unternehmenswert", "Company value"), "<b>" + G.MoneyShort(c.Listed ? c.MarketCap : c.PrivateValue) + "</b>", 230);
            UiKit.KV(left, Loc.T("Umsatz (12 Monate)", "Revenue (12 months)"), G.MoneyShort(rev) + (c.PrevYRev > 0 && c.LastYRev > 0 ? "  (" + G.Colored(G.Pct(c.LastYRev / c.PrevYRev - 1, 0, true), c.LastYRev - c.PrevYRev) + Loc.T(" ggü. Vorjahr)", " y/y)") : ""), 230);
            UiKit.KV(left, Loc.T("Gewinn (12 Monate)", "Profit (12 months)"), G.Colored(G.MoneyShort(prof), prof), 230);
            double eps = prof / Math.Max(1, c.Shares);
            if (c.Listed) UiKit.KV(left, Loc.T("KGV / Dividende", "P/E / dividend"), (eps > 0 ? (c.Price / eps).ToString("0.0") : "–") + "  /  " + (c.DPS > 0 ? G.Price(c.DPS) + " (" + G.Pct(c.DPS / c.Price) + ")" : "–"), 230);
            UiKit.KV(left, Loc.T("Barmittel / Schulden", "Cash / debt"), G.MoneyShort(c.Cash) + "  /  " + G.MoneyShort(c.Debt), 230);
            UiKit.KV(left, Loc.T("Mitarbeiter (geschätzt)", "Employees (est.)"), G.Num(c.Employees), 230);
            UiKit.KV(left, Loc.T("Gegründet", "Founded"), c.FoundedYear + (c.Listed ? Loc.T(" · Börsengang ", " · IPO ") + G.MonthYear(c.ListedWeek) : ""), 230);
            UiKit.Header(left, Loc.T("Letzte Spiele", "Recent games"), "iconGames");
            var games = G.AllGames.Where(g => (g.developerID == c.Id || g.publisherID == c.Id) && !g.inDevelopment && g.reviewTotal > 0)
                .OrderByDescending(g => g.date_year * 12 + g.date_month).Take(6).ToList();
            foreach (var g in games)
            {
                var r = UiKit.HBox(left, 20, 6);
                UiKit.Label(r, g.GetNameSimple(), 13, 300);
                UiKit.Label(r, g.date_year.ToString(), 12, 50);
                UiKit.Label(r, G.Colored(g.reviewTotal + " %", g.reviewTotal - 65), 13, 60);
                UiKit.Label(r, G.Num(g.sellsTotal), 12, -1);
            }
            var dev = G.AllGames.FirstOrDefault(g => g.developerID == c.Id && g.inDevelopment);
            if (dev) UiKit.Label(left, Loc.T("In Entwicklung: ", "In development: ") + (dev.angekuendigt ? dev.GetNameSimple() : Loc.T("unangekündigtes Projekt", "unannounced project")) + " (" + G.SizeName(dev.gameSize) + ")", 13);
        }

        void ShortSection(RectTransform rc, Company c)
        {
            UiKit.Header(rc, Loc.T("Leerverkauf", "Short selling"), "iconKreditMinus");
            var pos = ShortSelling.Of(c);
            string why = ShortSelling.CanShort(c);
            UiKit.Label(rc, Tbl.Gray(Loc.T($"Leihgebühr {G.Pct(ShortSelling.FeeRate(c), 1)} p. a. · leerverkauft {G.Pct(ShortSelling.ShortInterest(c), 1)} der handelbaren Aktien · noch leihbar {G.Num(ShortSelling.Borrowable(c))}",
                $"Borrow fee {G.Pct(ShortSelling.FeeRate(c), 1)} p.a. · {G.Pct(ShortSelling.ShortInterest(c), 1)} of tradable shares sold short · still borrowable {G.Num(ShortSelling.Borrowable(c))}")), 12);
            if (pos != null)
            {
                double pnl = ShortSelling.Pnl(pos);
                UiKit.Label(rc, Loc.T($"Deine Position: {G.Num(pos.Shares)} Aktien zu {G.Price(pos.EntryPrice)} · Ergebnis ", $"Your position: {G.Num(pos.Shares)} shares at {G.Price(pos.EntryPrice)} · result ") + G.Colored(G.MoneyShort(pnl), pnl) + Tbl.Gray(Loc.T($" (Gebühren {G.MoneyShort(pos.FeesPaid)})", $" (fees {G.MoneyShort(pos.FeesPaid)})")), 13);
                var cr = UiKit.HBox(rc, 34, 8);
                UiKit.Button(cr, Loc.T("Hälfte eindecken", "Cover half"), () => Result(ShortSelling.Cover(pos, pos.Shares / 2), Loc.T("Eingedeckt.", "Covered.")), 180, 32);
                UiKit.Button(cr, Loc.T("Alles eindecken", "Cover all"), () => Result(ShortSelling.Cover(pos, pos.Shares), Loc.T("Position geschlossen.", "Position closed.")), 180, 32);
            }
            if (why != null) { UiKit.Label(rc, Tbl.Gray(why), 12); return; }
            var sr = UiKit.HBox(rc, 34, 8);
            UiKit.Button(sr, Loc.T("Leerverkaufen (Menge vom Regler)", "Sell short (slider amount)"), () => Result(ShortSelling.Open(c, Math.Min(ShortSelling.Borrowable(c), (long)(c.Shares * _qty))), Loc.T("Leerverkauf ausgeführt.", "Short sale executed.")), 330, 32,
                Loc.T("Menge wie beim Regler oben. Du brauchst die Hälfte des Erlöses als Sicherheit. Steigt der Kurs 50 % über den Einstieg, kommt ein Nachschuss; ab +150 % wird zwangsweise eingedeckt.", "Amount as set with the slider above. You need half the proceeds as collateral. If the price rises 50% above entry a margin call follows; at +150% the position is closed by force."));
            UiKit.Separator(rc);
        }

        void BuildRight(RectTransform rc, Company c, publisherScript p)
        {
            long mine = c.Held(G.PlayerId);
            double stake = c.Stake(G.PlayerId);
            // ---------------- Aktionäre
            UiKit.Header(rc, Loc.T("Wer besitzt Anteile?", "Who owns shares?"), "iconPlayer");
            var parts = c.Holders.OrderByDescending(x => x.Value).Select(x => new KeyValuePair<string, double>(G.HolderName(x.Key), x.Value)).ToList();
            var sr = UiKit.HBox(rc, 24, 0); UiKit.StackBar(sr, parts, 500, 20);
            int i = 0;
            foreach (var h in c.Holders.OrderByDescending(x => x.Value).Take(8))
            {
                var r = UiKit.HBox(rc, 20, 6);
                var sw = UiKit.Icon(r, null, 12); sw.color = UiKit.StackColor(i++);
                UiKit.Label(r, (h.Key == G.PlayerId ? "<b>" : "") + G.HolderName(h.Key) + (h.Key == G.PlayerId ? "</b>" : ""), 13, 280);
                UiKit.Label(r, G.Pct((double)h.Value / c.Shares, 2), 13, 80, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Num(h.Value), 12, -1, TextAnchor.MiddleRight);
            }
            if (mine > 0) UiKit.Label(rc, Loc.T($"Deine Position: {G.Num(mine)} Aktien ({G.Pct(stake, 2)}), Wert {G.MoneyShort(mine * (c.Listed ? c.Price : c.Fair))}, Einstand {G.MoneyShort(c.MyCost)}, Dividenden {G.MoneyShort(c.MyDividends)}.",
                                                $"Your position: {G.Num(mine)} shares ({G.Pct(stake, 2)}), value {G.MoneyShort(mine * (c.Listed ? c.Price : c.Fair))}, cost {G.MoneyShort(c.MyCost)}, dividends {G.MoneyShort(c.MyDividends)}."), 13);
            UiKit.Label(rc, RightsText(stake), 12, -1, TextAnchor.MiddleLeft, new Color(0.25f, 0.25f, 0.35f));
            UiKit.Separator(rc);

            // ---------------- CEO
            var ceo = Ceos.Of(c);
            UiKit.Header(rc, "CEO" + (ceo != null ? ": " + ceo.Name : ""), "iconCEO");
            if (ceo != null)
            {
                UiKit.Label(rc, Ceos.Profile(ceo) + Loc.T($" · {ceo.Age} Jahre · im Amt seit {(ceo.StartWeek >= 0 ? G.MonthYear(ceo.StartWeek) : "?")}", $" · age {ceo.Age} · in office since {(ceo.StartWeek >= 0 ? G.MonthYear(ceo.StartWeek) : "?")}") + (ceo.Real ? Loc.T(" · reale Person", " · real person") : ""), 13);
                SkillRow(rc, "Vision", ceo.Vision, Loc.T("Qualität der Spiele", "Game quality"));
                SkillRow(rc, "Management", ceo.Mgmt, Loc.T("Kosten, Bugs, Planbarkeit", "Costs, bugs, predictability"));
                SkillRow(rc, Loc.T("Finanzen", "Finance"), ceo.Finance, Loc.T("Budgeteffizienz, Bilanz", "Budget efficiency, balance sheet"));
                SkillRow(rc, "Charisma", ceo.Charisma, Loc.T("Hype, Investoren", "Hype, investors"));
                var pr = UiKit.HBox(rc, 22, 8);
                UiKit.Label(pr, Loc.T("Druck durch Aktionäre", "Shareholder pressure"), 13, 200);
                UiKit.Bar(pr, (float)(c.Pressure / 100), UiKit.ValueColor(1 - c.Pressure / 100), c.Pressure.ToString("0"), 200, 16);
                if (ceo.Games > 0) UiKit.Label(rc, Loc.T($"Bilanz: {ceo.Games} Spiele, Ø Wertung {ceo.AvgReview:0} %", $"Track record: {ceo.Games} games, avg rating {ceo.AvgReview:0}%"), 12);
            }
            bool controls = p && G.IsMySub(p);
            if (controls)
                UiKit.Label(rc, Loc.T("Als Mehrheitseigner bestimmst du die Studioleitung im Fenster „Tochterfirmen-Aufträge“.", "As majority owner you appoint the studio head in the \"Subsidiary orders\" window."), 13);
            else if (stake >= 0.05 && ceo != null)
            {
                UiKit.Label(rc, "<b>" + Loc.T("Außerordentliche Hauptversammlung: CEO abberufen", "Extraordinary general meeting: remove CEO") + "</b>", 14);
                Text pred = null;
                SliderRow(rc, Loc.T("Budget für Aktionärsbündnis", "Budget for shareholder alliance"), 0, 100, (float)(_lobby / Math.Max(1, MaxLobby(c)) * 100), true,
                    v => G.MoneyShort(MaxLobby(c) * v / 100), v => { _lobby = MaxLobby(c) * v / 100; if (pred) pred.text = VoteText(c); }, 220, 200);
                pred = UiKit.Label(rc, VoteText(c), 13);
                var cands = Ceos.Candidates(c);
                if (stake >= 0.25 || c.Holders.OrderByDescending(x => x.Value).First().Key == G.PlayerId)
                {
                    var opts = new List<string> { Loc.T("Nachfolge: Aufsichtsrat entscheidet", "Successor: board decides") };
                    opts.AddRange(cands.Select(x => $"{x.Name} – {Ceos.Profile(x)} (V{x.Vision} M{x.Mgmt} F{x.Finance} C{x.Charisma})"));
                    DropRow(rc, Loc.T("Nachfolger vorschlagen", "Propose successor"), opts, _cand + 1, v => _cand = v - 1, 200, 330);
                }
                var br = UiKit.HBox(rc, 34, 8);
                UiKit.Button(br, Loc.T("Hauptversammlung einberufen", "Call meeting"), () =>
                {
                    int candId = -1;
                    if (_cand >= 0 && _cand < cands.Count) { var x = cands[_cand]; Ceos.Register(x); candId = x.Id; }
                    var res = Market.ExecuteFireVote(c, _lobby, candId);
                    _lobby = 0; _cand = -1;
                    Result(null, res.Passed ? Loc.T($"Abberufung erfolgreich ({G.Pct(res.YesPct, 0)} Zustimmung).", $"Removal passed ({G.Pct(res.YesPct, 0)} in favour).") : Loc.T($"Abberufung gescheitert ({G.Pct(res.YesPct, 0)} Zustimmung).", $"Removal failed ({G.Pct(res.YesPct, 0)} in favour)."));
                }, 300, 32, Loc.T($"Kosten der Versammlung: {G.MoneyShort(Market.EgmCost(c))} plus Bündnisbudget", $"Meeting cost: {G.MoneyShort(Market.EgmCost(c))} plus alliance budget"));
            }
            else if (ceo != null) UiKit.Label(rc, Loc.T("Ab 5 % Anteil kannst du eine Hauptversammlung einberufen und den CEO abwählen lassen.", "With a 5% stake you can call a meeting to remove the CEO."), 12);
            UiKit.Separator(rc);

            // ---------------- Handel
            if (c.Listed && !c.Delisted)
            {
                UiKit.Header(rc, Loc.T("Aktien handeln", "Trade shares"), "iconDollar");
                Text quote = null;
                long avail = Market.Available(c);
                float maxPct = (float)Math.Min(100, Math.Max(0.01, (avail + mine) / (double)c.Shares * 100));
                SliderRow(rc, Loc.T("Menge (Anteil aller Aktien)", "Amount (share of all stock)"), 0.01f, maxPct, (float)Math.Min(_qty * 100, maxPct), false,
                    v => G.Pct(v / 100.0, 2), v => { _qty = v / 100.0; if (quote) quote.text = QuoteText(c); }, 220, 220);
                quote = UiKit.Label(rc, QuoteText(c), 13);
                var tr = UiKit.HBox(rc, 34, 8);
                UiKit.Button(tr, Loc.T("Kaufen", "Buy"), () =>
                {
                    long n = (long)(c.Shares * _qty);
                    string err = Market.Buy(c, n);
                    if (err == "MANDATORY") { _takeoverFocus = true; _premium = Math.Max(0, Market.MandatoryMinPrice(c) / c.Price - 1); Result(Loc.T("Ab 30 % ist ein Pflichtangebot an alle Aktionäre nötig – siehe unten.", "Crossing 30% requires a mandatory offer to all shareholders – see below.")); return; }
                    Result(err, Loc.T("Kauf ausgeführt.", "Purchase executed."));
                }, 150, 32);
                UiKit.Button(tr, Loc.T("Verkaufen", "Sell"), () => Result(Market.Sell(c, Math.Min(mine, (long)(c.Shares * _qty))), Loc.T("Verkauf ausgeführt.", "Sale executed.")), 150, 32);
                UiKit.Button(tr, Loc.T("Alles verkaufen", "Sell all"), () => Result(Market.Sell(c, mine), Loc.T("Position verkauft.", "Position sold.")), 160, 32);
                UiKit.Separator(rc);

                // ---------------- Leerverkauf (seit 1.8)
                if (ShortSelling.On) ShortSection(rc, c);

                // ---------------- Übernahme
                UiKit.Header(rc, _takeoverFocus ? Loc.T("Pflicht-/Übernahmeangebot", "Mandatory / takeover offer") : Loc.T("Übernahmeangebot an alle Aktionäre", "Tender offer to all shareholders"), "iconFirmaAufwerten");
                if (Market.MandatoryOfferRule(c))
                    UiKit.Label(rc, Loc.T($"Firmensitz außerhalb der USA: Wer 30 % überschreitet, muss allen ein Angebot zu mindestens {G.Price(Market.MandatoryMinPrice(c))} machen.", $"Seat outside the USA: crossing 30% requires an offer to everyone at no less than {G.Price(Market.MandatoryMinPrice(c))}."), 12);
                Text tinfo = null;
                SliderRow(rc, Loc.T("Prämie auf den Kurs", "Premium on share price"), 0, 100, (float)(_premium * 100), true, v => G.Pct(v / 100.0, 0),
                    v => { _premium = v / 100.0; if (tinfo) tinfo.text = TenderText(c); }, 220, 220);
                UiKit.Toggle(rc, Loc.T("Nur wenn ich danach mindestens 50 % halte", "Only if I end up with at least 50%"), _majority, v => { _majority = v; if (tinfo) tinfo.text = TenderText(c); }, 420);
                tinfo = UiKit.Label(rc, TenderText(c), 13);
                var tb = UiKit.HBox(rc, 34, 8);
                UiKit.Button(tb, Loc.T("Angebot veröffentlichen", "Publish offer"), () =>
                {
                    var res = Market.Tender(c, c.Price * (1 + _premium), _majority, true);
                    _takeoverFocus = false;
                    Result(res.Success ? null : res.Msg, res.Success ? res.Msg : null);
                }, 260, 32);
                if (stake >= 0.9) UiKit.Button(tb, Loc.T($"Squeeze-out ({G.MoneyShort(Market.SqueezeOutCost(c))})", $"Squeeze-out ({G.MoneyShort(Market.SqueezeOutCost(c))})"), () => Result(Market.SqueezeOut(c), Loc.T("Squeeze-out abgeschlossen.", "Squeeze-out complete.")), 280, 32);
            }
            else if (!c.Closed && p && !G.IsMySub(p))
            {
                UiKit.Header(rc, Loc.T("Beteiligen", "Invest"), "iconDollar");
                var round = Realwirtschaft.Funding.OpenNpcRounds.FirstOrDefault(r => r.CompanyId == c.Id);
                UiKit.Para(rc, round != null
                    ? Loc.T($"{Market.NameOf(c)} sucht gerade Kapital ({G.MoneyShort(round.Target)}). Du kannst im Fenster „Finanzierungsrunden“ ein Angebot machen.", $"{Market.NameOf(c)} is raising capital ({G.MoneyShort(round.Target)}). Make an offer in the \"Funding rounds\" window.")
                    : Loc.T("Diese Firma ist nicht börsennotiert. Beteiligen kannst du dich, wenn sie eine Finanzierungsrunde startet – oder du kaufst sie komplett über das Spielmenü (Publisher & Entwickler).", "This company is private. You can invest when it opens a funding round – or buy it outright via the game's menu (Publishers & Developers)."), 13);
                if (round != null) UiKit.Button(rc, Loc.T("Zur Finanzierungsrunde", "Go to funding round"), () => Windows.Funding.OpenTab(1, round.Id), 260, 32);
            }
            UiKit.Separator(rc);
            UiKit.Header(rc, Loc.T("Meldungen", "News"), "iconInfo");
            foreach (var n in News.Latest(8, -1, c.Id)) UiKit.Label(rc, "<size=11>" + G.MonthYear(n.Week) + "</size>  " + n.Text, 12);
        }

        static void SkillRow(Transform parent, string name, int v, string tip)
        {
            var r = UiKit.HBox(parent, 20, 8);
            UiKit.Label(r, name, 13, 120);
            UiKit.Bar(r, v / 100f, UiKit.ValueColor(v / 100.0), v.ToString(), 200, 14);
            UiKit.Label(r, "<size=11><color=#666666>" + tip + "</color></size>", 11, -1);
        }

        static string RightsText(double s)
        {
            if (s >= 0.9) return Loc.T("≥ 90 %: Squeeze-out möglich – Rest zwangsweise übernehmen.", "≥ 90%: squeeze-out possible.");
            if (s >= 0.75) return Loc.T("≥ 75 %: Beherrschung – du kannst die Firma umbauen und von der Börse nehmen.", "≥ 75%: full control – you can restructure and delist.");
            if (s >= 0.5) return Loc.T("≥ 50 %: Kontrolle – die Firma ist deine Tochterfirma und entwickelt nur noch auf Auftrag.", "≥ 50%: control – the company is your subsidiary and develops on order only.");
            if (s >= 0.25) return Loc.T("≥ 25 %: Sperrminorität und Sitz im Aufsichtsrat – du kannst Nachfolger vorschlagen.", "≥ 25%: blocking minority and board seat – you can propose successors.");
            if (s >= 0.05) return Loc.T("≥ 5 %: Du kannst eine außerordentliche Hauptversammlung einberufen.", "≥ 5%: you can call an extraordinary general meeting.");
            return Loc.T("Mehr Anteile = mehr Mitsprache: 5 % Hauptversammlung, 25 % Sperrminorität, 50 % Kontrolle, 90 % Squeeze-out.", "More shares = more say: 5% meeting, 25% blocking minority, 50% control, 90% squeeze-out.");
        }

        static double MaxLobby(Company c) => Math.Max(100000 * Econ.Cpi(), (c.Listed ? c.MarketCap : c.PrivateValue) * 0.004);

        string VoteText(Company c)
        {
            var r = Market.PredictFireVote(c, _lobby);
            return Loc.T($"Erwartete Zustimmung: <b>{G.Pct(r.YesPct, 0)}</b> (nötig > 50 %) · Kosten {G.MoneyShort(Market.EgmCost(c) + _lobby)}",
                         $"Expected support: <b>{G.Pct(r.YesPct, 0)}</b> (needs > 50%) · cost {G.MoneyShort(Market.EgmCost(c) + _lobby)}");
        }

        string QuoteText(Company c)
        {
            long n = (long)(c.Shares * _qty);
            double cost = Market.QuoteBuy(c, n, out double fee);
            double proceeds = Market.QuoteSell(c, Math.Min(n, c.Held(G.PlayerId)), out double fee2);
            return Loc.T($"{G.Num(n)} Aktien · Kauf ca. {G.MoneyShort(cost + fee)} (inkl. Kurseinfluss {G.Pct(Market.Impact(c, n) / 2)} und Gebühren) · Verkauf ca. {G.MoneyShort(proceeds - fee2)}",
                         $"{G.Num(n)} shares · buy about {G.MoneyShort(cost + fee)} (incl. {G.Pct(Market.Impact(c, n) / 2)} price impact and fees) · sell about {G.MoneyShort(proceeds - fee2)}");
        }

        string TenderText(Company c)
        {
            var r = Market.Tender(c, c.Price * (1 + _premium), _majority, false);
            string s = Loc.T($"Angebotspreis {G.Price(c.Price * (1 + _premium))} · erwartet angedient: {G.Num(r.Tendered)} Aktien · Anteil danach ca. <b>{G.Pct(r.StakeAfter)}</b> · Kosten ca. {G.MoneyShort(r.Cost + r.Fee)}",
                             $"Offer price {G.Price(c.Price * (1 + _premium))} · expected tendered: {G.Num(r.Tendered)} shares · stake afterwards about <b>{G.Pct(r.StakeAfter)}</b> · cost about {G.MoneyShort(r.Cost + r.Fee)}");
            if (!r.Success) s += "\n<color=#A40000>" + r.Msg + "</color>";
            return s;
        }
    }
}
