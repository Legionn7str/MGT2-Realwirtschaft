using System;
using System.Linq;

namespace Realwirtschaft
{
    /// <summary>
    /// Jahresprognose der börsennotierten Spielerfirma. Eine selbst ausgegebene Prognose verankert die
    /// Erwartungen der Analysten. Verfehlen wird härter bestraft als ein verfehlter Konsens, eine frühe
    /// Gewinnwarnung mildert den Absturz (wie bei echten Ad-hoc-Mitteilungen).
    /// </summary>
    public static class Guidance
    {
        static ModState S => State.S;
        static ExtState X => State.S.X;
        public static bool Available => Cfg.CapitalMarket.Value && OwnCorp.IsPublic;
        public static GuidanceData Active => S != null && X.Guide != null && X.Guide.Year == G.Year && X.Guide.Style > 0 ? X.Guide : null;

        public static void RegisterHandlers()
        {
            Decisions.Register("guidance", OnGuidanceDecision);
            Decisions.Register("guidance_warn", OnWarnDecision);
            Decisions.Register("guidance_raise", OnRaiseDecision);
        }

        static double YearRevenue(bool last)
        {
            double r = 0;
            try { var a = last ? G.M.finanzenJahrLast : G.M.finanzenJahr; for (int i = 50; i < 100; i++) r += a[i]; } catch { }
            return r;
        }
        static double YearProfit(bool last) { try { return last ? G.M.finanzenJahrLast_GetGewinn() : G.M.finanzenJahr_GetGewinn(); } catch { return 0; } }

        /// <summary>Analystenbasis für das neue Jahr: Vorjahr plus Wachstum aus der Pipeline.</summary>
        public static void Baseline(out double rev, out double profit, out double growth)
        {
            double lastRev = Math.Max(YearRevenue(true), Market.PlayerRevenueTTM());
            double lastProf = YearProfit(true);
            double pipe = 0;
            foreach (var g in G.AllGames) { try { if (g.developerID == G.PlayerId && g.inDevelopment) pipe += Econ.RefBudget(g.gameSize); } catch { } }
            foreach (var o in S.Orders) if (o.Status <= 1 && o.Kind != 8) pipe += o.TotalBudget * 0.6;
            growth = G.Clamp(0.02 + pipe / Math.Max(1, lastRev) * 0.12 - 0.04, -0.15, 0.35);
            growth += (Macro.Current - 1) * 0.8;
            rev = lastRev * (1 + growth);
            profit = lastProf > 0 ? lastProf * (1 + growth * 1.3) : rev * 0.04;
        }

        public static void YearStart()
        {
            if (S == null) return;
            EvaluatePrevious();
            if (!Available) return;
            Push();
        }

        /// <summary>Aus dem Fenster: Prognose nachträglich ausgeben (z. B. nach dem Börsengang).</summary>
        public static string OfferNow()
        {
            if (!Available) return Loc.T("Prognosen gibt es nur für börsennotierte Firmen.", "Guidance is only for listed companies.");
            if (X.Guide != null && X.Guide.Year == G.Year) return Loc.T("Für dieses Jahr gibt es schon eine Entscheidung.", "There is already a decision for this year.");
            if (S.Decisions.Any(d => d.Type == "guidance")) return Loc.T("Die Entscheidung wartet bereits.", "The decision is already waiting.");
            if (G.Month > 9) return Loc.T("So spät im Jahr gibt niemand mehr eine Jahresprognose aus.", "Nobody issues annual guidance this late in the year.");
            Push();
            return null;
        }

