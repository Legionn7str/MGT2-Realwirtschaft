using System;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Konzernabteilungen: Marketing und Recht.</summary>
    public class DeptWindow : ModWindow
    {
        protected override string Title => Loc.T("Konzernabteilungen", "Corporate departments");
        protected override string IconName => "iconManagement";
        protected override Vector2 Size => new Vector2(1100, 760);
        static DeptState D => State.S.X.Dept;

        protected override void Build(RectTransform body)
        {
            if (!Departments.On) { UiKit.Label(body, Tbl.Red(Loc.T("In diesem Spielstand ausgeschaltet (Feature „Konzern-Marketing & Rechtsabteilung“).", "Switched off in this save (feature \"Corporate marketing & legal\").")), 14); return; }
            TabBar(body, new[] { Loc.T("Marketing & PR", "Marketing & PR"), Loc.T("Rechtsabteilung", "Legal department") });
            if (Tab == 0) MarketingTab(body); else LegalTab(body);
        }

        void LevelTable(Transform col, int cur, Func<int, string> name, int[] heads, Func<int, double> monthly, Func<int, string> effect, Func<int, string> set)
        {
            Tbl.Head(col, Loc.T("Stufe", "Level"), 250, Loc.T("Leute", "People"), 60, Loc.T("Im Monat", "Per month"), 90, "", 120);
            for (int l = 0; l <= 5; l++)
            {
                int ll = l;
                var r = Tbl.Row(col, l == cur);
                Tbl.Cell(r, (l == cur ? "<b>" : "") + name(l) + (l == cur ? "</b>" : ""), 250);
                Tbl.Cell(r, heads[l].ToString(), 60, true);
                Tbl.Cell(r, l == 0 ? "–" : G.MoneyShort(monthly(l)), 90, true);
                if (l != cur) UiKit.Button(r, l > cur ? Loc.T("Ausbauen", "Expand") : Loc.T("Verkleinern", "Reduce"), () => Result(set(ll)), 110, 22, effect(l));
                else UiKit.Label(r, Tbl.Green(Loc.T("aktuell", "current")), 12, 110);
            }
        }

        void MarketingTab(RectTransform body)
        {
            var d = D;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Konzernmarketing", "Corporate marketing"), "iconMarketing");
            UiKit.Para(left, Tbl.Gray(Loc.T("Eine eigene Marketingabteilung pflegt die Marke des Konzerns, macht deine Spiele bekannter, verhandelt mit Agenturen und Streamern, fängt Shitstorms ab und führt Award-Kampagnen. Aufbau kostet Recruiting, Verkleinern Abfindungen.",
                                            "An own marketing department builds the group's brand, makes your games better known, negotiates with agencies and streamers, cushions backlash and runs award campaigns. Building up costs recruiting, reducing costs severance.")), 12);
            LevelTable(left, d.MktLevel, Departments.MktName, Departments.MktHeads, Departments.MktMonthly,
                l => Loc.T($"Nachfrage eigener Spiele +{l * 0.8:0.#} %, Agenturen −{l * 4} %, Kampagnen-Hype +{l * 3} %, Rufschäden −{l * 8} %", $"Own game demand +{l * 0.8:0.#}%, agencies −{l * 4}%, campaign hype +{l * 3}%, reputation damage −{l * 8}%"),
                Departments.SetMkt);
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Markenpflege", "Brand building"), "iconHype");
            SliderRow(left, Loc.T("Markenbudget im Monat", "Brand budget per month"), 0, 40, (float)(d.BrandBudget / Math.Max(1, 50000 * Econ.Cpi())), true, v => G.MoneyShort(v * 50000 * Econ.Cpi()), v => d.BrandBudget = v * 50000 * Econ.Cpi(), 200, 220);
            UiKit.Label(left, Tbl.Gray(Loc.T("Imagekampagnen bauen Markenstärke, Vertrauen und Fans auf. Mit größerer Abteilung wirkt jeder Dollar mehr; ohne Budget verblasst die Marke langsam.", "Image campaigns build brand strength, trust and fans. A larger department makes each dollar count more; without budget the brand slowly fades.")), 11);
            var ct = UiKit.Toggle(left, Loc.T($"Krisen-PR-Team ({G.MoneyShort(Departments.CrisisMonthly())} im Monat, ab Stufe 2): Rufschäden −15 %", $"Crisis PR team ({G.MoneyShort(Departments.CrisisMonthly())} per month, from level 2): reputation damage −15%"), d.CrisisTeam, on => { d.CrisisTeam = on; Rebuild(); }, 540, 24);
            ct.interactable = d.MktLevel >= 2;
            var fy = SliderRow(left, Loc.T("Award-Kampagne (Okt./Nov.)", "Award campaign (Oct/Nov)"), 0, 20, (float)(d.FycBudget / Math.Max(1, 50000 * Econ.Cpi())), true, v => v <= 0 ? Loc.T("keine", "none") : G.MoneyShort(v * 50000 * Econ.Cpi()) + Loc.T(" je Monat", " per month"), v => d.FycBudget = v * 50000 * Econ.Cpi(), 200, 220);
            UiKit.Label(left, Tbl.Gray(d.MktLevel >= 2 ? Loc.T("„For your consideration“: Anzeigen und Events für Jury und Presse verbessern die Chancen deiner Spiele bei den Awards im Dezember.", "\"For your consideration\": ads and events for jury and press improve your games' chances at the December awards.") : Loc.T("Award-Kampagnen gibt es ab Stufe 2.", "Award campaigns from level 2.")), 11);

            UiKit.Header(right, Loc.T("Wirkung", "Effect"), "iconMarketAnalyse");
            UiKit.KV(right, Loc.T("Markenstärke", "Brand strength"), d.Brand.ToString("0") + " / 100", 260);
            UiKit.KV(right, Loc.T("Nachfrage eigener Spiele", "Own game demand"), "+" + G.Pct(Departments.DemandBoost(), 1), 260);
            UiKit.KV(right, Loc.T("Rabatt bei Werbeagenturen", "Ad agency discount"), G.Pct(Departments.AgencyDiscount(), 0), 260);
            UiKit.KV(right, Loc.T("Mehr Hype bei Ankündigungen", "More hype on announcements"), "+" + G.Pct(Departments.AnnounceBoost(), 0), 260);
            UiKit.KV(right, Loc.T("Günstigere Streamer-Deals", "Cheaper streamer deals"), G.Pct(Departments.StreamerDiscount(), 0), 260);
            UiKit.KV(right, Loc.T("Rufschäden abgefangen", "Reputation damage absorbed"), G.Pct(Departments.ReputationDamping(), 0), 260);
            UiKit.KV(right, Loc.T("Vertrauen der Kunden", "Customer trust"), State.S.Rep.Trust.ToString("0"), 260);
            UiKit.Separator(right);
            UiKit.KV(right, Loc.T("Kosten dieses Jahr / Vorjahr", "Cost this year / last year"), G.MoneyShort(d.MktCostYear) + " / " + G.MoneyShort(d.MktCostLastYear), 260);
            UiKit.KV(right, Loc.T("Laufend im Monat", "Running per month"), G.MoneyShort(Departments.MktMonthly(d.MktLevel) + d.BrandBudget + (d.CrisisTeam && d.MktLevel >= 2 ? Departments.CrisisMonthly() : 0)), 260);
            if (d.BrandHist.Count > 1) UiKit.LineChart(right, d.BrandHist, 460, 140, UiKit.Blue, Loc.T("Markenstärke je Monat", "Brand strength per month"));
            UiKit.Para(right, Tbl.Gray(Loc.T("Personal, Markenbudget und Kampagnen stehen in der Bilanz unter Marketing & Support und sind Betriebsausgaben.", "Staff, brand budget and campaigns appear under marketing & support and are operating expenses.")), 11);
        }

        void LegalTab(RectTransform body)
        {
            var d = D;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Rechtsabteilung", "Legal department"), "iconLizenzBuch");
            UiKit.Para(left, Tbl.Gray(Loc.T("Eigene Juristen übernehmen einen Teil der Arbeit externer Kanzleien, prüfen Spielnamen vor dem Release, verhandeln bessere Verträge und Vergleiche und verbessern deine Chancen vor Gericht. Juristen sind teuer – lohnend vor allem für große Firmen mit vielen Verträgen.",
                                            "Own lawyers take over part of the external law firms' work, check game names before release, negotiate better contracts and settlements and improve your chances in court. Lawyers are expensive – worthwhile mostly for big companies with many contracts.")), 12);
            LevelTable(left, d.LegalLevel, Departments.LegalName, Departments.LegalHeads, Departments.LegalMonthly,
                l => Loc.T($"Anwaltskosten −{l * 12} %, Erfolgschance +{l * 3} Punkte, Vergleiche −{l * 4} %, weniger Klagen −{l * 10} %, Vertragsstrafen −{l * 5} %", $"Legal fees −{l * 12}%, win chance +{l * 3} points, settlements −{l * 4}%, fewer suits −{l * 10}%, penalties −{l * 5}%"),
                Departments.SetLaw);

            UiKit.Header(right, Loc.T("Wirkung", "Effect"), "iconMarketAnalyse");
            UiKit.KV(right, Loc.T("Externe Anwaltskosten", "External legal fees"), G.Pct(Departments.LegalFeeFactor(), 0), 280);
            UiKit.KV(right, Loc.T("Erfolgschance vor Gericht", "Win chance in court"), "+" + (Departments.WinBonus() * 100).ToString("0") + Loc.T(" Punkte", " points"), 280);
            UiKit.KV(right, Loc.T("Vergleichssummen", "Settlement amounts"), G.Pct(Departments.SettleFactor(), 0), 280);
            UiKit.KV(right, Loc.T("Klon- und Markenklagen gegen dich", "Clone and trademark suits against you"), G.Pct(Departments.ClaimChanceFactor(), 0), 280);
            UiKit.KV(right, Loc.T("Store-Garantien", "Store guarantees"), "+" + G.Pct(Departments.ContractBonus(), 0), 280);
            UiKit.KV(right, Loc.T("Vertragsstrafen und Ausfallgebühren", "Penalties and default fees"), G.Pct(Departments.PenaltyFactor(), 0), 280);
            UiKit.Separator(right);
            UiKit.KV(right, Loc.T("Laufende Verfahren", "Open cases"), Legal.Open.Count().ToString(), 280);
            UiKit.KV(right, Loc.T("Kosten dieses Jahr / Vorjahr", "Cost this year / last year"), G.MoneyShort(d.LegalCostYear) + " / " + G.MoneyShort(d.LegalCostLastYear), 280);
            UiKit.KV(right, Loc.T("Ersparnis dieses Jahr / gesamt", "Savings this year / total"), Tbl.Green(G.MoneyShort(d.SavedYear)) + " / " + G.MoneyShort(d.SavedTotal), 280, 14, Loc.T("Eingesparte Anwaltskosten und Vergleichssummen.", "Saved legal fees and settlement amounts."));
            UiKit.Para(right, Tbl.Gray(Loc.T("Gehälter der Rechtsabteilung stehen in der Bilanz bei den Anwaltskosten und sind Betriebsausgaben.", "Legal department salaries appear under legal costs and are operating expenses.")), 11);
            UiKit.Button(right, Loc.T("Zu den Rechtsstreitigkeiten", "Go to lawsuits"), () => { Close(); Windows.Legal.Open(); }, 240, 28);
        }
    }
}
