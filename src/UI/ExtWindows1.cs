using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Kleine Tabellenhilfen für die neuen Fenster.</summary>
    static class Tbl
    {
        public static void Head(Transform p, params object[] cols)
        {
            var row = UiKit.HBox(p, 20, 6, TextAnchor.MiddleLeft, 8);
            for (int i = 0; i + 1 < cols.Length; i += 2)
                UiKit.Label(row, "<b>" + cols[i] + "</b>", 12, Convert.ToSingle(cols[i + 1]));
        }
        public static RectTransform Row(Transform p, bool hl = false) => UiKit.Row(p, 26, null, hl);
        public static Text Cell(Transform row, string t, float w, bool right = false) => UiKit.Label(row, t, 12, w, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
        public static string Gray(string s) => "<color=#666666>" + s + "</color>";
        public static string Red(string s) => "<color=#A40000>" + s + "</color>";
        public static string Green(string s) => "<color=#1E7B1E>" + s + "</color>";
    }

    // =========================================================================== Prognose, Rating, Anleihen
    public class CapitalWindow : ModWindow
    {
        protected override string Title => Loc.T("Prognose, Rating & Anleihen", "Guidance, rating & bonds");
        protected override string IconName => "iconBank";
        double _amount = -1; int _years = 1;
        static readonly int[] Years = { 3, 5, 7, 10 };

        protected override void Build(RectTransform body)
        {
            if (!Cfg.CapitalMarket.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Jahresprognose", "Guidance"), Loc.T("Kreditrating", "Credit rating"), Loc.T("Anleihen", "Bonds") });
            if (Tab == 0) GuidanceTab(body); else if (Tab == 1) RatingTab(body); else BondTab(body);
        }

        void GuidanceTab(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 4);
            UiKit.Para(c, Loc.T("Börsennotierte Firmen geben zu Jahresbeginn eine Umsatzprognose aus. Sie verankert die Erwartungen der Analysten: Wer sie verfehlt, wird härter bestraft als bei einem normal verfehlten Konsens. Eine rechtzeitige Gewinnwarnung mildert den Absturz.",
                                "Listed companies issue a revenue outlook at the start of the year. It anchors analyst expectations: missing it is punished harder than a normal consensus miss. A timely profit warning softens the fall."), 13);
            UiKit.KV(c, Loc.T("Glaubwürdigkeit am Kapitalmarkt", "Capital-market credibility"), $"{X.Credibility:0} / 100", 300);
            var g = Guidance.Active;
            if (!OwnCorp.IsPublic) UiKit.Label(c, Tbl.Gray(Loc.T("Deine Firma ist nicht börsennotiert – keine Prognose nötig.", "Your company isn't listed – no guidance needed.")), 13);
            else if (g == null)
            {
                UiKit.Label(c, Loc.T($"Für {G.Year} gibt es keine Prognose.", $"No guidance for {G.Year}."), 14);
                UiKit.Button(c, Loc.T("Jetzt Prognose ausgeben", "Issue guidance now"), () => Result(Guidance.OfferNow(), Loc.T("Die Entscheidung erscheint gleich.", "The decision appears shortly.")), 260, 32);
            }
            else
            {
                double ytd = 0; try { for (int i = 50; i < 100; i++) ytd += G.M.finanzenJahr[i]; } catch { }
                string style = g.Style == 1 ? Loc.T("vorsichtig", "cautious") : g.Style == 2 ? Loc.T("realistisch", "realistic") : Loc.T("ambitioniert", "ambitious");
                UiKit.Header(c, Loc.T($"Prognose {g.Year} ({style})", $"Guidance {g.Year} ({style})"), "iconMarktforschung");
                UiKit.KV(c, Loc.T("Umsatz", "Revenue"), G.MoneyShort(g.RevLow) + " – " + G.MoneyShort(g.RevHigh), 300);
                if (g.ProfitHigh > 0) UiKit.KV(c, Loc.T("Gewinn", "Profit"), G.MoneyShort(g.ProfitLow) + " – " + G.MoneyShort(g.ProfitHigh), 300);
                UiKit.KV(c, Loc.T("Umsatz bisher", "Revenue so far"), G.MoneyShort(ytd) + Loc.T($" nach {Math.Max(0, G.Month - 1)} Monaten", $" after {Math.Max(0, G.Month - 1)} months"), 300);
                var row = UiKit.HBox(c, 22, 6);
                UiKit.Label(row, Loc.T("Fortschritt zur Untergrenze", "Progress to lower bound"), 13, 300);
                UiKit.Bar(row, (float)G.Clamp(ytd / Math.Max(1, g.RevLow), 0, 1), new Color(0.3f, 0.55f, 0.85f), G.Pct(ytd / Math.Max(1, g.RevLow), 0), 300, 18);
                if (g.Warned) UiKit.Label(c, Tbl.Red(Loc.T("Gewinnwarnung ausgegeben.", "Profit warning issued.")), 13);
                if (g.Raised) UiKit.Label(c, Tbl.Green(Loc.T("Prognose angehoben.", "Guidance raised.")), 13);
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Bisherige Prognosen", "Past guidance"), "iconArchiv");
            Tbl.Head(c, Loc.T("Jahr", "Year"), 60, Loc.T("Spanne", "Range"), 220, Loc.T("Ist", "Actual"), 120, Loc.T("Ergebnis", "Outcome"), 140, Loc.T("Kurs", "Stock"), 90);
            if (X.GuideHist.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine abgeschlossenen Prognosen.", "No completed guidance yet."));
            foreach (var h in Enumerable.Reverse(X.GuideHist))
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, h.Year.ToString(), 60);
                Tbl.Cell(r, h.Style == 0 ? Loc.T("keine", "none") : G.MoneyShort(h.RevLow) + " – " + G.MoneyShort(h.RevHigh), 220);
                Tbl.Cell(r, h.Style == 0 ? "–" : G.MoneyShort(h.ActualRev), 120);
                Tbl.Cell(r, h.Outcome == 1 ? Tbl.Green(Loc.T("übertroffen", "beaten")) : h.Outcome == 0 ? Loc.T("erreicht", "met") : h.Outcome == -1 ? Tbl.Red(Loc.T("verfehlt", "missed")) : "–", 140);
                Tbl.Cell(r, G.Colored(G.Pct(h.PriceReaction, 1, true), h.PriceReaction), 90);
            }
        }

        void RatingTab(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 4);
            int n = X.Notch;
            int target = Credit.ComputePlayer(out string why);
            UiKit.Header(c, Loc.T("Dein Kreditrating", "Your credit rating"), "iconBank");
            UiKit.KV(c, Loc.T("Aktuelles Rating", "Current rating"), "<b><size=20>" + Credit.Name(n) + "</size></b>" + (n >= 0 ? (Credit.InvestmentGrade(n) ? Tbl.Green(Loc.T("  Investment Grade", "  investment grade")) : Tbl.Red(Loc.T("  Hochzins (Junk)", "  high yield (junk)"))) : Tbl.Gray(Loc.T("  wird zum nächsten Quartal vergeben", "  assigned next quarter"))), 300);
            UiKit.KV(c, Loc.T("Ausblick", "Outlook"), X.Outlook > 0 ? Loc.T("negativ", "negative") : X.Outlook < 0 ? Loc.T("positiv", "positive") : Loc.T("stabil", "stable"), 300);
            UiKit.KV(c, Loc.T("Kennzahlen ergeben derzeit", "Metrics currently imply"), Credit.Name(target) + "  " + Tbl.Gray("(" + why + ")"), 300);
            double rate = Market.InterestRate(G.YearF);
            UiKit.KV(c, Loc.T("Anleihezins für dich", "Your bond yield"), G.Pct(rate + Credit.Spread(n >= 0 ? n : target), 2) + Tbl.Gray(Loc.T($"  (Basis {G.Pct(rate, 2)} + Risikoaufschlag)", $"  (base {G.Pct(rate, 2)} + spread)")), 300);
            UiKit.Separator(c);
            double rev = Market.PlayerRevenueTTM(), prof = Market.PlayerProfitTTM(), debt = Credit.PlayerDebt();
            UiKit.KV(c, Loc.T("Umsatz (12 Monate)", "Revenue (12 months)"), G.MoneyShort(rev), 300);
            UiKit.KV(c, Loc.T("Gewinn (12 Monate)", "Profit (12 months)"), G.Colored(G.MoneyShort(prof), prof), 300);
            UiKit.KV(c, Loc.T("Schulden (Kredit, Anleihen, Darlehen)", "Debt (loan, bonds, notes)"), G.MoneyShort(debt), 300);
            UiKit.KV(c, Loc.T("Nettoschulden / EBITDA", "Net debt / EBITDA"), prof > 0 ? ((debt - Math.Max(0, G.Money) * 0.8) / (prof + Credit.BondInterestYear())).ToString("0.0") + "×" : "–", 300);
            UiKit.Para(c, Tbl.Gray(Loc.T("Zum Vergleich: EA und Activision lagen meist bei BBB+ bis A−, Take-Two bei BBB, Ubisoft rutschte 2023/24 auf BB+ bis BB−. Ab BB+ gilt eine Firma als Hochzinsschuldner.", "For comparison: EA and Activision were mostly BBB+ to A−, Take-Two BBB, Ubisoft slid to BB+ to BB− in 2023/24. From BB+ down a company counts as high yield.")), 12);
            if (X.RatingLog.Count > 0)
            {
                UiKit.Header(c, Loc.T("Verlauf", "History"), "iconArchiv");
                foreach (var l in Enumerable.Reverse(X.RatingLog).Take(10)) UiKit.Label(c, l, 12);
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Ratings der größten börsennotierten Firmen", "Ratings of the largest listed companies"), "iconAktien");
            Tbl.Head(c, Loc.T("Firma", "Company"), 300, Loc.T("Rating", "Rating"), 80, Loc.T("Börsenwert", "Market cap"), 140, Loc.T("Schulden", "Debt"), 140);
            foreach (var co in Market.Listed.OrderByDescending(x => x.MarketCap).Take(15))
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, Market.NameOf(co), 300);
                Tbl.Cell(r, X.NpcNotch.TryGetValue(co.Id, out int nn) ? Credit.Name(nn) : "–", 80);
                Tbl.Cell(r, G.MoneyShort(co.MarketCap), 140);
                Tbl.Cell(r, G.MoneyShort(co.Debt), 140);
            }
        }

        void BondTab(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 5);
            UiKit.Para(c, Loc.T("Unternehmensanleihen bringen Kapital ohne Verwässerung. Der Kupon richtet sich nach dem Zinsniveau des Jahres und deinem Rating. Zinsen werden monatlich gebucht, die Rückzahlung erfolgt am Ende der Laufzeit.",
                                "Corporate bonds raise capital without dilution. The coupon follows the year's interest level and your rating. Interest is booked monthly, repayment happens at maturity."), 13);
            if (_amount < 0) _amount = Math.Max(2e6 * Econ.Cpi(), Market.PlayerRevenueTTM() * 0.2);
            var q = Credit.QuoteBond(_amount, Years[_years]);
            double max = Math.Max(q.Max, 4e6 * Econ.Cpi()), min = 2e6 * Econ.Cpi();
            _amount = G.Clamp(_amount, min, Math.Max(min * 1.01, max));
            SliderRow(c, Loc.T("Volumen", "Amount"), Mathf.Log((float)min), Mathf.Log((float)Math.Max(min * 1.01, max)), Mathf.Log((float)_amount), false, v => G.MoneyShort(Math.Exp(v)), v => { _amount = Math.Exp(v); }, 200, 300);
            DropRow(c, Loc.T("Laufzeit", "Maturity"), Years.Select(y => y + Loc.T(" Jahre", " years")).ToList(), _years, v => { _years = v; Rebuild(); }, 200, 200);
            q = Credit.QuoteBond(_amount, Years[_years]);
            if (q.Error != null) UiKit.Label(c, Tbl.Red(q.Error), 13);
            else
            {
                UiKit.KV(c, Loc.T("Kupon", "Coupon"), G.Pct(q.Coupon, 2) + Loc.T($" p. a. (Rating {Credit.Name(q.Notch)})", $" p.a. (rating {Credit.Name(q.Notch)})"), 200);
                UiKit.KV(c, Loc.T("Zinsen pro Jahr", "Interest per year"), G.MoneyShort(_amount * q.Coupon), 200);
                UiKit.KV(c, Loc.T("Emissionsgebühr", "Underwriting fee"), G.MoneyShort(q.Fee), 200);
                UiKit.KV(c, Loc.T("Maximal möglich", "Maximum possible"), G.MoneyShort(q.Max), 200);
            }
            UiKit.Button(c, Loc.T("Anleihe begeben", "Issue bond"), () => { string e = Credit.Issue(_amount, Years[_years]); Result(e, Loc.T("Anleihe platziert.", "Bond placed.")); }, 220, 32);
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Ausstehende Anleihen", "Outstanding bonds"), "iconKreditMinus");
            Tbl.Head(c, Loc.T("Volumen", "Amount"), 120, Loc.T("Kupon", "Coupon"), 80, Loc.T("Ausgabe", "Issued"), 90, Loc.T("Fällig", "Due"), 90, Loc.T("Zinsen gezahlt", "Interest paid"), 130, "", 220);
            var open = Credit.OpenBonds.ToList();
            if (open.Count == 0) UiKit.NoEntry(c, Loc.T("Keine Anleihen im Umlauf.", "No bonds outstanding."));
            foreach (var b in open)
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, G.MoneyShort(b.Principal), 120);
                Tbl.Cell(r, G.Pct(b.Coupon, 2), 80);
                Tbl.Cell(r, (b.IssueWeek / 48).ToString(), 90);
                Tbl.Cell(r, (b.MaturityWeek / 48).ToString(), 90);
                Tbl.Cell(r, G.MoneyShort(b.InterestPaid), 130);
                var bb = b;
                UiKit.Button(r, Loc.T($"Tilgen ({G.MoneyShort(Credit.CallPrice(b))})", $"Redeem ({G.MoneyShort(Credit.CallPrice(b))})"), () => Result(Credit.Redeem(bb), Loc.T("Anleihe getilgt.", "Bond redeemed.")), 210, 24);
            }
        }
    }

    // =========================================================================== Crowdfunding & Publishing
    public class ProjectFinanceWindow : ModWindow
    {
        protected override string Title => Loc.T("Crowdfunding & Publishing", "Crowdfunding & publishing");
        protected override string IconName => "iconDollar";
        int _proj; double _goal = -1; int _months = 18;

        protected override void Build(RectTransform body)
        {
            if (!Cfg.ProjectFinance.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Crowdfunding", "Crowdfunding"), Loc.T("Publishing-Vorschuss", "Publishing advance") });
            if (Tab == 0) Crowd(body); else Publishing(body);
        }

        void Crowd(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 5);
            UiKit.Para(c, Loc.T("Alles oder nichts: Nur wenn das Ziel erreicht wird, fließt Geld. Plattform und Zahlungsdienst behalten etwa 9 %, die Dankeschöns kosten rund 15 % und werden beim Release fällig. Unterstützer erwarten das Spiel zum versprochenen Termin.",
                                "All or nothing: money only flows if the goal is reached. Platform and payment fees take about 9%, rewards cost about 15% and are due at release. Backers expect the game by the promised date."), 13);
            if (!ProjectFinance.CrowdAvailable) { UiKit.Label(c, Tbl.Gray(Loc.T("Crowdfunding-Plattformen für Spiele gibt es erst ab 2009 (Kickstarter).", "Crowdfunding platforms for games only exist from 2009 (Kickstarter).")), 14); return; }
            var run = X.Campaigns.FirstOrDefault(x => x.Status == 0);
            if (run != null)
            {
                UiKit.Header(c, Loc.T($"Laufende Kampagne: {run.Title}", $"Running campaign: {run.Title}"), "iconDollar");
                var row = UiKit.HBox(c, 24, 6);
                UiKit.Label(row, Loc.T("Gesammelt", "Pledged"), 14, 200);
                UiKit.Bar(row, (float)G.Clamp(run.Pledged / Math.Max(1, run.Goal), 0, 1), run.Pledged >= run.Goal ? new Color(0.2f, 0.6f, 0.25f) : new Color(0.85f, 0.55f, 0.15f), G.MoneyShort(run.Pledged) + " / " + G.MoneyShort(run.Goal), 360, 20);
                UiKit.KV(c, Loc.T("Unterstützer", "Backers"), G.Num(run.Backers), 200);
                UiKit.KV(c, Loc.T("Restlaufzeit", "Time left"), G.Weeks(Math.Max(0, run.EndWeek - G.Now)), 200);
            }
            else
            {
                UiKit.Header(c, Loc.T("Neue Kampagne", "New campaign"), "iconDollar");
                var games = ProjectFinance.CrowdCandidates().ToList();
                var orders = ProjectFinance.CrowdOrders().ToList();
                var names = games.Select(g => g.GetNameSimple() + Loc.T(" (eigenes Spiel)", " (own game)")).Concat(orders.Select(o => Subsidiaries.OrderTitle(o) + " (" + G.PubName(o.PubId) + ")")).ToList();
                if (names.Count == 0) UiKit.Label(c, Tbl.Gray(Loc.T("Kein passendes Projekt: Starte ein eigenes Spiel oder einen Tochterfirmen-Auftrag.", "No suitable project: start an own game or a subsidiary order.")), 13);
                else
                {
                    _proj = G.Clamp(_proj, 0, names.Count - 1);
                    DropRow(c, Loc.T("Projekt", "Project"), names, _proj, v => { _proj = v; _goal = -1; Rebuild(); }, 200, 460);
                    gameScript g = _proj < games.Count ? games[_proj] : null;
                    Order o = _proj >= games.Count ? orders[_proj - games.Count] : null;
                    int genre = g ? g.maingenre : o.Genre, size = g ? g.gameSize : o.Size; double hype = g ? g.hype : 10;
                    gameScript ip = g ? ((g.typ_nachfolger || g.typ_remaster || g.typ_spinoff) ? G.Game(g.originalGameID) : null) : G.Game(o.BaseGameId);
                    double pot = ProjectFinance.Potential(genre, size, hype, ip, out string why);
                    UiKit.KV(c, Loc.T("Einschätzung der Community", "Community estimate"), G.MoneyShort(pot * 0.6) + " – " + G.MoneyShort(pot * 1.5) + (why.Length > 0 ? Tbl.Gray("  (" + why + ")") : ""), 200);
                    if (_goal < 0) _goal = Math.Max(10000 * Econ.Cpi(), pot * 0.6);
                    double lo = 10000 * Econ.Cpi(), hi = Math.Max(lo * 10, pot * 4);
                    SliderRow(c, Loc.T("Ziel", "Goal"), Mathf.Log((float)lo), Mathf.Log((float)hi), Mathf.Log((float)G.Clamp(_goal, lo, hi)), false, v => G.MoneyShort(Math.Exp(v)), v => _goal = Math.Exp(v), 200, 300);
                    SliderRow(c, Loc.T("Versprochener Release", "Promised release"), 6, 36, _months, true, v => Loc.T($"in {v:0} Monaten", $"in {v:0} months"), v => _months = (int)v, 200, 300);
                    UiKit.Button(c, Loc.T("Kampagne starten", "Launch campaign"), () => Result(ProjectFinance.Launch(g, o, _goal, _months), Loc.T("Kampagne gestartet.", "Campaign launched.")), 220, 32);
                }
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Bisherige Kampagnen", "Past campaigns"), "iconArchiv");
            Tbl.Head(c, Loc.T("Projekt", "Project"), 260, Loc.T("Ziel", "Goal"), 100, Loc.T("Gesammelt", "Pledged"), 100, Loc.T("Unterstützer", "Backers"), 100, Loc.T("Status", "Status"), 160);
            foreach (var k in Enumerable.Reverse(X.Campaigns).Where(x => x.Status != 0))
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, k.Title, 260); Tbl.Cell(r, G.MoneyShort(k.Goal), 100); Tbl.Cell(r, G.MoneyShort(k.Pledged), 100); Tbl.Cell(r, G.Num(k.Backers), 100);
                Tbl.Cell(r, k.Status == 1 ? Tbl.Green(Loc.T("finanziert", "funded")) : k.Status == 2 ? Tbl.Red(Loc.T("gescheitert", "failed")) : k.Status == 3 ? Loc.T("ausgeliefert", "delivered") : Tbl.Red(Loc.T("enttäuscht", "disappointed")), 160);
            }
        }

        void Publishing(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 4);
            UiKit.Para(c, Loc.T("Ein Publisher zahlt einen Vorschuss und übernimmt Vertrieb und Marketing. Dafür behält er einen Teil aller Erlöse, und dein Anteil wird so lange einbehalten, bis der Vorschuss verrechnet ist (Recoup). Gut gegen das Flop-Risiko, teuer bei einem Hit.",
                                "A publisher pays an advance and handles distribution and marketing. In return it keeps part of all revenue, and your share is withheld until the advance is recouped. Good insurance against a flop, expensive for a hit."), 13);
            UiKit.Header(c, Loc.T("Eigene Spiele in Entwicklung", "Own games in development"), "iconPublisher");
            Tbl.Head(c, Loc.T("Spiel", "Game"), 260, Loc.T("Fortschritt", "Progress"), 90, "Hype", 60, Loc.T("Umsatzerwartung", "Revenue estimate"), 150, "", 220);
            var cands = ProjectFinance.PubCandidates().ToList();
            if (cands.Count == 0) UiKit.NoEntry(c, Loc.T("Kein eigenes Spiel ab 15 % Fortschritt ohne Publishing-Vertrag.", "No own game past 15% progress without a publishing deal."));
            foreach (var g in cands)
            {
                var r = Tbl.Row(c);
                double prog = 0; try { prog = g.GetProzentGesamt(); } catch { }
                Tbl.Cell(r, g.GetNameSimple(), 260); Tbl.Cell(r, prog.ToString("0") + " %", 90); Tbl.Cell(r, g.hype.ToString("0"), 60); Tbl.Cell(r, G.MoneyShort(ProjectFinance.ExpectedRevenue(g)), 150);
                var gg = g;
                var b = UiKit.Button(r, Loc.T("Angebote einholen", "Request offers"), () => Result(ProjectFinance.RequestOffers(gg), Loc.T("Angebote erscheinen als Ereignisse.", "Offers appear as events.")), 210, 24);
                if (!ProjectFinance.CanRequest(g, out _)) UiKit.SetInteractable(b, false);
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Verträge", "Contracts"), "iconArchiv");
            Tbl.Head(c, Loc.T("Spiel", "Game"), 220, "Publisher", 180, Loc.T("Vorschuss", "Advance"), 100, Loc.T("Anteil", "Share"), 70, Loc.T("Verrechnet", "Recouped"), 160, Loc.T("Abgeführt", "Paid"), 100);
            if (X.PubDeals.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Publishing-Verträge.", "No publishing deals yet."));
            foreach (var d in Enumerable.Reverse(X.PubDeals))
            {
                var g = G.Game(d.GameId);
                var r = Tbl.Row(c);
                Tbl.Cell(r, g ? g.GetNameSimple() : "?", 220); Tbl.Cell(r, G.PubName(d.PubId), 180); Tbl.Cell(r, G.MoneyShort(d.Advance), 100); Tbl.Cell(r, G.Pct(d.PubShare, 0), 70);
                UiKit.Bar(r, (float)G.Clamp(d.Recouped / Math.Max(1, d.Advance), 0, 1), new Color(0.3f, 0.55f, 0.85f), G.Pct(d.Recouped / Math.Max(1, d.Advance), 0), 150, 16);
                Tbl.Cell(r, G.MoneyShort(d.PaidOut), 100);
            }
        }
    }

    // =========================================================================== Ranking, Jahresbericht, Konjunktur
    public class RankingWindow : ModWindow
    {
        protected override string Title => Loc.T("Branche & Konjunktur", "Industry & economy");
        protected override string IconName => "iconStatistics2";
        int _year = -1;

        protected override void Build(RectTransform body)
        {
            Ranking.Migrate();
            TabBar(body, new[] { Loc.T("Branchenranking", "Industry ranking"), Loc.T("Jahresbericht", "Annual report"), Loc.T("Konjunktur", "Economy"), Loc.T("Übernahmen", "M&A") });
            if (Tab == 0) Rank(body); else if (Tab == 1) Report(body); else if (Tab == 2) Economy(body); else Deals(body);
        }

        void Rank(RectTransform body)
        {
            var X = State.S.X;
            if (X.Rankings.Count == 0) { UiKit.NoEntry(body, Loc.T("Das erste Ranking erscheint zum Jahreswechsel.", "The first ranking appears at the turn of the year.")); return; }
            var years = X.Rankings.Select(r => r.Year).ToList();
            int idx = _year < 0 ? years.Count - 1 : Math.Max(0, years.IndexOf(_year));
            DropRow(body, Loc.T("Jahr", "Year"), years.Select(y => y.ToString()).ToList(), idx, v => { _year = years[v]; Rebuild(); }, 80, 120);
            var ry = X.Rankings[idx];
            UiKit.Label(body, Loc.T($"Gesamtumsatz der erfassten Firmen: {G.MoneyShort(ry.MarketTotal)}", $"Total revenue of tracked companies: {G.MoneyShort(ry.MarketTotal)}")
                + (ry.ExHardware ? Tbl.Gray(Loc.T("  · dein Umsatz ohne Konsolen- und Controllerverkäufe (die Konkurrenz verbucht keinen Hardware-Umsatz)", "  · your revenue excludes console and controller sales (rivals book no hardware revenue)")) : ""), 13);
            Tbl.Head(body, "#", 40, "±", 50, Loc.T("Firma", "Company"), 300, Loc.T("Umsatz", "Revenue"), 120, Loc.T("Gewinn", "Profit"), 120, Loc.T("Wert", "Value"), 120, Loc.T("Anteil", "Share"), 80);
            UiKit.Scroll(body, out var c, 2);
            void Line(RankEntry e)
            {
                var r = Tbl.Row(c, e.IsPlayer);
                Tbl.Cell(r, e.Rank.ToString(), 40);
                string mv = e.PrevRank <= 0 ? Tbl.Gray(Loc.T("neu", "new")) : e.PrevRank > e.Rank ? Tbl.Green("+" + (e.PrevRank - e.Rank)) : e.PrevRank < e.Rank ? Tbl.Red("−" + (e.Rank - e.PrevRank)) : "±0";
                Tbl.Cell(r, mv, 50);
                Tbl.Cell(r, (e.IsPlayer ? "<b>" : "") + e.Name + (e.IsPlayer ? "</b>" : ""), 300);
                Tbl.Cell(r, G.MoneyShort(e.Revenue), 120); Tbl.Cell(r, G.Colored(G.MoneyShort(e.Profit), e.Profit), 120); Tbl.Cell(r, G.MoneyShort(e.Value), 120);
                Tbl.Cell(r, G.Pct(e.Revenue / Math.Max(1, ry.MarketTotal), 1), 80);
            }
            foreach (var e in ry.Top) Line(e);
            if (ry.Player != null && !ry.Top.Any(e => e.IsPlayer)) { UiKit.Label(c, "…", 12); Line(ry.Player); }
        }

        void Report(RectTransform body)
        {
            var X = State.S.X;
            if (X.Reports.Count == 0) { UiKit.NoEntry(body, Loc.T("Der erste Jahresbericht erscheint zum Jahreswechsel.", "The first annual report appears at the turn of the year.")); return; }
            var years = X.Reports.Select(r => r.Year).ToList();
            int idx = _year < 0 || !years.Contains(_year) ? years.Count - 1 : years.IndexOf(_year);
            DropRow(body, Loc.T("Jahr", "Year"), years.Select(y => y.ToString()).ToList(), idx, v => { _year = years[v]; Rebuild(); }, 80, 120);
            var r = X.Reports[idx];
            UiKit.Scroll(body, out var c, 3);
            UiKit.Header(c, Loc.T($"Jahresbericht {r.Year} – {G.CompanyName}", $"Annual report {r.Year} – {G.CompanyName}"), "iconFinanzJahr");
            double gr = r.PrevRevenue > 0 ? r.Revenue / r.PrevRevenue - 1 : 0;
            bool exHw = State.S.X.Rankings.Any(y => y.Year == r.Year && y.ExHardware);
            UiKit.KV(c, exHw ? Loc.T("Umsatz (Konzern, ohne Hardware)", "Group revenue (excl. hardware)") : Loc.T("Umsatz (Konzern)", "Group revenue"), G.MoneyShort(r.Revenue) + (r.PrevRevenue > 0 ? "  " + G.Colored(G.Pct(gr, 1, true), gr) : ""), 300);
            UiKit.KV(c, Loc.T("Gewinn", "Profit"), G.Colored(G.MoneyShort(r.Profit), r.Profit), 300);
            UiKit.KV(c, Loc.T("Umsatzrendite", "Margin"), r.Revenue > 0 ? G.Pct(r.Profit / r.Revenue, 1) : "–", 300);
            UiKit.KV(c, Loc.T("Branchenrang / Marktanteil", "Industry rank / share"), r.Rank + " / " + G.Pct(r.MarketShare, 1), 300);
            UiKit.KV(c, Loc.T("Unternehmenswert", "Company value"), G.MoneyShort(r.Valuation), 300);
            UiKit.KV(c, Loc.T("Barmittel / Schulden", "Cash / debt"), G.MoneyShort(r.Cash) + " / " + G.MoneyShort(r.Debt), 300);
            UiKit.KV(c, Loc.T("Kreditrating", "Credit rating"), r.Rating, 300);
            UiKit.KV(c, Loc.T("Beschäftigte", "Employees"), r.Employees.ToString(), 300);
            UiKit.KV(c, Loc.T("Veröffentlichungen", "Releases"), Loc.T($"{r.Releases} (Hits {r.Hits}, Flops {r.Flops}, Ø-Wertung {r.AvgReview:0} %)", $"{r.Releases} (hits {r.Hits}, flops {r.Flops}, avg. rating {r.AvgReview:0}%)"), 300);
            if (r.BestGame.Length > 0) UiKit.KV(c, Loc.T("Bestes Spiel", "Best game"), r.BestGame + " (" + r.BestReview + " %)", 300);
            if (r.GuidanceOutcome != -9) UiKit.KV(c, Loc.T("Prognose", "Guidance"), r.GuidanceOutcome == 1 ? Loc.T("übertroffen", "beaten") : r.GuidanceOutcome == 0 ? Loc.T("erreicht", "met") : Loc.T("verfehlt", "missed"), 300);
            if (r.Dividends > 0) UiKit.KV(c, Loc.T("Dividenden", "Dividends"), G.MoneyShort(r.Dividends), 300);
            if (r.Highlights.Count > 0)
            {
                UiKit.Separator(c);
                UiKit.Header(c, Loc.T("Wichtige Ereignisse", "Key events"), "iconInfo");
                foreach (var h in r.Highlights) UiKit.Para(c, "• " + h, 12);
            }
        }

        void Economy(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 4);
            double f = Macro.Current;
            UiKit.Header(c, Loc.T("Konsumklima für Spiele", "Consumer climate for games"), "iconMarktforschung");
            UiKit.KV(c, Loc.T("Nachfragefaktor", "Demand factor"), G.Colored(G.Pct(f - 1, 1, true), f - 1) + "  " + Tbl.Gray(X.DemandPhase), 260);
            UiKit.KV(c, Loc.T("Zinsniveau", "Interest level"), G.Pct(Market.InterestRate(G.YearF), 2), 260);
            UiKit.KV(c, Loc.T("Börsenphase", "Market phase"), State.S.Market.Phase, 260);
            if (X.DemandHist.Count > 1) UiKit.LineChart(c, X.DemandHist, 900, 180, new Color(0.25f, 0.5f, 0.8f), Loc.T("Nachfragefaktor (monatlich)", "Demand factor (monthly)"));
            UiKit.Para(c, Tbl.Gray(Loc.T("Historische Phasen: Videospiel-Crash 1983–85, Golfkrise 1990/91, Dotcom-Crash 2001, Finanzkrise 2008/09, Pandemie-Boom 2020/21 und Normalisierung 2022. Danach entstehen zufällige Konjunkturzyklen. Der Faktor wirkt auf alle Spieleverkäufe – auch der Konkurrenz – und damit auf Umsätze und Aktienkurse.",
                                           "Historical phases: video game crash 1983–85, Gulf crisis 1990/91, dot-com crash 2001, financial crisis 2008/09, pandemic boom 2020/21 and normalisation 2022. After that, random business cycles occur. The factor affects all game sales – rivals too – and thus revenue and share prices.")), 12);
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Nachfrage-Einflüsse deiner Spiele", "Demand effects on your games"), "iconGames");
            int n = 0;
            foreach (var g in G.AllGames.Where(x => x.isOnMarket && Calendar.IsOwn(x)).OrderByDescending(x => x.sellsPerWeek != null && x.sellsPerWeek.Length > 0 ? x.sellsPerWeek[0] : 0).Take(20))
            {
                string why = Macro.GameWhy(g.myID);
                if (why.Length == 0) continue;
                UiKit.Label(c, "<b>" + g.GetNameSimple() + "</b>: " + why, 12); n++;
            }
            if (n == 0) UiKit.NoEntry(c, Loc.T("Keine besonderen Einflüsse.", "No special effects."));
        }

        void Deals(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Para(body, Loc.T("Ab 2026 übernehmen große Konzerne kleinere Firmen – häufiger bei guter Börsenstimmung und billigem Geld. Hältst du Anteile am Ziel, kannst du mitbieten.", "From 2026 large groups acquire smaller firms – more often in good markets with cheap money. If you hold shares in the target, you can bid."), 13);
            UiKit.Scroll(body, out var c, 2);
            if (X.DealLog.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Übernahmen durch Rivalen.", "No acquisitions by rivals yet."));
            foreach (var l in Enumerable.Reverse(X.DealLog)) UiKit.Label(c, l, 13);
        }
    }

    // =========================================================================== Vorstand & Abwerben
    public class BoardWindow : ModWindow
    {
        protected override string Title => Loc.T("Vorstand & Führungskräfte", "Board & executives");
        protected override string IconName => "iconCEO";
        double _salary = 1.0; int _sev = 1, _years = 0; double _premium = 0.1; int _sub;
        static readonly int[] SevMonths = { 6, 12, 24 };
        static readonly int[] YearsOpt = { 3, 5 };

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Board.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Vorstand", "Board"), Loc.T("Kandidaten", "Candidates"), Loc.T("Abwerben", "Poaching") });
            if (Tab == 0) Members(body); else if (Tab == 1) Candidates(body); else Poach(body);
        }

        void Members(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 5);
            double total = State.S.X.Board.Sum(e => e.Salary);
            UiKit.Label(c, Loc.T($"Vorstandsvergütung gesamt: {G.MoneyShort(total)} pro Jahr", $"Total board pay: {G.MoneyShort(total)} per year"), 13);
            for (int r = 0; r < 4; r++)
            {
                var e = Board.Of(r);
                UiKit.Header(c, Board.RoleName(r), "iconManagement");
                UiKit.Label(c, Tbl.Gray(Board.RoleEffect(r)), 12);
                if (e == null) { UiKit.Label(c, Loc.T("unbesetzt – Kandidaten im zweiten Reiter", "vacant – candidates in the second tab"), 13); continue; }
                var row = UiKit.HBox(c, 22, 6);
                UiKit.Label(row, "<b>" + e.Name + "</b>" + (e.FromCompany >= 0 ? Tbl.Gray(Loc.T($"  (zuvor {G.PubName(e.FromCompany)})", $"  (formerly {G.PubName(e.FromCompany)})")) : ""), 13, 380);
                UiKit.Bar(row, e.Skill / 100f, UiKit.ValueColor(e.Skill / 100.0), Loc.T("Fähigkeit ", "Skill ") + e.Skill, 200, 18);
                UiKit.KV(c, Loc.T("Gehalt / Markt", "Pay / market"), G.MoneyShort(e.Salary) + " / " + G.MoneyShort(Board.MarketSalary(e.Skill)), 220, 12);
                UiKit.KV(c, Loc.T("Vertrag bis / Loyalität", "Contract until / loyalty"), (e.ContractEnd / 48) + " / " + e.Loyalty.ToString("0"), 220, 12);
                var ee = e;
                UiKit.Button(c, Loc.T($"Abberufen (Abfindung {G.MoneyShort(Board.SeveranceCost(e))})", $"Remove (severance {G.MoneyShort(Board.SeveranceCost(e))})"), () => Result(Board.Dismiss(ee)), 320, 26);
            }
        }

        void Candidates(RectTransform body)
        {
            var pool = Board.Pool();
            UiKit.Para(body, Loc.T("Kandidaten vom Arbeitsmarkt (alle drei Monate neu). Höheres Gehalt und eine großzügigere Abfindungsklausel erhöhen die Zusage." + (G.CountryId == 5 ? " In Deutschland sind Vorstandsverträge auf fünf Jahre begrenzt und Abfindungen nach Kodex auf zwei Jahresgehälter." : ""),
                                   "Candidates from the job market (refreshed every three months). Higher pay and a more generous severance clause raise acceptance." + (G.CountryId == 5 ? " In Germany board contracts are limited to five years and severance to two annual salaries under the code." : "")), 12);
            SliderRow(body, Loc.T("Gehaltsangebot", "Pay offer"), 0.8f, 1.5f, (float)_salary, false, v => G.Pct(v, 0) + Loc.T(" der Erwartung", " of expectation"), v => _salary = v, 200, 240);
            var opts = UiKit.HBox(body, 30, 8);
            UiKit.Label(opts, Loc.T("Abfindungsklausel", "Severance clause"), 14, 200);
            UiKit.Dropdown(opts, SevMonths.Select(m => m + Loc.T(" Monate", " months")).ToList(), _sev, v => { _sev = v; Rebuild(); }, 150);
            UiKit.Label(opts, Loc.T("Laufzeit", "Term"), 14, 80);
            UiKit.Dropdown(opts, YearsOpt.Select(y => y + Loc.T(" Jahre", " years")).ToList(), _years, v => { _years = v; Rebuild(); }, 120);
            Tbl.Head(body, Loc.T("Position", "Role"), 80, Loc.T("Name", "Name"), 220, Loc.T("Fähigkeit", "Skill"), 80, Loc.T("Erwartet", "Expects"), 120, Loc.T("Zusage", "Accept"), 80, "", 160);
            UiKit.Scroll(body, out var c, 2);
            foreach (var e in pool.OrderBy(x => x.Role).ThenByDescending(x => x.Skill).ToList())
            {
                var r = Tbl.Row(c, Board.Of(e.Role) == null);
                Tbl.Cell(r, Board.RoleShort(e.Role), 80); Tbl.Cell(r, e.Name, 220); Tbl.Cell(r, e.Skill.ToString(), 80); Tbl.Cell(r, G.MoneyShort(e.Salary), 120);
                double offer = e.Salary * _salary;
                Tbl.Cell(r, G.Pct(Board.AcceptChance(e, offer, SevMonths[_sev]), 0), 80);
                var ee = e;
                var b = UiKit.Button(r, Loc.T("Anbieten", "Offer"), () => { string err = Board.Hire(ee, offer, SevMonths[_sev], YearsOpt[_years], out bool ok); Result(err, ok ? Loc.T("Zusage!", "Accepted!") : null); }, 150, 24);
                if (Board.Of(e.Role) != null) UiKit.SetInteractable(b, false);
            }
        }

        void Poach(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Erfundene Manager anderer Firmen lassen sich abwerben – mit Antrittsbonus (Ablöse für verfallende Aktien) und mehr Gehalt. Firmen unter Druck verlieren ihre Leute leichter. Echte Persönlichkeiten bleiben bei ihren Firmen.",
                                   "Fictional managers of other companies can be poached – with a signing bonus (buyout of forfeited equity) and higher pay. Companies under pressure lose people more easily. Real personalities stay with their companies."), 12);
            SliderRow(body, Loc.T("Zusätzlicher Aufschlag", "Extra premium"), 0f, 0.6f, (float)_premium, false, v => "+" + G.Pct(v, 0), v => _premium = v, 200, 240);
            var subs = Subsidiaries.MySubs.ToList();
            if (subs.Count > 0)
            {
                _sub = G.Clamp(_sub, 0, subs.Count - 1);
                DropRow(body, Loc.T("Ziel-Tochter für CEO", "Target subsidiary for CEO"), subs.Select(p => p.GetName()).ToList(), _sub, v => { _sub = v; }, 200, 320);
            }
            Tbl.Head(body, Loc.T("Name", "Name"), 190, Loc.T("Firma", "Company"), 180, "V/M/F/C", 110, Loc.T("Rolle", "Role"), 50, Loc.T("Bonus", "Bonus"), 90, Loc.T("Chance", "Chance"), 60, "", 250);
            UiKit.Scroll(body, out var c, 2);
            foreach (var ceo in Board.PoachTargets().Where(x => !x.Real).Take(25).ToList())
            {
                int role = Board.BestRole(ceo);
                var r = Tbl.Row(c);
                Tbl.Cell(r, ceo.Name, 190); Tbl.Cell(r, G.PubName(ceo.CompanyId), 180); Tbl.Cell(r, $"{ceo.Vision}/{ceo.Mgmt}/{ceo.Finance}/{ceo.Charisma}", 110);
                Tbl.Cell(r, Board.RoleShort(role), 50); Tbl.Cell(r, G.MoneyShort(Board.SigningBonus(ceo, role) * (1 + _premium)), 90); Tbl.Cell(r, G.Pct(Board.PoachChance(ceo, _premium), 0), 60);
                var cc = ceo; int rr = role;
                var b1 = UiKit.Button(r, Loc.T("Vorstand", "Board"), () => { string e = Board.Poach(cc, rr, -1, _premium, out bool ok); Result(e, ok ? Loc.T("Wechsel perfekt!", "Deal done!") : null); }, 110, 24);
                if (Board.Of(role) != null) UiKit.SetInteractable(b1, false);
                if (subs.Count > 0)
                {
                    var b2 = UiKit.Button(r, Loc.T("CEO Tochter", "Sub CEO"), () => { var sp = subs[G.Clamp(_sub, 0, subs.Count - 1)]; string e = Board.Poach(cc, rr, sp.myID, _premium, out bool ok); Result(e, ok ? Loc.T("Wechsel perfekt!", "Deal done!") : null); }, 120, 24);
                }
            }
        }
    }
}