        static void Push()
        {
            Baseline(out double rev, out double prof, out double gr);
            string R(double lo, double hi) => G.MoneyShort(rev * lo) + "–" + G.MoneyShort(rev * hi);
            var d = Decisions.Push("guidance", Loc.T($"Jahresprognose {G.Year}", $"Guidance {G.Year}"),
                Loc.T($"Analysten erwarten für {G.Year} rund {G.MoneyShort(rev)} Umsatz ({G.Pct(gr, 1, true)}) und {G.MoneyShort(prof)} Gewinn. Deine Glaubwürdigkeit am Kapitalmarkt: {X.Credibility:0}/100.\n\nEine ambitionierte Prognose hebt den Kurs sofort, wird beim Verfehlen aber hart bestraft. Eine rechtzeitige Gewinnwarnung mildert den Absturz.",
                      $"Analysts expect about {G.MoneyShort(rev)} revenue ({G.Pct(gr, 1, true)}) and {G.MoneyShort(prof)} profit for {G.Year}. Your capital-market credibility: {X.Credibility:0}/100.\n\nAn ambitious outlook lifts the stock right away but is punished hard if missed. A timely profit warning softens the fall."),
                Loc.T($"Vorsichtig: Umsatz {R(0.92, 0.98)}", $"Cautious: revenue {R(0.92, 0.98)}"),
                Loc.T($"Realistisch: Umsatz {R(0.97, 1.03)}", $"Realistic: revenue {R(0.97, 1.03)}"),
                Loc.T($"Ambitioniert: Umsatz {R(1.08, 1.15)}", $"Ambitious: revenue {R(1.08, 1.15)}"),
                Loc.T("Keine Prognose ausgeben", "Issue no guidance"));
            if (d != null) { d.X = rev; d.Y = prof; d.ExpireWeek = G.Now + 4; }
        }

        static void OnGuidanceDecision(Decision d, int opt)
        {
            double rev = d.X, prof = d.Y;
            var g = new GuidanceData { Year = G.Year, Style = opt <= 2 ? opt + 1 : 0 };
            double[][] r = { new[] { 0.92, 0.98, 0.85, 0.95 }, new[] { 0.97, 1.03, 0.93, 1.05 }, new[] { 1.08, 1.15, 1.1, 1.25 } };
            double shock;
            if (g.Style > 0)
            {
                var k = r[g.Style - 1];
                g.RevLow = rev * k[0]; g.RevHigh = rev * k[1];
                g.ProfitLow = prof > 0 ? prof * k[2] : 0; g.ProfitHigh = prof > 0 ? prof * k[3] : 0;
                double cred = X.Credibility / 60.0;
                shock = g.Style == 1 ? -0.012 : g.Style == 2 ? 0.006 * cred : 0.03 * cred;
                News.Add(Loc.T($"{G.CompanyName} erwartet für {G.Year} {G.MoneyShort(g.RevLow)} bis {G.MoneyShort(g.RevHigh)} Umsatz.", $"{G.CompanyName} guides {G.MoneyShort(g.RevLow)} to {G.MoneyShort(g.RevHigh)} revenue for {G.Year}."), News.Own, -1, true);
            }
            else
            {
                shock = X.GuideHist.Any(h => h.Style > 0 && h.Year == G.Year - 1) ? -0.015 : -0.004;
                News.Add(Loc.T($"{G.CompanyName} verzichtet auf eine Jahresprognose.", $"{G.CompanyName} issues no annual guidance."), News.Own);
            }
            g.PriceReaction = shock;
            X.Guide = g;
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock += shock;
        }

        /// <summary>Analystenkonsens orientiert sich an der Prognose – je glaubwürdiger, desto stärker.</summary>
        public static double AnchorConsensus(double c)
        {
            var g = Active;
            if (g == null || g.ProfitHigh <= 0) return c;
            double mid = (g.ProfitLow + g.ProfitHigh) / 2 / 4.0;
            double w = 0.3 + X.Credibility / 250.0;
            return c * (1 - w) + mid * w;
        }

