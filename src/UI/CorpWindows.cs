using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Katalog, Comeback-Updates und Kundenvertrauen.</summary>
    public class CatalogWindow : ModWindow
    {
        protected override string Title => Loc.T("Katalog & Updates", "Back catalogue & updates");
        protected override string IconName => "iconArchiv";
        int _saleId = -1; double _saleDisc = 0.5; int _saleWeeks = 2;
        static string L(string s) => Subsidiaries.L(s);

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Katalog", "Catalogue"), Loc.T("Große Updates", "Major updates"), Loc.T("Kundenvertrauen", "Customer trust") });
            if (Tab == 0) BuildCatalog(body); else if (Tab == 1) BuildUpdates(body); else BuildTrust(body);
        }

        void BuildCatalog(RectTransform body)
        {
            var entries = State.S.Catalog.Values.Where(e => !e.Npc).Select(e => new { e, g = G.Game(e.GameId) }).Where(x => x.g).ToList();
            double rev12 = entries.Sum(x => x.e.RevMonths.Sum() + x.e.MonthAcc);
            double week = entries.Sum(x => x.e.LastRevenue);
            var sum = UiKit.HBox(body, 26, 20);
            UiKit.Label(sum, Loc.T($"<b>{entries.Count(x => !x.e.Withdrawn)}</b> Spiele im Katalog · Umsatz letzte Woche <b>{G.MoneyShort(week)}</b> · letzte 12 Monate <b>{G.MoneyShort(rev12)}</b>", $"<b>{entries.Count(x => !x.e.Withdrawn)}</b> games in catalogue · revenue last week <b>{G.MoneyShort(week)}</b> · last 12 months <b>{G.MoneyShort(rev12)}</b>"), 14);
            UiKit.Label(body, Loc.T("Spiele, die aus dem Kerngeschäft fallen, verkaufen hier weiter – mit der Zeit weniger. Gute Spiele halten länger, Fortsetzungen beleben Vorgänger, im Juli und Dezember laufen Sales. Günstigere Preisstufen bringen mehr Stück, aber weniger pro Verkauf.",
                                    "Games that drop out of the front catalogue keep selling here – less over time. Good games last longer, sequels revive predecessors, July and December bring sales. Cheaper price tiers sell more units but earn less per sale."), 12, -1, TextAnchor.MiddleLeft, new Color(0.3f, 0.3f, 0.3f));
            var head = UiKit.HBox(body, 20, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(head, "<b>" + Loc.T("Spiel", "Game") + "</b>", 12, 250); UiKit.Label(head, "<b>" + Loc.T("Wertung", "Rating") + "</b>", 12, 60);
            UiKit.Label(head, "<b>" + Loc.T("Im Katalog", "In catalogue") + "</b>", 12, 90); UiKit.Label(head, "<b>" + Loc.T("Stück/Woche", "Units/week") + "</b>", 12, 90, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + Loc.T("Umsatz 12 M.", "Revenue 12 m") + "</b>", 12, 110, TextAnchor.MiddleRight); UiKit.Label(head, "<b>" + Loc.T("Preis", "Price") + "</b>", 12, -1);
            UiKit.Scroll(body, out var c, 3);
            if (entries.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Spiele im Katalog.", "No games in the catalogue yet."));
            foreach (var x in entries.OrderBy(x => x.e.Withdrawn).ThenByDescending(x => x.e.RevMonths.Sum()))
            {
                var e = x.e; var g = x.g;
                var row = UiKit.Row(c, 34, null, e.SaleUntil >= G.Now, null, e.Withdrawn ? new Color(0.85f, 0.85f, 0.85f) : (Color?)null);
                UiKit.Label(row, g.GetNameSimple() + (e.Withdrawn ? Loc.T(" <color=#888888>(nicht im Verkauf)</color>", " <color=#888888>(not on sale)</color>") : "") + (g.inGamePass ? " <color=#1E4F9A>[Pass]</color>" : ""), 13, 250);
                UiKit.Label(row, G.Colored(g.reviewTotal + " %", g.reviewTotal - 65), 12, 60);
                UiKit.Label(row, G.Weeks(G.Now - e.SinceWeek), 12, 90);
                UiKit.Label(row, G.Num(e.LastUnits), 12, 90, TextAnchor.MiddleRight);
                UiKit.Label(row, G.MoneyShort(e.RevMonths.Sum() + e.MonthAcc), 12, 110, TextAnchor.MiddleRight);
                var ee = e;
                UiKit.Dropdown(row, Catalog.TierNames.Select(t => L(t) + " (" + G.Price(e.PriceBase * new[] { 1.0, 0.6, 0.3 }[Array.IndexOf(Catalog.TierNames, t)]) + ")").ToList(), e.PriceTier, v => { Catalog.SetTier(ee, v); }, 190, 28);
                UiKit.Button(row, e.SaleUntil >= G.Now ? Loc.T("Sale läuft", "On sale") : "Sale", () => { _saleId = _saleId == ee.GameId ? -1 : ee.GameId; Rebuild(); }, 90, 28);
                UiKit.Button(row, e.Withdrawn ? Loc.T("Anbieten", "Offer") : Loc.T("Zurückziehen", "Withdraw"), () => { Catalog.Withdraw(ee, !ee.Withdrawn); Rebuild(); }, 120, 28);
                if (_saleId == e.GameId)
                {
                    SliderRow(c, Loc.T("    Rabatt", "    Discount"), 10, 90, (float)(_saleDisc * 100), true, v => G.Pct(v / 100, 0), v => _saleDisc = v / 100, 160, 200);
                    SliderRow(c, Loc.T("    Dauer", "    Duration"), 1, 6, _saleWeeks, true, v => G.Weeks((int)v), v => _saleWeeks = (int)v, 160, 200);
                    UiKit.Button(c, Loc.T("Sale starten", "Start sale"), () => { var err = Catalog.StartSale(ee, _saleDisc, _saleWeeks); _saleId = -1; Result(err, Loc.T("Sale gestartet.", "Sale started.")); }, 200, 30);
                }
            }
        }

        void BuildUpdates(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Ein schwacher Release muss nicht das Ende sein: Mit großen Updates kannst du ein Spiel retten – wie bei No Man's Sky oder Cyberpunk 2077. Fans werden versöhnt, Nutzerwertungen steigen, das Spiel verkauft sich wieder und dein Ruf erholt sich. Eine komplette Überarbeitung kann sogar eine Neubewertung bringen.",
                                    "A weak launch doesn't have to be the end: major updates can save a game – like No Man's Sky or Cyberpunk 2077. Fans come back, user ratings climb, the game sells again and your reputation recovers. A complete overhaul can even earn a re-review."), 13);
            var running = State.S.Updates.Where(u => !u.Done).ToList();
            if (running.Count > 0)
            {
                UiKit.Header(body, Loc.T("Laufende Projekte", "Running projects"), "iconGameUpdate");
                foreach (var u in running)
                {
                    var g = G.Game(u.GameId);
                    var r = UiKit.HBox(body, 22, 8);
                    UiKit.Label(r, (g ? g.GetNameSimple() : "?") + " – " + L(Catalog.ScopeNames[u.Scope]), 13, 360);
                    UiKit.Bar(r, (G.Now - u.StartWeek) / (float)Math.Max(1, u.Weeks), new Color(0.25f, 0.55f, 0.95f), (G.Now - u.StartWeek) + " / " + u.Weeks, 240, 16);
                }
            }
            UiKit.Scroll(body, out var c, 3);
            var games = Catalog.UpdatableGames().OrderBy(g => g.reviewTotal).Take(80).ToList();
            foreach (var g in games)
            {
                var t = State.S.Tracks.TryGetValue(g.myID, out var tr) ? tr : null;
                bool promised = t != null && t.FixDeadline >= 0 && !t.FixDelivered;
                var row = UiKit.Row(c, 40, null, promised, null, g.reviewTotal < 50 ? new Color(1f, 0.88f, 0.85f) : (Color?)null);
                var v = UiKit.VBox(row, 0);
                UiKit.Label(v, "<b>" + g.GetNameSimple() + "</b>" + (promised ? Loc.T($" <color=#A40000>· Update versprochen bis {G.DateOf(t.FixDeadline)}</color>", $" <color=#A40000>· update promised by {G.DateOf(t.FixDeadline)}</color>") : ""), 13);
                UiKit.Label(v, Loc.T($"Wertung {g.reviewTotal} % · Nutzer {g.GetUserReviewPercent():0} % positiv · {(g.isOnMarket ? "im Handel" : "Katalog")} · Updates bisher: {g.amountUpdates}", $"Rating {g.reviewTotal}% · users {g.GetUserReviewPercent():0}% positive · {(g.isOnMarket ? "on sale" : "catalogue")} · updates so far: {g.amountUpdates}"), 11);
                for (int s = 0; s < 3; s++)
                {
                    int sc = s; var gg = g;
                    UiKit.Button(row, L(Catalog.ScopeNames[s]).Split(' ')[0] + " " + G.MoneyShort(Catalog.UpdateCost(g, s)), () => Result(Catalog.StartUpdate(gg, sc), Loc.T("Update-Projekt gestartet.", "Update project started.")), 170, 30,
                        L(Catalog.ScopeNames[s]) + " · " + G.Weeks(Catalog.UpdateWeeks(g, s)));
                }
            }
        }

        void BuildTrust(RectTransform body)
        {
            var r = State.S.Rep;
            var top = UiKit.HBox(body, 190, 14);
            var info = UiKit.VBox(top, 3, 0, 440, 0);
            var tr = UiKit.HBox(info, 26, 8);
            UiKit.Label(tr, Loc.T("Kundenvertrauen", "Customer trust"), 15, 180);
            UiKit.Bar(tr, (float)(r.Trust / 100), UiKit.ValueColor(r.Trust / 100), r.Trust.ToString("0"), 220, 20);
            UiKit.Para(info, Loc.T($"Wirkt auf: Hype neuer Spiele (×{Reputation.HypeFactor:0.00}), Katalogverkäufe, Aktienbewertung, Förderchancen und den Börsengang.\n\nVerlierst du Vertrauen durch: verbuggte oder schwache Releases, Vollpreis für schwache Spiele, Mikrotransaktionen, gebrochene Update-Versprechen, Spiele kurz nach Release zurückziehen, Streiks, Steuerskandale.\n\nGewinnst du es durch: gute Spiele, große Updates, Rückerstattungen, faire Preise.",
                                    $"Affects: hype of new games (×{Reputation.HypeFactor:0.00}), catalogue sales, stock valuation, funding chances and the IPO.\n\nYou lose trust through: buggy or weak releases, full price for weak games, microtransactions, broken update promises, pulling games right after release, strikes, tax scandals.\n\nYou gain it through: good games, major updates, refunds, fair prices."), 13);
            UiKit.LineChart(top, r.Hist, 520, 186, UiKit.Green, Loc.T("Verlauf", "History"), null, null, null, null, x => x.ToString("0"));
            UiKit.Header(body, Loc.T("Ereignisse", "Events"), "iconUserReviews");
            UiKit.Scroll(body, out var c, 2);
            if (r.Log.Count == 0) UiKit.Label(c, Loc.T("Noch nichts Besonderes passiert.", "Nothing notable yet."), 13);
            foreach (var l in Enumerable.Reverse(r.Log)) UiKit.Label(c, l, 13);
        }
    }

    /// <summary>Steuern.</summary>
    public class TaxWindow : ModWindow
    {
        protected override string Title => Loc.T("Steuern", "Taxes") + " – " + Econ.CountryName(G.CountryId);
        protected override string IconName => "iconFinanzJahr";
        double _grantBudget = -1;

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Übersicht", "Overview"), Loc.T("Steuergestaltung", "Tax planning"), Loc.T("Steuerbescheide", "Assessments"), Loc.T("Mod-Buchungen", "Mod ledger") });
            if (Tab == 0) Overview(body); else if (Tab == 1) Planning(body); else if (Tab == 2) History(body); else Ledger(body);
        }

        void Overview(RectTransform body)
        {
            var t = State.S.Tax;
            if (!Cfg.Taxes.Value) UiKit.Label(body, "<color=#A40000>" + Loc.T("Steuern sind in der Konfiguration deaktiviert.", "Taxes are disabled in the config.") + "</color>", 14);
            double est = Taxes.EstimateYearTax(out double taxable, out double credits, out double lossUse);
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T($"Steuerjahr {G.Year}", $"Tax year {G.Year}"), "iconFinanzJahr");
            UiKit.KV(c, Loc.T("Unternehmenssteuer (gesetzlich)", "Corporate tax (statutory)"), G.Pct(Taxes.StatutoryRate), 330, 14, Loc.T("Bund + Länder/Gemeinden, je nach Firmensitz und Jahr – inklusive historischer Reformen.", "National + local, by seat and year – including historical reforms."));
            UiKit.KV(c, Loc.T("Effektiver Steuersatz", "Effective tax rate"), "<b>" + G.Pct(Taxes.EffectiveRate) + "</b>", 330);
            UiKit.KV(c, Loc.T("Gewinn bisher (vor Steuern)", "Profit so far (pre-tax)"), G.Colored(G.MoneyShort(Taxes.ProfitBeforeTax()), Taxes.ProfitBeforeTax()), 330);
            UiKit.KV(c, Loc.T("Hochgerechnete Steuer fürs Jahr", "Projected tax for the year"), G.MoneyShort(est), 330);
            UiKit.KV(c, Loc.T("Bereits vorausgezahlt", "Prepaid so far"), G.MoneyShort(t.Prepaid), 330, 14, Loc.T("Im März, Juni, September und Dezember wird je ein Viertel der Vorjahressteuer vorausgezahlt. Die Abrechnung folgt zum Jahresende. Für Firmenwert, Rating und Börsengang zählen diese Zahlungen nicht als Kosten – dort wird stattdessen die normale Steuer auf den laufenden Gewinn abgezogen.", "A quarter of last year's tax is prepaid in March, June, September and December. Settlement follows at year end. For company value, rating and IPO these payments don't count as costs – the normal tax on current profit is deducted instead."));
            UiKit.KV(c, Loc.T("Nächste Vorauszahlung", "Next prepayment"), Taxes.PrepaymentsLeft > 0 ? G.MoneyShort(Taxes.PrepayQuarterNow) + (Taxes.PrepayAdjusted ? Loc.T(" (herabgesetzt)", " (reduced)") : "") : Loc.T("keine mehr in diesem Jahr", "none left this year"), 330);
            if (Cfg.Taxes.Value)
            {
                UiKit.Para(c, Tbl.Gray(Loc.T("Läuft das Jahr schlechter als das Vorjahr, kannst du beim Finanzamt die Herabsetzung der Vorauszahlungen beantragen. Sie werden an die hochgerechnete Steuer angepasst, zu viel Gezahltes kommt sofort zurück. Fällt die Steuer am Jahresende doch höher aus, kostet die Nachzahlung 3 % Zinsen. Höchstens alle drei Monate.",
                                             "If the year is going worse than last year, you can ask the tax office to reduce your prepayments. They are matched to the projected tax and overpayments are refunded right away. If the final tax turns out higher, the back payment costs 3% interest. At most every three months.")), 12);
                UiKit.Button(c, Loc.T("Vorauszahlungen herabsetzen", "Reduce prepayments"), () => Result(Taxes.AdjustPrepayments(), Loc.T("Vorauszahlungen angepasst.", "Prepayments adjusted.")), 280, 30);
            }
            UiKit.KV(c, Loc.T("Verlustvortrag", "Loss carryforward"), G.MoneyShort(t.LossCarry), 330, 14, Loc.T("Verluste früherer Jahre mindern künftige Gewinne." + (G.CountryId == 5 ? " In Deutschland gilt die Mindestbesteuerung (über 1 Mio. nur zu 60 % verrechenbar)." : ""), "Past losses reduce future profits." + (G.CountryId == 5 ? " Germany applies minimum taxation (above 1M only 60% offsettable)." : "")));
            UiKit.KV(c, Loc.T("Realisierte Kursgewinne", "Realised capital gains"), G.Colored(G.MoneyShort(t.RealizedGains), t.RealizedGains), 330);
            UiKit.KV(c, Loc.T("Forschungszulage", "Research credit"), G.Pct(Econ.ResearchCredit(G.CountryId, G.YearF), 0) + Loc.T(" der Forschungsausgaben", " of research spending") + " (" + G.MoneyShort(credits) + ")", 330);
            UiKit.KV(c, Loc.T("Lohnnebenkosten (Arbeitgeber)", "Payroll tax (employer)"), (Cfg.PayrollTaxes.Value ? G.Pct(Econ.PayrollTax(G.CountryId)) : Loc.T("aus", "off")) + Loc.T(" · dieses Jahr ", " · this year ") + G.MoneyShort(t.PayrollYear), 330);
            UiKit.KV(c, Loc.T("Lohnindex (Inflation)", "Wage index (inflation)"), Cfg.WageIndex.Value ? (Econ.WageIndex() * 100).ToString("0") + Loc.T(" % des Niveaus von 2010", "% of 2010 level") : Loc.T("aus", "off"), 330);
            if (t.Holding) UiKit.Label(c, "<color=#A46000>" + Loc.T($"Lizenz-Holding aktiv seit {t.HoldingSince} – Prüfungsrisiko erhöht.", $"Licensing holding active since {t.HoldingSince} – higher audit risk.") + "</color>", 13);
        }

        void Planning(RectTransform body)
        {
            var t = State.S.Tax;
            UiKit.Scroll(body, out var c, 6);
            UiKit.Header(c, Loc.T("Steuerberatung", "Tax advisors"), "iconManagement");
            var opts = new[] { Loc.T("Keine", "None"), Loc.T("Steuerkanzlei (−1,5 Pkt., weniger Nachzahlungen)", "Tax firm (−1.5 pts, fewer back taxes)"), Loc.T("Big-Four-Gesellschaft (−3 Pkt., Prüfungen glimpflicher)", "Big Four firm (−3 pts, milder audits)") };
            DropRow(c, Loc.T("Beratung", "Advisory"), opts, t.Advisor, v => { t.Advisor = v; Rebuild(); }, 160, 460);
            UiKit.Label(c, Loc.T($"Honorar: {G.MoneyShort(Taxes.AdvisorFeeMonthly())} pro Monat", $"Fee: {G.MoneyShort(Taxes.AdvisorFeeMonthly())} per month"), 13);
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Lizenz-Holding im Niedrigsteuerland", "Licensing holding in a low-tax country"), "iconIP");
            UiKit.Para(c, Loc.T("Deine IP-Rechte liegen bei einer Holding im Ausland – Lizenzeinnahmen werden dort niedrig besteuert (wie das „Double Irish“-Modell). Spart viel Steuern, erhöht aber das Risiko von Betriebsprüfungen und Skandalen. Ab 2020 wird das Modell weniger attraktiv, ab 2024 greift die globale Mindeststeuer von 15 %.",
                                "Your IP rights sit in a holding abroad – licensing income is taxed lightly there (like the \"Double Irish\"). Saves a lot of tax but raises the risk of audits and scandals. From 2020 the model loses appeal, from 2024 the 15% global minimum tax applies."), 13);
            UiKit.KV(c, Loc.T("Steuerfaktor mit Holding", "Tax factor with holding"), G.Pct(t.Holding ? Taxes.HoldingFactor() : (G.Year < 2020 ? 0.6 : G.Year < 2024 ? 0.8 : 0.9), 0), 260);
            UiKit.KV(c, Loc.T("Kosten", "Cost"), Loc.T($"Gründung {G.MoneyShort(Taxes.HoldingSetupCost())}, jährlich {G.MoneyShort(Taxes.HoldingYearlyCost())}", $"Setup {G.MoneyShort(Taxes.HoldingSetupCost())}, yearly {G.MoneyShort(Taxes.HoldingYearlyCost())}"), 260);
            UiKit.Button(c, t.Holding ? Loc.T("Holding auflösen", "Dissolve holding") : Loc.T("Holding gründen", "Found holding"), () => Result(Taxes.SetHolding(!t.Holding)), 220, 32);
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Spieleförderung beantragen", "Apply for games funding"), "iconSubvention");
            double rate = Econ.GamesFunding(G.CountryId, G.YearF, out double cap, out string name);
            if (rate <= 0) UiKit.Label(c, Loc.T("In deinem Land gibt es (noch) keine Spieleförderung.", "There is no games funding in your country (yet)."), 13);
            else
            {
                UiKit.Label(c, Loc.T($"{name}: bis zu {G.Pct(rate, 0)} der Projektkosten, höchstens {G.MoneyShort(cap)}. Ein Antrag pro Jahr.", $"{name}: up to {G.Pct(rate, 0)} of project costs, at most {G.MoneyShort(cap)}. One application per year."), 13);
                if (_grantBudget < 0) _grantBudget = Econ.RefBudget(3);
                double max = Math.Max(cap / rate * 1.5, Econ.RefBudget(4));
                SliderRow(c, Loc.T("Projektbudget", "Project budget"), Mathf.Log((float)(max * 0.01)), Mathf.Log((float)max), Mathf.Log((float)G.Clamp(_grantBudget, max * 0.01, max)), false, v => G.MoneyShort(Math.Exp(v)), v => _grantBudget = Math.Exp(v), 160, 240);
                var gr = UiKit.HBox(c, 34, 8);
                UiKit.Button(gr, Loc.T("Antrag stellen", "Apply"), () => { var msg = Taxes.ApplyGrant(_grantBudget); Rebuild(); Notify(msg, msg != null && msg.StartsWith(Loc.T("Bewilligt", "Approved"))); }, 200, 32);
                if (State.S.Tax.GrantYear == G.Year) UiKit.Label(gr, Loc.T("Dieses Jahr bereits beantragt.", "Already applied this year."), 12);
            }
        }

        void History(RectTransform body)
        {
            var head = UiKit.HBox(body, 20, 8, TextAnchor.MiddleLeft, 8);
            foreach (var h in new[] { Loc.T("Jahr", "Year"), Loc.T("Gewinn", "Profit"), Loc.T("Verlust genutzt", "Loss used"), Loc.T("zu versteuern", "Taxable"), Loc.T("Satz", "Rate"), Loc.T("Steuer", "Tax"), Loc.T("Gutschriften", "Credits"), Loc.T("Nachzahlung", "Settlement"), Loc.T("Lohnnebenk.", "Payroll tax") })
                UiKit.Label(head, "<b>" + h + "</b>", 12, 105, TextAnchor.MiddleRight);
            UiKit.Scroll(body, out var c, 2);
            if (State.S.Tax.History.Count == 0) UiKit.NoEntry(c, Loc.T("Noch kein Steuerbescheid – der erste kommt zum Jahresende.", "No assessment yet – the first comes at year end."));
            foreach (var y in Enumerable.Reverse(State.S.Tax.History))
            {
                var r = UiKit.Row(c, 26);
                UiKit.Label(r, y.Year.ToString(), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Colored(G.MoneyShort(y.Profit), y.Profit), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.MoneyShort(y.LossUsed), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.MoneyShort(y.Taxable), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Pct(y.Rate), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.MoneyShort(y.Tax), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.MoneyShort(y.Credits), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Colored(G.MoneyShort(y.Settlement), -y.Settlement), 12, 105, TextAnchor.MiddleRight);
                UiKit.Label(r, G.MoneyShort(y.Payroll), 12, 105, TextAnchor.MiddleRight);
            }
        }

        static readonly HashSet<string> _ledgerOpen = new HashSet<string>();

        void Ledger(RectTransform body)
        {
            var l = State.S.Ledger;
            var fin = State.S.X.Fin;
            UiKit.Label(body, Loc.T("Alle Buchungen des Mods. In der Spielbilanz stehen sie in der passenden Zeile (Anleihezinsen unter „Monatliche Zinsen“, Abfindungen und Vorstand unter „Mitarbeiter“, Battle Pass unter „In-App-Käufe“ …), der Rest unter „Sonstiges“. Dort lässt sich „Sonstiges [+]“ aufklappen. Kapitalbewegungen sind kein Gewinn oder Verlust und erscheinen nicht in der Bilanz. Klick auf eine Zeile zeigt die Unterposten.",
                                    "All mod bookings. In the game's statement they sit in the matching row (bond interest under \"Monthly interest\", severance and executives under \"Employees\", battle pass under \"In-app purchases\" …), the rest under \"Miscellaneous\", which can be expanded there via \"[+]\". Capital flows are not profit or loss and don't appear. Click a row to see its items."), 12);
            var head = UiKit.HBox(body, 20, 8, TextAnchor.MiddleLeft, 8);
            UiKit.Label(head, "<b>" + Loc.T("Posten", "Item") + "</b>", 13, 360);
            UiKit.Label(head, "<b>" + Loc.T("Zeile in der Spielbilanz", "Row in the game statement") + "</b>", 13, 200);
            UiKit.Label(head, "<b>" + G.Year + "</b>", 13, 150, TextAnchor.MiddleRight);
            UiKit.Label(head, "<b>" + (G.Year - 1) + "</b>", 13, 150, TextAnchor.MiddleRight);
            UiKit.Scroll(body, out var c, 2);
            var cur = FinDetail.Items(fin.Year).ToList();
            var last = FinDetail.Items(fin.YearLast).ToList();
            foreach (var key in l.ThisYear.Keys.Union(l.LastYear.Keys).OrderBy(k => k.StartsWith("Capital:") ? 1 : 0).ThenBy(k => Pretty(k)))
            {
                bool isBook = Enum.TryParse(key, out Book bk) && !key.StartsWith("Capital:");
                int idx = isBook ? (int)bk : -1;
                var subs = isBook ? cur.Where(i => i.Idx == idx).Select(i => i.Key).Union(last.Where(i => i.Idx == idx).Select(i => i.Key)).Where(k => k != key).Distinct().ToList() : new List<string>();
                bool open = _ledgerOpen.Contains(key);
                var r = UiKit.Row(c, 24, subs.Count > 0 ? (Action)(() => { if (!_ledgerOpen.Remove(key)) _ledgerOpen.Add(key); Rebuild(); }) : null);
                UiKit.Label(r, (subs.Count > 0 ? (open ? "[-] " : "[+] ") : "") + Pretty(key), 13, 360);
                UiKit.Label(r, isBook ? FinDetail.RowName(FinDetail.DefaultRow(idx)) : "–", 12, 200, TextAnchor.MiddleLeft, new Color(0.35f, 0.35f, 0.4f));
                UiKit.Label(r, G.Colored(G.MoneyShort(l.Get(key)), l.Get(key)), 13, 150, TextAnchor.MiddleRight);
                UiKit.Label(r, G.Colored(G.MoneyShort(l.Get(key, true)), l.Get(key, true)), 13, 150, TextAnchor.MiddleRight);
                if (!open) continue;
                double sign = idx >= 90 ? 1 : -1;
                foreach (var sk in subs.OrderByDescending(k => Math.Abs(cur.Where(i => i.Idx == idx && i.Key == k).Sum(i => i.Value))))
                {
                    double a = cur.Where(i => i.Idx == idx && i.Key == sk).Sum(i => i.Value) * sign;
                    double b = last.Where(i => i.Idx == idx && i.Key == sk).Sum(i => i.Value) * sign;
                    var h = UiKit.HBox(c, 20, 8, TextAnchor.MiddleLeft, 8);
                    UiKit.Space(h, 18);
                    UiKit.Label(h, FinDetail.Name(idx, sk), 12, 342);
                    UiKit.Label(h, FinDetail.RowName(FinDetail.RowFor(idx, sk)), 12, 200, TextAnchor.MiddleLeft, new Color(0.45f, 0.45f, 0.5f));
                    UiKit.Label(h, a == 0 ? "–" : G.Colored(G.MoneyShort(a), a), 12, 150, TextAnchor.MiddleRight);
                    UiKit.Label(h, b == 0 ? "–" : G.Colored(G.MoneyShort(b), b), 12, 150, TextAnchor.MiddleRight);
                }
            }
            // Über Spielkategorien gebuchte Mod-Posten (Tochter-Budgets, Lohnnebenkosten, Katalog …)
            var gameItems = cur.Concat(last).Where(i => !FinDetail.IsModIndex(i.Idx)).Select(i => new { i.Idx, i.Key }).Distinct().ToList();
            if (gameItems.Count > 0)
            {
                UiKit.Space(c, -1, 8);
                UiKit.Label(c, "<b>" + Loc.T("Über Spielkategorien gebucht", "Booked via game categories") + "</b>", 13);
                foreach (var gi in gameItems.OrderBy(x => x.Idx).ThenBy(x => x.Key))
                {
                    double sign = gi.Idx >= 50 ? 1 : -1;
                    double a = cur.Where(i => i.Idx == gi.Idx && i.Key == gi.Key).Sum(i => i.Value) * sign;
                    double b = last.Where(i => i.Idx == gi.Idx && i.Key == gi.Key).Sum(i => i.Value) * sign;
                    var r = UiKit.Row(c, 22);
                    UiKit.Label(r, FinDetail.Name(gi.Idx, gi.Key), 12, 360);
                    UiKit.Label(r, FinDetail.RowName(gi.Idx), 12, 200, TextAnchor.MiddleLeft, new Color(0.35f, 0.35f, 0.4f));
                    UiKit.Label(r, a == 0 ? "–" : G.Colored(G.MoneyShort(a), a), 12, 150, TextAnchor.MiddleRight);
                    UiKit.Label(r, b == 0 ? "–" : G.Colored(G.MoneyShort(b), b), 12, 150, TextAnchor.MiddleRight);
                }
            }
        }

        static string Pretty(string key)
        {
            switch (key)
            {
                case "Taxes": return Loc.T("Steuern", "Taxes");
                case "Fees": return Loc.T("Gebühren & Beratung", "Fees & advisory");
                case "PassLicenses": return Loc.T("Gamepass-Lizenzen", "Game pass licences");
                case "RevenueSharePaid": return Loc.T("Umsatzbeteiligungen (gezahlt)", "Revenue shares (paid)");
                case "FundingCosts": return Loc.T("Kosten Finanzierungsrunden", "Funding round costs");
                case "MiscExpense": return Loc.T("Sonstiges (Mod)", "Miscellaneous (mod)");
                case "DividendIncome": return Loc.T("Dividendenerträge", "Dividend income");
                case "RevenueShareIncome": return Loc.T("Umsatzbeteiligungen (erhalten)", "Revenue shares (received)");
                case "TaxRefund": return Loc.T("Steuererstattungen", "Tax refunds");
                case "MiscIncome": return Loc.T("Förderungen & Sonstiges", "Grants & misc.");
                case "InterestIncome": return Loc.T("Zinserträge", "Interest income");
                case "UpdateProjects": return Loc.T("Update-Projekte", "Update projects");
                case "Interest": return Loc.T("Anleihezinsen", "Bond interest");
                case "Severance": return Loc.T("Abfindungen", "Severance");
                case "Legal": return Loc.T("Rechtskosten & Vergleiche", "Legal costs & settlements");
                case "Subsidy": return Loc.T("Standortförderung", "Location incentives");
                case "Crowdfunding": return Loc.T("Crowdfunding", "Crowdfunding");
                case "DealIncome": return Loc.T("Deals & Vorschüsse", "Deals & advances");
                case "LiveService": return Loc.T("Seasons & Battle Pass", "Seasons & battle pass");
            }
            if (key.StartsWith("Capital:")) return Loc.T("Kapital: ", "Capital: ") + key.Substring(8);
            return key;
        }
    }

    /// <summary>Personal & Tarif.</summary>
    public class StaffWindow : ModWindow
    {
        protected override string Title => Loc.T("Personal & Tarif", "Staff & wages");
        protected override string IconName => "iconPersonal";
        double _lvl = -1;
        double _cap = -1; bool _capOn = true, _capStars;
        TarifContract _offer; int _years = 2;
        double _wPct = 0.15; int _wMonths = 6; bool _wPromise = true;
        double _kPct = 0.3; int _kMonths = 3;
        double _bonus = 0.5;
        static string L(string s) => Subsidiaries.L(s);

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Personnel.Value) { UiKit.NoEntry(body, Loc.T("Das Personalsystem ist in der Konfiguration deaktiviert.", "The staff system is disabled in the config.")); return; }
            TabBar(body, new[] { Loc.T("Gehälter", "Salaries"), Loc.T("Tarifvertrag", "Collective agreement"), Loc.T("Krisenmaßnahmen", "Crisis measures"), Loc.T("Boni", "Bonuses") });
            var P = State.S.Staff;
            var top = UiKit.HBox(body, 26, 16);
            UiKit.Label(top, Loc.T($"{Staff.Workers.Count()} Mitarbeitende · Gehälter {G.MoneyShort(Staff.MonthlyPayroll())}/Monat · Ø Motivation {Staff.AvgMotivation():0}", $"{Staff.Workers.Count()} employees · payroll {G.MoneyShort(Staff.MonthlyPayroll())}/month · avg motivation {Staff.AvgMotivation():0}"), 14, 560);
            UiKit.Label(top, Loc.T("Vertrauen", "Trust"), 13, 80);
            UiKit.Bar(top, (float)(P.Trust / 100), UiKit.ValueColor(P.Trust / 100), P.Trust.ToString("0"), 120, 16);
            UiKit.Label(top, Loc.T("Gewerkschaft", "Union"), 13, 90);
            UiKit.Bar(top, (float)(P.UnionPressure / 100), UiKit.ValueColor(1 - P.UnionPressure / 100), P.UnionPressure.ToString("0"), 120, 16);
            if (P.StrikeWeeks > 0) UiKit.Label(body, "<color=#A40000><b>" + Loc.T($"STREIK – noch {P.StrikeWeeks} Wochen. Die Arbeit ruht fast vollständig.", $"STRIKE – {P.StrikeWeeks} weeks left. Work has almost stopped.") + "</b></color>", 15);
            UiKit.Scroll(body, out var c, 5);
            if (Tab == 0) Salaries(c); else if (Tab == 1) Tarif(c); else if (Tab == 2) Crisis(c); else Bonus(c);
        }

        void Salaries(RectTransform c)
        {
            var P = State.S.Staff;
            if (Cfg.MarketWages.Value)
            {
                UiKit.Para(c, Loc.T($"Marktgehalt: Gehaltsforderungen richten sich nach Beruf und Jahr, nicht nach dem Können (Branchenschnitt derzeit {G.MoneyShort(Econ.AvgWage(G.YearF))} im Jahr). Eigenschaften verschieben das Gehalt etwas, Stars und Legenden verdienen das Doppelte. Mit dem Gehaltsniveau zahlst du mehr oder weniger als den Markt – das beeinflusst Motivation und Vertrauen.",
                                    $"Market salary: salary demands follow profession and year, not skill (industry average currently {G.MoneyShort(Econ.AvgWage(G.YearF))} a year). Traits shift pay a little, stars and legends earn double. The pay level sets whether you pay above or below market – which affects motivation and trust."), 13);
                var mk = new System.Text.StringBuilder(Loc.T("Marktgehalt pro Monat: ", "Market salary per month: "));
                for (int i = 0; i < Staff.ProfNames.Length && i < Econ.ProfWage.Length; i++)
                    mk.Append((i > 0 ? " · " : "") + L(Staff.ProfNames[i]) + " " + G.MoneyShort(Econ.AvgWage(G.YearF) * Econ.ProfWage[i] / 12));
                UiKit.Para(c, Tbl.Gray(mk.ToString()), 12);
            }
            else
                UiKit.Para(c, Loc.T($"Lohnindex: Gehaltsforderungen steigen mit der Inflation (derzeit {Econ.WageIndex() * 100:0} % des Niveaus von 2010). Mit dem Gehaltsniveau zahlst du mehr oder weniger als den Markt – das beeinflusst Motivation und Vertrauen.",
                                    $"Wage index: salary demands rise with inflation (currently {Econ.WageIndex() * 100:0}% of the 2010 level). The pay level sets whether you pay above or below market – which affects motivation and trust."), 13);
            if (_lvl < 0) _lvl = P.Level;
            SliderRow(c, Loc.T("Allgemeines Gehaltsniveau", "General pay level"), 70, 160, (float)(_lvl * 100), true, v => G.Pct(v / 100, 0), v => _lvl = v / 100, 260, 260);
            UiKit.Button(c, Loc.T("Gehaltsniveau übernehmen", "Apply pay level"), () => { Staff.SetLevel(_lvl); Result(null, Loc.T("Gehaltsniveau angepasst.", "Pay level adjusted.")); }, 260, 30);
            // Gehaltsobergrenze (seit 1.12.8)
            UiKit.Header(c, Loc.T("Gehaltsobergrenze", "Salary cap"), "iconPersonal");
            if (_cap < 0) { _cap = P.SalaryCap; _capOn = P.CapOn; _capStars = P.CapStars; }
            var cr = UiKit.HBox(c, 30, 8);
            UiKit.Toggle(cr, Loc.T("Obergrenze aktiv", "Cap active"), _capOn, v => _capOn = v, 170);
            UiKit.Label(cr, Loc.T("Höchstens pro Monat", "At most per month"), 13, 150);
            UiKit.Input(cr, ((long)_cap).ToString(), v => { if (double.TryParse(v.Replace(".", "").Replace(",", "").Replace("$", "").Replace("€", "").Trim(), out var d) && d > 0) _cap = d; }, 120, 28, "10000", InputField.ContentType.IntegerNumber);
            UiKit.Toggle(cr, Loc.T("auch für Stars & Legenden", "also for stars & legends"), _capStars, v => _capStars = v, 230);
            UiKit.Button(cr, Loc.T("Übernehmen", "Apply"), () => { Staff.SetCap(_capOn, _cap, _capStars); _cap = -1; Result(null, Loc.T("Gehaltsobergrenze gespeichert.", "Salary cap saved.")); }, 130, 28);
            Staff.CapEffect(out int capN, out double capSaved);
            UiKit.Para(c, Tbl.Gray(P.CapOn
                ? Loc.T($"Aktiv: höchstens {G.MoneyShort(P.SalaryCap)} pro Monat" + (P.CapStars ? " für alle" : " für normale Mitarbeitende (Stars und Legenden ausgenommen)") + $". Gedeckelt sind gerade {capN}, das spart {G.MoneyShort(capSaved)} pro Monat. Die Grenze gilt ohne Beschwerden: keine Gehaltsforderungen darüber, kein Motivations- oder Vertrauensverlust.",
                        $"Active: at most {G.MoneyShort(P.SalaryCap)} per month" + (P.CapStars ? " for everyone" : " for regular staff (stars and legends exempt)") + $". Currently capped: {capN}, saving {G.MoneyShort(capSaved)} per month. The cap causes no complaints: no pay demands above it, no loss of motivation or trust.")
                : Loc.T("Aus: Gehälter werden nicht gedeckelt.", "Off: salaries are not capped.")), 12);

            UiKit.Header(c, Loc.T("Nach Beruf", "By profession"), "iconMitarbeiterBeruf");
            for (int i = 0; i < Staff.ProfNames.Length; i++)
            {
                int prof = i;
                var ws = Staff.Workers.Where(x => x.beruf == prof).ToList();
                if (ws.Count == 0) continue;
                double avg = ws.Average(x => (double)x.GetGehalt());
                var r = UiKit.HBox(c, 28, 8);
                UiKit.Label(r, L(Staff.ProfNames[i]) + " (" + ws.Count + ")", 13, 200);
                UiKit.Label(r, Loc.T("Ø ", "avg ") + G.MoneyShort(avg), 13, 120);
                Text val = null;
                UiKit.Slider(r, 70, 160, (float)(P.ProfAdj[prof] * 100), true, v => { if (val) val.text = G.Pct(v / 100, 0); }, 220);
                val = UiKit.Label(r, G.Pct(P.ProfAdj[prof], 0), 13, 60);
                var sl = r.GetComponentInChildren<Slider>();
                UiKit.Button(r, Loc.T("Übernehmen", "Apply"), () => { Staff.SetProfAdj(prof, sl.value / 100.0); Rebuild(); }, 120, 26);
            }
            if (P.Tarif != null)
            {
                UiKit.Header(c, Loc.T("Betriebszugehörigkeit (Tarif)", "Seniority (agreement)"), "iconPersonalErfahrung");
                var groups = Staff.Workers.GroupBy(x => Math.Min(10, (int)Staff.TenureYears(x))).OrderBy(gr => gr.Key);
                foreach (var gr in groups) UiKit.Label(c, Loc.T($"{gr.Key}{(gr.Key == 10 ? "+" : "")} Jahre: {gr.Count()} Personen · Zuschlag +{G.Pct(Math.Min(P.Tarif.SeniorityCap, gr.Key * P.Tarif.SeniorityStep), 1)}", $"{gr.Key}{(gr.Key == 10 ? "+" : "")} years: {gr.Count()} people · bonus +{G.Pct(Math.Min(P.Tarif.SeniorityCap, gr.Key * P.Tarif.SeniorityStep), 1)}"), 13);
            }
        }

        void Tarif(RectTransform c)
        {
            var P = State.S.Staff;
            if (P.Tarif != null)
            {
                var t = P.Tarif;
                UiKit.Header(c, Loc.T("Gültiger Tarifvertrag", "Collective agreement in force"), "iconAuftragCheckTrue");
                UiKit.KV(c, Loc.T("Jährliche Erhöhung", "Yearly raise"), G.Pct(t.YearlyRaise), 300);
                UiKit.KV(c, Loc.T("Zuschlag je Dienstjahr / Obergrenze", "Per year of service / cap"), G.Pct(t.SeniorityStep) + " / " + G.Pct(t.SeniorityCap, 0), 300);
                UiKit.KV(c, Loc.T("Gewinnbeteiligung", "Profit sharing"), G.Pct(t.ProfitShare), 300);
                UiKit.KV(c, Loc.T("Zusatzleistungen", "Benefits"), new[] { Loc.T("keine", "none"), Loc.T("Weiterbildung", "training"), Loc.T("Weiterbildung + Urlaub", "training + leave") }[t.Benefits], 300);
                UiKit.KV(c, Loc.T("Laufzeit bis", "Runs until"), G.DateOf(t.EndWeek), 300);
                UiKit.KV(c, Loc.T("Kumulierte Tariferhöhung", "Cumulative raise"), G.Pct(P.CumulativeRaise - 1, 1, true), 300);
                return;
            }
            var d = Staff.CurrentDemand();
            UiKit.Header(c, Loc.T("Forderung der Gewerkschaft", "Union demand"), "iconPersonal");
            UiKit.Label(c, Loc.T($"{G.Pct(d.YearlyRaise)} pro Jahr · {G.Pct(d.SeniorityStep)} je Dienstjahr · {G.Pct(d.ProfitShare)} Gewinnbeteiligung · Laufzeit {d.Years} Jahre", $"{G.Pct(d.YearlyRaise)} per year · {G.Pct(d.SeniorityStep)} per year of service · {G.Pct(d.ProfitShare)} profit share · {d.Years}-year term"), 14);
            if (_offer == null) _offer = new TarifContract { YearlyRaise = Math.Round(d.YearlyRaise * 0.8, 3), SeniorityStep = d.SeniorityStep, SeniorityCap = 0.1, ProfitShare = 0, Benefits = 1 };
            UiKit.Header(c, Loc.T("Dein Angebot", "Your offer"), "iconDollar");
            Text chance = null;
            Action upd = () => { if (chance) chance.text = Loc.T($"Einigungschance: <b>{G.Pct(Staff.AcceptChance(_offer, _years), 0)}</b>", $"Chance of agreement: <b>{G.Pct(Staff.AcceptChance(_offer, _years), 0)}</b>"); };
            SliderRow(c, Loc.T("Jährliche Erhöhung", "Yearly raise"), 0, 100, (float)(_offer.YearlyRaise * 1000), true, v => G.Pct(v / 1000, 1), v => { _offer.YearlyRaise = v / 1000; upd(); });
            SliderRow(c, Loc.T("Zuschlag je Dienstjahr", "Per year of service"), 0, 30, (float)(_offer.SeniorityStep * 1000), true, v => G.Pct(v / 1000, 1), v => { _offer.SeniorityStep = v / 1000; upd(); });
            SliderRow(c, Loc.T("Obergrenze Dienstjahre-Zuschlag", "Seniority cap"), 0, 30, (float)(_offer.SeniorityCap * 100), true, v => G.Pct(v / 100, 0), v => { _offer.SeniorityCap = v / 100; upd(); });
            SliderRow(c, Loc.T("Gewinnbeteiligung", "Profit sharing"), 0, 100, (float)(_offer.ProfitShare * 1000), true, v => G.Pct(v / 1000, 1), v => { _offer.ProfitShare = v / 1000; upd(); });
            DropRow(c, Loc.T("Zusatzleistungen", "Benefits"), new[] { Loc.T("keine", "none"), Loc.T("Weiterbildung", "training"), Loc.T("Weiterbildung + Urlaub", "training + leave") }, _offer.Benefits, v => { _offer.Benefits = v; upd(); });
            SliderRow(c, Loc.T("Laufzeit", "Term"), 1, 4, _years, true, v => Loc.T(v + " Jahre", v + " years"), v => { _years = (int)v; upd(); });
            chance = UiKit.Label(c, "", 14); upd();
            UiKit.Para(c, Loc.T("Ein Tarifvertrag kostet laufend, bringt aber Ruhe: weniger Kündigungen, stetig etwas mehr Motivation, kein Streik während der Laufzeit. Ein schlechtes Angebot kann Warnstreiks auslösen.",
                                "An agreement costs money every year but brings peace: fewer resignations, a steady motivation boost, no strikes during its term. A poor offer can trigger warning strikes."), 12, new Color(0.3f, 0.3f, 0.3f));
            UiKit.BigButton(c, Loc.T("Angebot vorlegen", "Present offer"), "iconPersonal", () =>
            {
                string msg = Staff.Negotiate(_offer, _years, out bool ok);
                if (ok) _offer = null;
                Rebuild(); Notify(msg, ok);
            }, 260, 38);
        }

        void Crisis(RectTransform c)
        {
            var P = State.S.Staff;
            UiKit.Header(c, Loc.T("Gehaltsverzicht", "Salary waiver"), "iconKreditMinus");
            if (P.Waiver != null)
            {
                UiKit.Label(c, Loc.T($"Läuft bis {G.DateOf(P.Waiver.UntilWeek)}: {P.Waiver.Accepted.Count} Mitarbeitende verzichten auf {G.Pct(P.Waiver.Pct, 0)}. Bisher eingespart: {G.MoneyShort(P.Waiver.Saved)}." + (P.Waiver.Promise ? " Nachzahlung versprochen." : ""),
                                     $"Runs until {G.DateOf(P.Waiver.UntilWeek)}: {P.Waiver.Accepted.Count} employees give up {G.Pct(P.Waiver.Pct, 0)}. Saved so far: {G.MoneyShort(P.Waiver.Saved)}." + (P.Waiver.Promise ? " Repayment promised." : "")), 13);
            }
            else
            {
                UiKit.Para(c, Loc.T("Bitte die Belegschaft, für eine Zeit auf einen Teil des Gehalts zu verzichten. Jede Person entscheidet selbst – je nach Motivation, Vertrauen, Dienstjahren und ob die Firma wirklich in der Krise steckt. Ein Versprechen der Nachzahlung („Besserungsschein“) erhöht die Zustimmung, muss aber gehalten werden.",
                                    "Ask staff to give up part of their pay for a while. Each person decides individually – based on motivation, trust, tenure and whether the company is really in crisis. Promising a repayment raises acceptance but must be honoured."), 13);
                Text prev = null;
                Action upd = () => { if (!prev) return; var pv = Staff.PreviewWaiver(_wPct, _wMonths, _wPromise); prev.text = Loc.T($"Voraussichtlich stimmen <b>{pv.Yes}</b> zu, <b>{pv.No}</b> lehnen ab · Ersparnis ca. {G.MoneyShort(pv.Savings)}", $"Expected: <b>{pv.Yes}</b> agree, <b>{pv.No}</b> refuse · savings about {G.MoneyShort(pv.Savings)}"); };
                SliderRow(c, Loc.T("Verzicht", "Waiver"), 5, 50, (float)(_wPct * 100), true, v => G.Pct(v / 100, 0), v => { _wPct = v / 100; upd(); });
                SliderRow(c, Loc.T("Dauer", "Duration"), 1, 12, _wMonths, true, v => Loc.T(v + " Monate", v + " months"), v => { _wMonths = (int)v; upd(); });
                UiKit.Toggle(c, Loc.T("Nachzahlung versprechen, sobald es wieder gut läuft", "Promise repayment once business recovers"), _wPromise, v => { _wPromise = v; upd(); }, 520);
                prev = UiKit.Label(c, "", 13); upd();
                UiKit.Button(c, Loc.T("Belegschaft fragen", "Ask staff"), () => Result(Staff.RequestWaiver(_wPct, _wMonths, _wPromise), Loc.T("Die Belegschaft hat entschieden.", "Staff have decided.")), 240, 32);
            }
            double debt = Staff.OpenDebt;
            if (debt > 0)
            {
                UiKit.Label(c, "<color=#A46000>" + Loc.T($"Offene versprochene Nachzahlungen: {G.MoneyShort(debt)}. Wer Gewinne macht und nicht zahlt, verliert Vertrauen.", $"Outstanding promised repayments: {G.MoneyShort(debt)}. Making profits without paying costs trust.") + "</color>", 13);
                UiKit.Button(c, Loc.T("Jetzt nachzahlen", "Repay now"), () => Result(Staff.RepayDebts(), Loc.T("Nachzahlung geleistet.", "Repayment made.")), 220, 32);
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Kurzarbeit", "Short-time work"), "iconPauseTime");
            if (P.Kurzarbeit) UiKit.Label(c, Loc.T($"Kurzarbeit läuft bis {G.DateOf(P.KurzUntil)} (−{G.Pct(P.KurzPct, 0)} Arbeitszeit).", $"Short-time work runs until {G.DateOf(P.KurzUntil)} (−{G.Pct(P.KurzPct, 0)} hours)."), 13);
            else
            {
                UiKit.Para(c, Loc.T("Nur in der Krise: Arbeitszeit und Gehalt sinken, der Staat ersetzt einen Teil des Lohns. Die Arbeit läuft entsprechend langsamer.", "Only in a crisis: hours and pay drop, the state covers part of the wages. Work slows down accordingly."), 13);
                SliderRow(c, Loc.T("Arbeitszeit reduzieren um", "Reduce hours by"), 10, 80, (float)(_kPct * 100), true, v => G.Pct(v / 100, 0), v => _kPct = v / 100);
                SliderRow(c, Loc.T("Dauer", "Duration"), 1, 12, _kMonths, true, v => Loc.T(v + " Monate", v + " months"), v => _kMonths = (int)v);
                UiKit.Button(c, Loc.T("Kurzarbeit anmelden", "Register short-time work"), () => Result(Staff.StartKurzarbeit(_kPct, _kMonths), Loc.T("Kurzarbeit angemeldet.", "Short-time work registered.")), 260, 32);
            }
        }

        void Bonus(RectTransform c)
        {
            var P = State.S.Staff;
            UiKit.Para(c, Loc.T("Ein Bonus zeigt Wertschätzung: Motivation und Vertrauen steigen, der Gewerkschaftsdruck sinkt. Wer kurz hintereinander Boni zahlt, erzielt weniger Wirkung.", "A bonus shows appreciation: motivation and trust rise, union pressure falls. Paying bonuses back-to-back has less effect."), 13);
            Text cost = null;
            SliderRow(c, Loc.T("Bonus in Monatsgehältern", "Bonus in monthly salaries"), 0.25f, 3f, (float)_bonus, false, v => v.ToString("0.00") + "×", v => { _bonus = v; if (cost) cost.text = Loc.T("Kosten: ", "Cost: ") + G.MoneyShort(Staff.BonusCost(_bonus)); });
            cost = UiKit.Label(c, Loc.T("Kosten: ", "Cost: ") + G.MoneyShort(Staff.BonusCost(_bonus)), 14);
            UiKit.Button(c, Loc.T("Bonus auszahlen", "Pay bonus"), () => Result(Staff.PayBonus(_bonus), Loc.T("Bonus ausgezahlt.", "Bonus paid.")), 220, 32);
            if (P.LastBonusWeek > 0) UiKit.Label(c, Loc.T("Letzter Bonus: ", "Last bonus: ") + G.DateOf(P.LastBonusWeek), 12);
        }
    }
}
