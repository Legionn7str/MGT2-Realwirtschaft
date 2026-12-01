using System;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Erweiterte Bank (seit 1.11): Kontokorrent, Kreditantrag mit Angebot, laufende Kredite.</summary>
    public class BankWindow : ModWindow
    {
        protected override string Title => Loc.T("Bank & Kredite", "Bank & loans");
        protected override string IconName => "iconBank";
        protected override Vector2 Size => new Vector2(1100, 780);

        int _kind = Bank.Invest, _term = 1; double _amount = -1; bool _coll;

        protected override void Build(RectTransform body)
        {
            if (!Cfg.BankPlus.Value) UiKit.Label(body, Tbl.Red(Loc.T("Die erweiterte Bank ist in der Konfiguration ausgeschaltet.", "The extended bank is disabled in the config.")), 14);
            TabBar(body, new[] { Loc.T("Übersicht", "Overview"), Loc.T("Kredit beantragen", "Apply for a loan"), Loc.T($"Laufende Kredite ({Bank.Open.Count()})", $"Running loans ({Bank.Open.Count()})") });
            if (!Bank.On) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen oder Mehrspieler.", "No save loaded or multiplayer.")); return; }
            if (Tab == 0) Overview(body); else if (Tab == 1) Apply(body); else Loans(body);
        }

        // ------------------------------------------------------------------ Übersicht
        void Overview(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            var m = G.M;
            UiKit.Header(c, Loc.T("Kontokorrent (Kreditrahmen des Spiels)", "Overdraft (the game's credit line)"), "iconKreditPlus");
            Bank.Diagnose();
            long limit = Bank.CurrentLimit();
            var lp = Bank.LimitParts();
            string basis = lp.Floor >= Math.Min(lp.RevLine, lp.ValueLine)
                ? Loc.T("Grundrahmen für kleine Firmen", "base line for small companies")
                : lp.RevLine <= lp.ValueLine ? Loc.T($"{G.Pct(lp.RevPct, 0)} des Jahresumsatzes", $"{G.Pct(lp.RevPct, 0)} of annual revenue")
                : Loc.T($"{G.Pct(lp.ValPct, 0)} des Firmenwerts", $"{G.Pct(lp.ValPct, 0)} of company value");
            UiKit.KV(c, Loc.T("Rahmen", "Limit"), G.MoneyShort(limit) + Tbl.Gray("  (" + basis + ")"), 300, 14,
                Loc.T("Die Bank gibt den kleineren Wert aus zwei Anteilen, beide nach Rating: vom Jahresumsatz (bis 25 %) und vom Firmenwert (bis 30 %). Kleine Firmen bekommen mindestens einen Grundrahmen von 1 Mio. $ in heutigem Geld, bei schlechtem Rating die Hälfte oder nichts.",
                      "The bank grants the smaller of two shares, both by rating: of annual revenue (up to 25%) and of company value (up to 30%). Small companies get at least a base line of $1M in today's money, half or nothing with a poor rating."));
            string of = Loc.T(" von ", " of ");
            UiKit.KV(c, Loc.T("  nach Umsatz", "  by revenue"), Tbl.Gray($"{G.MoneyShort(lp.RevLine)}  ({G.Pct(lp.RevPct, 0)}{of}{G.MoneyShort(Market.PlayerRevenueTTM())})"), 300);
            UiKit.KV(c, Loc.T("  nach Firmenwert", "  by company value"), Tbl.Gray($"{G.MoneyShort(lp.ValueLine)}  ({G.Pct(lp.ValPct, 0)}{of}{G.MoneyShort(lp.Value)})"), 300);
            UiKit.KV(c, Loc.T("In Anspruch genommen", "Drawn"), G.MoneyShort(m.kredit), 300);
            if (m.kredit > limit)
                UiKit.Para(c, Tbl.Red(Loc.T($"Der Kontokorrent liegt {G.MoneyShort(m.kredit - limit)} über dem Rahmen. Weitere Ziehungen sind gesperrt, bis du ihn zurückführst.", $"The overdraft is {G.MoneyShort(m.kredit - limit)} above the limit. Further draws are blocked until you bring it down.")), 14);
            UiKit.KV(c, Loc.T("Zins", "Rate"), G.Pct(Bank.OverdraftRate(), 2) + Loc.T(" p. a.", " p.a.") + Tbl.Gray(Loc.T($"  (Leitzins {G.Pct(Market.InterestRate(G.YearF), 1)} + Aufschlag nach Rating + 2 %)", $"  (base rate {G.Pct(Market.InterestRate(G.YearF), 1)} + rating spread + 2%)")), 300);
            UiKit.KV(c, Loc.T("Zinsen pro Monat", "Interest per month"), G.MoneyShort(m.GetKreditZinsen()), 300);
            var row = UiKit.HBox(c, 34, 8);
            double step = Math.Max(10000, Math.Round(100000 * Econ.Cpi() / 10000) * 10000);
            UiKit.Button(row, Loc.T($"+{G.MoneyShort(step)} aufnehmen", $"Draw +{G.MoneyShort(step)}"), () => Result(Draw((long)step), null), 200, 32);
            UiKit.Button(row, Loc.T("Rahmen ausschöpfen", "Draw full limit"), () => Result(Draw(long.MaxValue), null), 200, 32);
            UiKit.Button(row, Loc.T($"−{G.MoneyShort(step)} zurückzahlen", $"Repay −{G.MoneyShort(step)}"), () => Result(Repay((long)step), null), 220, 32);
            UiKit.Button(row, Loc.T("Alles zurückzahlen", "Repay all"), () => Result(Repay(long.MaxValue), null), 180, 32);

            UiKit.Header(c, Loc.T("Alle Schulden", "All debt"), "iconKreditMinus");
            UiKit.KV(c, Loc.T("Kontokorrent", "Overdraft"), G.MoneyShort(m.kredit), 300);
            UiKit.KV(c, Loc.T("Bankkredite", "Bank loans"), G.MoneyShort(Bank.Debt()) + Tbl.Gray(Loc.T($"  · Raten {G.MoneyShort(Bank.MonthlyPayment())} pro Monat", $"  · payments {G.MoneyShort(Bank.MonthlyPayment())} per month")), 300);
            UiKit.KV(c, Loc.T("Anleihen", "Bonds"), G.MoneyShort(Credit.BondDebt()), 300);
            UiKit.KV(c, Loc.T("Darlehen aus Finanzierungsrunden", "Loans from funding rounds"), G.MoneyShort(Credit.FundingDebt()), 300);
            UiKit.KV(c, "<b>" + Loc.T("Gesamt", "Total") + "</b>", "<b>" + G.MoneyShort(Credit.PlayerDebt()) + "</b>", 300);

            UiKit.Header(c, Loc.T("Bonität", "Creditworthiness"), "iconBank");
            UiKit.KV(c, Loc.T("Kreditrating", "Credit rating"), "<b>" + Credit.Name(Bank.Notch) + "</b>" + (Credit.InvestmentGrade(Bank.Notch) ? Tbl.Gray(Loc.T("  Investment Grade", "  investment grade")) : Tbl.Gray(Loc.T("  Hochzins", "  high yield"))), 300);
            double rel = State.S.X.Bank.Relationship;
            UiKit.KV(c, Loc.T("Bankbeziehung", "Bank relationship"), rel.ToString("0") + " / 100" + Tbl.Gray(Loc.T($"  (Zins {(rel >= 50 ? "−" : "+")}{Math.Abs((rel - 50) / 50 * 0.5):0.00} Pkt.)", $"  (rate {(rel >= 50 ? "−" : "+")}{Math.Abs((rel - 50) / 50 * 0.5):0.00} pts)")), 300, 14,
                Loc.T("Steigt, solange du Kredite pünktlich bedienst, und sinkt jeden Monat mit Konto im Minus.", "Rises while you service loans on time and drops every month with an overdrawn account."));
            double coll = Bank.CollateralValue();
            UiKit.KV(c, Loc.T("Marken als Sicherheit", "Brands as collateral"), coll > 0 ? G.MoneyShort(coll) + Tbl.Gray(Loc.T("  (30 % des IP-Werts)", "  (30% of IP value)")) : Tbl.Gray(Loc.T("keine verwertbaren Marken", "no usable brands")), 300);
            if (G.MonthsToBankruptcy >= 0)
                UiKit.Para(c, Tbl.Red(Loc.T($"Konto im Minus – Pleite in {G.MonthsToBankruptcy} Monat(en). Ein Überbrückungskredit verschafft Zeit (Reiter „Kredit beantragen“).", $"Account overdrawn – bankrupt in {G.MonthsToBankruptcy} month(s). A bridge loan buys time (tab \"Apply for a loan\").")), 14);
        }

        static string Draw(long amount)
        {
            var m = G.M;
            long room = Bank.CurrentLimit() - m.kredit;
            long a = Math.Min(amount, room);
            if (a <= 0) return Loc.T("Der Kreditrahmen ist ausgeschöpft.", "The credit line is fully drawn.");
            m.kredit += a; m.money += a;
            return null;
        }

        static string Repay(long amount)
        {
            var m = G.M;
            long a = Math.Min(Math.Min(amount, m.kredit), Math.Max(0, m.money));
            if (m.kredit <= 0) return Loc.T("Kein Kontokorrent in Anspruch genommen.", "No overdraft drawn.");
            if (a <= 0) return Loc.T("Nicht genug Geld zum Zurückzahlen.", "Not enough money to repay.");
            m.kredit -= a; m.money -= a;
            return null;
        }

        // ------------------------------------------------------------------ Antrag
        void Apply(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 5);
            int[] kinds = { Bank.Working, Bank.Invest, Bank.Promo, Bank.Bridge };
            DropRow(c, Loc.T("Kreditart", "Loan type"), kinds.Select(Bank.KindName).ToList(), Array.IndexOf(kinds, _kind), v => { _kind = kinds[v]; _term = 0; _amount = -1; Rebuild(); }, 200, 320);
            UiKit.Para(c, Tbl.Gray(Bank.KindInfo(_kind)), 13);
            var terms = Bank.Terms(_kind);
            _term = Mathf.Clamp(_term, 0, terms.Length - 1);
            if (terms.Length > 1) DropRow(c, Loc.T("Laufzeit", "Term"), terms.Select(y => y + Loc.T(" Jahr(e)", " year(s)")).ToList(), _term, v => { _term = v; Rebuild(); }, 200, 200);
            else UiKit.KV(c, Loc.T("Laufzeit", "Term"), terms[0] + Loc.T(" Jahr", " year"), 200);
            double coll = Bank.CollateralValue();
            if (coll > 0) UiKit.Toggle(c, Loc.T($"Marken als Sicherheit verpfänden (Wert {G.MoneyShort(coll)}): mehr Rahmen, weniger Zins", $"Pledge brands as collateral (value {G.MoneyShort(coll)}): higher limit, lower rate"), _coll, v => { _coll = v; Rebuild(); }, 720, 28);
            else _coll = false;

            double max = Bank.MaxAmount(_kind, _coll), min = 100000 * Econ.Cpi();
            if (_amount < 0) _amount = Math.Max(min, max * 0.5);
            double hi = Math.Max(min * 1.01, max);
            _amount = G.Clamp(_amount, min, hi);
            SliderRow(c, Loc.T("Betrag", "Amount"), Mathf.Log((float)min), Mathf.Log((float)hi), Mathf.Log((float)_amount), false, v => G.MoneyShort(Math.Exp(v)), v => { _amount = Math.Exp(v); }, 200, 320);
            UiKit.Button(c, Loc.T("Angebot aktualisieren", "Update offer"), () => Rebuild(), 220, 28);

            var q = Bank.QuoteLoan(_kind, _amount, terms[_term], _coll);
            UiKit.Header(c, Loc.T("Angebot der Bank", "Bank's offer"), "iconBank");
            if (q.Error != null) UiKit.Para(c, Tbl.Red(q.Error), 14);
            UiKit.KV(c, Loc.T("Zins", "Rate"), "<b>" + G.Pct(q.Rate, 2) + Loc.T(" p. a.", " p.a.") + "</b>" + Tbl.Gray(Loc.T($"  (Rating {Credit.Name(Bank.Notch)}, Leitzins {G.Pct(Market.InterestRate(G.YearF), 1)})", $"  (rating {Credit.Name(Bank.Notch)}, base rate {G.Pct(Market.InterestRate(G.YearF), 1)})")), 260);
            UiKit.KV(c, _kind == Bank.Bridge ? Loc.T("Zinsen pro Monat", "Interest per month") : Loc.T("Rate pro Monat", "Payment per month"), G.MoneyShort(q.Payment) + (_kind == Bank.Promo ? Tbl.Gray(Loc.T("  (im ersten Jahr nur Zinsen)", "  (interest only in the first year)")) : _kind == Bank.Bridge ? Tbl.Gray(Loc.T("  (Tilgung am Ende in einem Betrag)", "  (repaid in one sum at the end)")) : ""), 260);
            UiKit.KV(c, Loc.T("Zinsen über die Laufzeit", "Interest over the term"), G.MoneyShort(q.TotalInterest), 260);
            UiKit.KV(c, Loc.T("Bearbeitungsgebühr", "Arrangement fee"), G.MoneyShort(q.Fee), 260);
            UiKit.KV(c, Loc.T("Höchstbetrag", "Maximum"), G.MoneyShort(q.Max), 260, 14, Loc.T("Mit Gewinn bis etwa 3,5 × EBITDA abzüglich bestehender Schulden, ohne Gewinn ein Teil des Umsatzes; verpfändete Marken erhöhen den Rahmen.", "With profit up to about 3.5× EBITDA minus existing debt, without profit a share of revenue; pledged brands raise the limit."));
            UiKit.Para(c, Tbl.Gray(Loc.T("Sondertilgung jederzeit möglich (1 % Vorfälligkeitsentschädigung, Förderkredit 0,5 %). Fällt dein Rating unter B–, erhöht die Bank den Zins um 2 Punkte, bis es wieder B+ erreicht.", "Early repayment possible at any time (1% early repayment fee, development loan 0.5%). If your rating falls below B−, the bank raises the rate by 2 points until it is back at B+.")), 12);
            var b = UiKit.Button(c, Loc.T("Kredit aufnehmen", "Take the loan"), () => { string e = Bank.Take(_kind, _amount, terms[_term], _coll); _amount = -1; Result(e, Loc.T("Kredit ausgezahlt.", "Loan paid out.")); }, 260, 34);
            UiKit.SetInteractable(b, q.Error == null);
        }

        // ------------------------------------------------------------------ Laufende Kredite
        void Loans(RectTransform body)
        {
            var hrow = UiKit.HBox(body, 26, 6);
            UiKit.Label(hrow, Tbl.Gray(Loc.T("Art", "Type")), 13, 220);
            UiKit.Label(hrow, Tbl.Gray(Loc.T("Restschuld", "Outstanding")), 13, 160);
            UiKit.Label(hrow, Tbl.Gray(Loc.T("Zins", "Rate")), 13, 80);
            UiKit.Label(hrow, Tbl.Gray(Loc.T("Rate/Monat", "Payment/mo")), 13, 120);
            UiKit.Label(hrow, Tbl.Gray(Loc.T("Rest", "Left")), 13, 90);
            UiKit.Scroll(body, out var c, 3);
            var open = Bank.Open.ToList();
            if (open.Count == 0) UiKit.NoEntry(c, Loc.T("Keine laufenden Bankkredite.", "No running bank loans."));
            foreach (var l in open)
            {
                var row = UiKit.Row(c, 40);
                UiKit.Label(row, "<b>" + Bank.KindName(l.Kind) + "</b>" + (l.Collateral ? Tbl.Gray(Loc.T(" · Marken verpfändet", " · brands pledged")) : "") + (l.Penalty ? Tbl.Red(Loc.T(" · Auflagen verletzt", " · covenants breached")) : ""), 13, 220);
                UiKit.Label(row, G.MoneyShort(l.Outstanding) + Tbl.Gray(" / " + G.MoneyShort(l.Principal)), 13, 160);
                UiKit.Label(row, G.Pct(l.Rate, 2), 13, 80);
                UiKit.Label(row, G.MoneyShort(Bank.Payment(l)), 13, 120);
                UiKit.Label(row, Loc.T($"{l.MonthsLeft} Mon.", $"{l.MonthsLeft} mo") + (l.GraceLeft > 0 ? Tbl.Gray(Loc.T($" ({l.GraceLeft} tilgungsfrei)", $" ({l.GraceLeft} interest-only)")) : ""), 13, 90);
                UiKit.Label(row, "", 12, -1);
                var ll = l;
                double fee = Bank.EarlyFee(l);
                UiKit.Button(row, Loc.T($"Tilgen ({G.MoneyShort(l.Outstanding + fee)})", $"Repay ({G.MoneyShort(l.Outstanding + fee)})"), () => Result(Bank.Repay(ll), Loc.T("Kredit getilgt.", "Loan repaid.")), 220, 30,
                    fee > 0 ? Loc.T($"Restschuld plus {G.MoneyShort(fee)} Vorfälligkeitsentschädigung.", $"Outstanding plus {G.MoneyShort(fee)} early repayment fee.") : null);
            }
            UiKit.Label(body, Tbl.Gray(Loc.T($"Zinsen pro Jahr: {G.MoneyShort(Bank.InterestYear())} · Raten pro Monat: {G.MoneyShort(Bank.MonthlyPayment())}", $"Interest per year: {G.MoneyShort(Bank.InterestYear())} · payments per month: {G.MoneyShort(Bank.MonthlyPayment())}")), 13);
        }
    }
}