        /// <summary>Nach jedem Quartal (außer dem vierten): Hochrechnung gegen die Prognose.</summary>
        public static void OnQuarter()
        {
            var g = Active;
            if (g == null || G.Month == 1) return;
            int m = Math.Max(1, G.Month - 1);
            double ytd = YearRevenue(false);
            double mid = (g.RevLow + g.RevHigh) / 2;
            double w = m / 12.0;
            double proj = ytd * 12.0 / m * w + mid * (1 - w);
            if (m >= 6 && !g.Warned && proj < g.RevLow * 0.92)
            {
                var d = Decisions.Push("guidance_warn", Loc.T("Prognose in Gefahr", "Guidance at risk"),
                    Loc.T($"Hochgerechnet erreicht {G.CompanyName} nur etwa {G.MoneyShort(proj)} Umsatz – die Prognose liegt bei mindestens {G.MoneyShort(g.RevLow)}. Eine Gewinnwarnung kostet jetzt Kurs, ein Verfehlen zum Jahresende kostet deutlich mehr.",
                          $"Projected revenue is only about {G.MoneyShort(proj)} – guidance is at least {G.MoneyShort(g.RevLow)}. A profit warning costs some share price now; missing at year end costs much more."),
                    Loc.T("Gewinnwarnung: Prognose senken", "Profit warning: lower guidance"),
                    Loc.T("Prognose bestätigen", "Confirm guidance"));
                if (d != null) { d.X = proj; d.ExpireWeek = G.Now + 3; }
            }
            else if (m >= 6 && !g.Raised && proj > g.RevHigh * 1.08)
            {
                var d = Decisions.Push("guidance_raise", Loc.T("Prognose anheben?", "Raise guidance?"),
                    Loc.T($"Das Jahr läuft besser als gedacht: hochgerechnet etwa {G.MoneyShort(proj)} Umsatz, die Prognose endet bei {G.MoneyShort(g.RevHigh)}.",
                          $"The year is going better than planned: projected about {G.MoneyShort(proj)} revenue, guidance tops out at {G.MoneyShort(g.RevHigh)}."),
                    Loc.T("Prognose anheben", "Raise guidance"),
                    Loc.T("Nichts ändern (Überraschung zum Jahresende)", "Keep it (surprise at year end)"));
                if (d != null) { d.X = proj; d.ExpireWeek = G.Now + 3; }
            }
        }

        static void OnWarnDecision(Decision d, int opt)
        {
            var g = Active; if (g == null || opt != 0) return;
            double proj = d.X;
            double gap = G.Clamp((g.RevLow - proj) / Math.Max(1, g.RevLow), 0, 0.6);
            double ratio = proj / Math.Max(1, (g.RevLow + g.RevHigh) / 2);
            g.RevLow = proj * 0.97; g.RevHigh = proj * 1.03;
            g.ProfitLow *= ratio; g.ProfitHigh *= ratio;
            g.Warned = true;
            double shock = -Math.Min(0.15, gap * 0.6) * (1 - Board.IrDamping());
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock += shock;
            X.Credibility = G.Clamp(X.Credibility - 5, 0, 100);
            News.Add(Loc.T($"Gewinnwarnung: {G.CompanyName} senkt die Umsatzprognose auf {G.MoneyShort(g.RevLow)}–{G.MoneyShort(g.RevHigh)}. Aktie {G.Pct(shock, 1, true)}.", $"Profit warning: {G.CompanyName} cuts its revenue outlook to {G.MoneyShort(g.RevLow)}–{G.MoneyShort(g.RevHigh)}. Stock {G.Pct(shock, 1, true)}."), News.Own, -1, true);
        }

        static void OnRaiseDecision(Decision d, int opt)
        {
            var g = Active; if (g == null || opt != 0) return;
            double proj = d.X;
            double gap = G.Clamp(proj / Math.Max(1, g.RevHigh) - 1, 0, 0.5);
            double ratio = proj / Math.Max(1, (g.RevLow + g.RevHigh) / 2);
            g.RevLow = proj * 0.97; g.RevHigh = proj * 1.03;
            g.ProfitLow *= ratio; g.ProfitHigh *= ratio;
            g.Raised = true;
            double shock = Math.Min(0.08, gap * 0.4) * (X.Credibility / 60.0);
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock += shock;
            X.Credibility = G.Clamp(X.Credibility + 2, 0, 100);
            News.Add(Loc.T($"{G.CompanyName} hebt die Prognose auf {G.MoneyShort(g.RevLow)}–{G.MoneyShort(g.RevHigh)} an.", $"{G.CompanyName} raises guidance to {G.MoneyShort(g.RevLow)}–{G.MoneyShort(g.RevHigh)}."), News.Own, -1, true);
        }

        /// <summary>Im Januar: abgelaufenes Jahr gegen die Prognose prüfen.</summary>
        static void EvaluatePrevious()
        {
            var g = X.Guide;
            if (g == null || g.Year != G.Year - 1 || g.Outcome != -9) return;
            if (g.Style == 0) { g.Outcome = 0; X.GuideHist.Add(g); X.Guide = null; return; }
            g.ActualRev = YearRevenue(true); g.ActualProfit = YearProfit(true);
            double revGap = (g.RevLow - g.ActualRev) / Math.Max(1, g.RevLow);
            double profGap = g.ProfitLow > 0 ? (g.ProfitLow - g.ActualProfit) / Math.Max(1, g.ProfitLow) : -1;
            double shock;
            if (revGap > 0.01 || profGap > 0.05)
            {
                double gap = Math.Max(revGap, profGap * 0.5);
                shock = -Math.Min(0.3, gap * 1.5) * (g.Warned ? 0.4 : 1) * (1 - Board.IrDamping());
                g.Outcome = -1;
                X.Credibility = G.Clamp(X.Credibility - (g.Warned ? 6 : 15), 0, 100);
                S.Own.Satisfaction = G.Clamp(S.Own.Satisfaction - (g.Warned ? 4 : 10), 0, 100);
                News.Add(Loc.T($"{G.CompanyName} verfehlt die eigene Prognose: {G.MoneyShort(g.ActualRev)} Umsatz statt mindestens {G.MoneyShort(g.RevLow)}. Aktie {G.Pct(shock, 1, true)}.", $"{G.CompanyName} misses its own guidance: {G.MoneyShort(g.ActualRev)} revenue instead of at least {G.MoneyShort(g.RevLow)}. Stock {G.Pct(shock, 1, true)}."), News.Own, -1, true);
            }
            else if (g.ActualRev > g.RevHigh * 1.01)
            {
                double gap = g.ActualRev / Math.Max(1, g.RevHigh) - 1;
                shock = Math.Min(0.1, gap * 0.5);
                g.Outcome = 1;
                X.Credibility = G.Clamp(X.Credibility + 3, 0, 100);
                News.Add(Loc.T($"{G.CompanyName} übertrifft die eigene Prognose: {G.MoneyShort(g.ActualRev)} Umsatz. Aktie {G.Pct(shock, 1, true)}.", $"{G.CompanyName} beats its own guidance: {G.MoneyShort(g.ActualRev)} revenue. Stock {G.Pct(shock, 1, true)}."), News.Own, -1, true);
            }
            else
            {
                shock = 0.01;
                g.Outcome = 0;
                X.Credibility = G.Clamp(X.Credibility + 6, 0, 100);
                News.Add(Loc.T($"{G.CompanyName} erfüllt die Jahresprognose ({G.MoneyShort(g.ActualRev)} Umsatz).", $"{G.CompanyName} meets its annual guidance ({G.MoneyShort(g.ActualRev)} revenue)."), News.Own);
            }
            g.PriceReaction += shock;
            if (OwnCorp.IsPublic) OwnCorp.Me.PendingShock += shock;
            X.GuideHist.Add(g);
            if (X.GuideHist.Count > 30) X.GuideHist.RemoveAt(0);
            X.Guide = null;
        }
    }
}
