using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>Medien & Fans (seit 1.7): Verfilmungen, Reviews & Early Access, KI-Werkzeuge, eigene Fan-Convention.</summary>
    public class MediaWindow : ModWindow
    {
        protected override string Title => Loc.T("Medien & Fans", "Media & fans");
        protected override string IconName => "iconFanEvent_Messe";
        protected override Vector2 Size => new Vector2(1180, 790);
        static MediaState M => State.S?.X?.Media;

        int _ip = -1, _format = 0, _partner = 0, _control = 1, _co = 0;
        int _eaGame = -1, _eaComm = 1;
        float _eaPrice = 70;
        int _conCity = 0, _conSize = 1, _conMonths = 6;
        float _conTicket = 100;
        bool _conVirtual = true, _conPanels = true, _conConcert, _conEsport, _conCosplay = true;
        string _conName = "";
        readonly HashSet<int> _conAnnounce = new HashSet<int>();
        static readonly double[] CoOpts = { 0, 0.1, 0.25, 0.5 };

        protected override void Build(RectTransform body)
        {
            if (M == null) { UiKit.Label(body, Loc.T("Noch keine Daten.", "No data yet."), 14); return; }
            TabBar(body, new[] { Loc.T("Verfilmungen", "Adaptations"), Loc.T("Reviews & Early Access", "Reviews & early access"), Loc.T("KI-Werkzeuge", "AI tools"), Loc.T("Fan-Convention", "Fan convention") });
            switch (Tab)
            {
                case 0: AdaptTab(body); break;
                case 1: ReviewTab(body); break;
                case 2: AiTab(body); break;
                default: ConTab(body); break;
            }
        }

        static bool Off(RectTransform body, bool enabled, string feature)
        {
            if (enabled) return false;
            UiKit.Label(body, Tbl.Red(Loc.T($"In diesem Spielstand ausgeschaltet (Feature „{feature}“).", $"Switched off in this save (feature \"{feature}\").")), 14);
            return true;
        }

        // ================================================================== Verfilmungen
        void AdaptTab(RectTransform body)
        {
            if (Off(body, Cfg.Adaptations.Value, Feat.Name("Verfilmungen"))) return;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Marke vorschlagen", "Pitch a brand"), "iconIP");
            if (!Adaptations.On) { UiKit.Para(left, Tbl.Gray(Loc.T("Verfilmungen von Spielmarken gibt es ab den 1980ern.", "Game brand adaptations start in the 1980s.")), 12); }
            else
            {
                var ips = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).ToList();
                if (ips.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Du hast noch keine eigene Marke mit veröffentlichtem Spiel.", "You don't own a brand with a released game yet.")), 12);
                else
                {
                    if (!ips.Any(x => x.myID == _ip)) _ip = ips[0].myID;
                    var ip = G.Game(_ip);
                    DropRow(left, Loc.T("Marke", "Brand"), ips.Select(x => $"{x.GetIpName()} ({Adaptations.IpScore(x):0})").ToList(), ips.FindIndex(x => x.myID == _ip), v => { _ip = ips[v].myID; Rebuild(); }, 150, 340);
                    var formats = Enumerable.Range(0, 4).Where(f => G.Year >= Adaptations.FormatFrom[f] && Adaptations.PartnersFor(f).Any()).ToList();
                    if (formats.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Gerade gibt es keinen passenden Partner.", "No suitable partner right now.")), 12);
                    else
                    {
                        if (!formats.Contains(_format)) _format = formats[0];
                        DropRow(left, Loc.T("Format", "Format"), formats.Select(Adaptations.FormatName).ToList(), formats.IndexOf(_format), v => { _format = formats[v]; _partner = 0; Rebuild(); }, 150, 340);
                        var parts = Adaptations.PartnersFor(_format).ToList();
                        _partner = G.Clamp(_partner, 0, parts.Count - 1);
                        DropRow(left, Loc.T("Partner", "Partner"), parts.Select(p => p.Name).ToList(), _partner, v => { _partner = v; Rebuild(); }, 150, 340);
                        DropRow(left, Loc.T("Deine Rolle", "Your role"), Enumerable.Range(0, 4).Select(Adaptations.ControlName).ToList(), _control, v => { _control = v; Rebuild(); }, 150, 340);
                        DropRow(left, Loc.T("Mitfinanzierung", "Co-financing"), CoOpts.Select(c => c == 0 ? Loc.T("keine", "none") : G.Pct(c, 0)).ToList(), _co, v => { _co = v; Rebuild(); }, 150, 340);
                        var p = parts[_partner];
                        double sc = Adaptations.IpScore(ip);
                        double fee = Adaptations.FeeFor(_format, sc, _control), back = Adaptations.BackendFor(_format, _control), bud = Adaptations.BudgetFor(_format, sc, p);
                        UiKit.KV(left, Loc.T("Lizenzgebühr (geschätzt)", "Licence fee (estimate)"), G.MoneyShort(fee), 250);
                        UiKit.KV(left, Loc.T("Beteiligung", "Backend"), back > 0 ? G.Pct(back, 0) + Loc.T(" vom Einspielergebnis", " of the gross") : Loc.T("Bonus je erfolgreicher Staffel", "bonus per successful season"), 250);
                        UiKit.KV(left, Loc.T("Budget der Produktion", "Production budget"), G.MoneyShort(bud), 250);
                        if (CoOpts[_co] > 0) UiKit.KV(left, Loc.T("Dein Anteil am Budget", "Your share of the budget"), G.MoneyShort(bud * CoOpts[_co]) + Loc.T(" (halb bei Vertrag, halb zur Halbzeit)", " (half at signing, half at midpoint)"), 250);
                        UiKit.KV(left, Loc.T("Chance auf Zusage", "Chance of a yes"), G.Pct(Adaptations.AcceptChance(ip, p, _format, _control), 0), 250);
                        UiKit.Button(left, Loc.T("Vorschlagen", "Pitch"), () => Result(Adaptations.Pitch(ip, p, _format, _control, CoOpts[_co]), Loc.T($"Vorschlag an {p.Name} verschickt – Antwort in etwa sechs Wochen.", $"Pitch sent to {p.Name} – answer in about six weeks.")), 200);
                    }
                }
            }
            UiKit.Separator(left);
            UiKit.KV(left, Loc.T("Einnahmen dieses Jahr / gesamt", "Income this year / total"), G.MoneyShort(M.AdaptIncomeYear) + " / " + G.MoneyShort(M.AdaptIncomeTotal), 250);
            UiKit.KV(left, Loc.T("Mitfinanzierung gesamt", "Co-financing total"), G.MoneyShort(M.AdaptCostTotal), 250);
            UiKit.Para(left, Tbl.Gray(Loc.T("Mehr Mitsprache senkt die Gebühr und die Chance auf eine Zusage, verbessert aber die Qualität. Vor 2016 sind Spieleverfilmungen meist schwach, ab 2019 gelingen sie öfter. Ein Hit bringt IP-Punkte, Verkäufe, Katalog-Schub, Hype und Fans – ein Flop schadet der Marke. Starke Marken bekommen auch Angebote von selbst.", "More say lowers the fee and the chance of a yes but improves quality. Before 2016 game adaptations are mostly weak, from 2019 they succeed more often. A hit brings IP points, sales, a catalogue boost, hype and fans – a flop hurts the brand. Strong brands also get offers on their own.")), 11);

            UiKit.Header(right, Loc.T("Projekte", "Projects"), "iconMoCap1");
            Tbl.Head(right, Loc.T("Titel", "Title"), 210, Loc.T("Partner", "Partner"), 140, Loc.T("Format", "Format"), 120, Loc.T("Status", "Status"), 130, Loc.T("Kritik", "Reviews"), 55, Loc.T("Einnahmen", "Income"), 80);
            foreach (var a in M.Adaptations.AsEnumerable().Reverse().Take(40))
            {
                var r = Tbl.Row(right, a.Status == 1);
                Tbl.Cell(r, a.Title + (a.Season > 1 ? Loc.T($" (St. {a.Season})", $" (S{a.Season})") : ""), 210);
                Tbl.Cell(r, a.Partner, 140);
                Tbl.Cell(r, Adaptations.FormatName(a.Format), 120);
                string st = a.Status == 0 ? Loc.T("Antwort offen", "awaiting answer") : a.Status == 1 ? Loc.T("Start ", "out ") + G.MonthYear(a.ReleaseWeek) : a.Status == 2 ? Loc.T("erschienen", "released") : Loc.T("abgelehnt", "declined");
                Tbl.Cell(r, st, 130);
                Tbl.Cell(r, a.Quality >= 0 && a.Status == 2 ? a.Quality.ToString("0") + " %" : "–", 55, true);
                Tbl.Cell(r, G.MoneyShort(a.Income), 80, true);
            }
            if (M.Adaptations.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Noch keine Projekte.", "No projects yet.")), 12);
            var last = M.Adaptations.LastOrDefault(a => a.Log.Count > 0);
            if (last != null) { UiKit.Separator(right); UiKit.Label(right, "<b>" + last.Title + "</b>", 12); foreach (var l in last.Log.AsEnumerable().Reverse().Take(6)) UiKit.Para(right, l, 11); }
        }

        // ================================================================== Reviews & Early Access
        void ReviewTab(RectTransform body)
        {
            if (Off(body, Cfg.ReviewsEA.Value, Feat.Name("ReviewsUndEarlyAccess"))) return;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Review-Embargo", "Review embargo"), "iconPress");
            DropRow(left, Loc.T("Standard", "Default"), Enumerable.Range(0, 3).Select(Reviews.EmbargoName).ToList(), M.DefaultEmbargo, v => { M.DefaultEmbargo = v; Rebuild(); }, 110, 400);
            var dev = Fairs.MyDevGames().Where(g => !g.auftragsspiel && !g.pubAngebot).ToList();
            foreach (var g in dev.Take(8))
            {
                var row = UiKit.HBox(left, 30, 8);
                UiKit.Label(row, g.GetNameSimple(), 12, 170);
                var gg = g;
                UiKit.Dropdown(row, Enumerable.Range(0, 3).Select(Reviews.EmbargoName).ToList(), Reviews.EmbargoOf(g), v => { Reviews.SetEmbargo(gg, v); Rebuild(); }, 340);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Früh lohnt sich bei starken Spielen (mehr Vorbestellungen), schadet aber schwachen. Ohne Testmuster kaufen bei schwachen Spielen anfangs mehr Leute – die Presse merkt sich das.", "Early pays off for strong games (more pre-orders) but hurts weak ones. Without review copies more people buy a weak game at first – the press remembers.")), 11);

            UiKit.Separator(left);
            UiKit.Header(left, "Early Access", "iconGameUpdate");
            var cand = dev.Where(g => !M.EA.ContainsKey(g.myID)).ToList();
            if (cand.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Kein eigenes Spiel in Entwicklung ohne Early Access.", "No own game in development without early access.")), 12);
            else
            {
                if (!cand.Any(x => x.myID == _eaGame)) _eaGame = cand[0].myID;
                var g = G.Game(_eaGame);
                DropRow(left, Loc.T("Spiel", "Game"), cand.Select(x => $"{x.GetNameSimple()} ({x.GetProzentGesamt():0} %)").ToList(), cand.FindIndex(x => x.myID == _eaGame), v => { _eaGame = cand[v].myID; Rebuild(); }, 150, 340);
                SliderRow(left, Loc.T("Preis", "Price"), 30, 100, _eaPrice, true, v => $"{v:0} % = {G.Money0(Reviews.EaBasePrice(g) * v / 100.0)}", v => _eaPrice = v, 150, 220);
                DropRow(left, Loc.T("Community-Team", "Community team"), new[] { Loc.T("keins", "none"), Loc.T("klein (2 Leute)", "small (2 people)"), Loc.T("groß (4 Leute)", "large (4 people)") }, _eaComm, v => { _eaComm = v; Rebuild(); }, 150, 340);
                if (_eaComm > 0) UiKit.KV(left, Loc.T("Kosten je Woche", "Cost per week"), G.MoneyShort(Reviews.CommunityWeekly(_eaComm)), 250);
                string why = Reviews.CanStartEa(g);
                if (why != null) UiKit.Para(left, Tbl.Red(why), 12);
                var b = UiKit.Button(left, Loc.T("Early Access starten", "Start early access"), () => Result(Reviews.StartEa(g, _eaPrice / 100.0, _eaComm), Loc.T("Early Access läuft.", "Early access is live.")), 220);
                UiKit.SetInteractable(b, why == null);
            }
            foreach (var ea in M.EA.Values.Where(e => !e.Done))
            {
                var e = ea;
                UiKit.Label(left, $"<b>{ea.Name}</b> · " + Loc.T($"seit {(G.Now - ea.StartWeek) / 4} Monaten, {G.Num(ea.Units)} Käufer, {G.MoneyShort(ea.Revenue)}, Stimmung {ea.Mood:0}", $"for {(G.Now - ea.StartWeek) / 4} months, {G.Num(ea.Units)} buyers, {G.MoneyShort(ea.Revenue)}, mood {ea.Mood:0}"), 12);
                var row = UiKit.HBox(left, 30, 8);
                UiKit.Dropdown(row, new[] { Loc.T("kein Community-Team", "no community team"), Loc.T("kleines Team", "small team"), Loc.T("großes Team", "large team") }, ea.Community, v => { Reviews.SetEa(e, e.PricePct, v); Rebuild(); }, 200);
                UiKit.Button(row, Loc.T("Verkauf stoppen", "Stop sales"), () => { Reviews.StopEa(e); Rebuild(); }, 150);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Ab 35 % Fortschritt, nur selbst veröffentlichte PC-Spiele. Ab 2009 über die eigene Website, ab 2013 über Steam mit voller Reichweite. Käufer liefern Feedback (Qualität, weniger Bugs); wer zu lange im Early Access bleibt, verärgert die Spieler. Zum Release fehlen ein Teil der Käufer, die Stimmung fließt in die Spielerwertung.", "From 35% progress, self-published PC games only. From 2009 via your own website, from 2013 via Steam with full reach. Buyers give feedback (quality, fewer bugs); staying too long annoys players. At release part of the buyers are gone, the mood feeds into the player score.")), 11);

            UiKit.Header(right, Loc.T("Spielerwertungen", "Player scores"), "iconUserReviews");
            if (!Reviews.UserScoresExist) UiKit.Para(right, Tbl.Gray(Loc.T("Nutzerwertungen gibt es ab 2001, Steam-Reviews ab Ende 2013.", "User scores exist from 2001, Steam reviews from late 2013.")), 12);
            Tbl.Head(right, Loc.T("Spiel", "Game"), 180, Loc.T("Presse", "Press"), 50, Loc.T("Spieler", "Players"), 160, Loc.T("Stimmen", "Votes"), 70, Loc.T("Erstattet", "Refunded"), 75);
            foreach (var r in M.Reviews.Values.OrderByDescending(x => x.ReleaseWeek).Take(30))
            {
                var g = G.Game(r.GameId); if (!g) continue;
                double sh = Reviews.Shown(r);
                var row = Tbl.Row(right, r.BombUntil >= G.Now);
                Tbl.Cell(row, g.GetNameSimple(), 180);
                Tbl.Cell(row, g.reviewTotal + " %", 50, true);
                string lab = sh < 0 ? "–" : $"{sh:0} % {Reviews.Label(sh, r.Votes)}";
                if (r.BombUntil >= G.Now) lab = Tbl.Red(lab);
                Tbl.Cell(row, lab, 160);
                Tbl.Cell(row, G.Num(r.Votes), 70, true);
                Tbl.Cell(row, G.MoneyShort(r.Refunds), 75, true);
                if (!string.IsNullOrEmpty(r.Notes)) UiKit.Para(right, Tbl.Gray("   " + r.Notes), 10);
            }
            UiKit.KV(right, Loc.T("Rückerstattungen dieses Jahr / gesamt", "Refunds this year / total"), G.MoneyShort(M.RefundsYear) + " / " + G.MoneyShort(M.RefundsTotal), 250);
            UiKit.KV(right, Loc.T("Early-Access-Umsatz gesamt", "Early access revenue total"), G.MoneyShort(M.EaRevenueTotal), 250);
            UiKit.Para(right, Tbl.Gray(Loc.T("Spieler werten anders als die Presse: Bugs, Vollpreis bei schwachen Spielen, Mikrotransaktionen, Store-Exklusivität und KI drücken die Wertung, gute Early-Access-Stimmung und Vertrauen heben sie. Ab Ende 2013 wirkt die Spielerwertung stark auf die Verkäufe. Review-Bombing filtert Steam ab 2019 zum Teil heraus. Rückerstattungen gibt es ab Mitte 2015 in den ersten Wochen.", "Players rate differently from the press: bugs, full price for weak games, microtransactions, store exclusivity and AI lower the score, a good early-access mood and trust raise it. From late 2013 the player score strongly affects sales. Steam partly filters review bombs from 2019. Refunds exist from mid-2015 in the first weeks.")), 11);
        }

        // ================================================================== KI
        void AiTab(RectTransform body)
        {
            if (Off(body, Cfg.AiTools.Value, Feat.Name("KIWerkzeuge"))) return;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 600, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("KI in der Entwicklung", "AI in development"), "iconDevelopment");
            if (AiTools.MaxLevel == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Brauchbare KI-Werkzeuge gibt es ab 2021 (Assistenz), generative ab 2023, KI-first ab 2025.", "Usable AI tools arrive in 2021 (assistance), generative in 2023, AI-first in 2025.")), 12);
            var levels = Enumerable.Range(0, AiTools.MaxLevel + 1).ToList();
            DropRow(left, Loc.T("Stufe", "Level"), levels.Select(AiTools.LevelName).ToList(), G.Clamp(M.AiLevel, 0, AiTools.MaxLevel), v => Result(AiTools.SetLevel(v)), 110, 460);
            UiKit.Toggle(left, Loc.T("KI-Einsatz offenlegen (Steam verlangt das ab 2024)", "Disclose AI use (Steam requires it from 2024)"), M.AiDisclose, on => { M.AiDisclose = on; Rebuild(); }, 520);
            int l = AiTools.Level;
            UiKit.KV(left, Loc.T("Schnellere Entwicklung", "Faster development"), "+" + G.Pct(AiTools.Speed(l), 0), 280);
            UiKit.KV(left, Loc.T("Lizenz je Kopf und Monat", "Licence per head per month"), G.Money0(AiTools.LicensePerHead(l)), 280);
            UiKit.KV(left, Loc.T("Lizenzkosten je Monat", "Licence costs per month"), G.MoneyShort(l > 0 ? AiTools.MonthlyCost(l) : 0), 280);
            UiKit.KV(left, Loc.T("Abzug in der Spielerwertung (offengelegt)", "Player score penalty (disclosed)"), "−" + AiTools.Backlash(G.YearF, l).ToString("0.0"), 280);
            UiKit.KV(left, Loc.T("Risiko, dass verschwiegene KI auffliegt", "Risk that hidden AI is discovered"), G.Pct(AiTools.DiscoverChance(l), 0) + Loc.T(" je Spiel", " per game"), 280);
            UiKit.KV(left, Loc.T("Durch KI gesparte Arbeit", "Work saved by AI"), G.Num(M.AiWorkTotal) + Loc.T(" Punkte", " points"), 280);
            UiKit.KV(left, Loc.T("Kosten dieses Jahr / gesamt", "Cost this year / total"), G.MoneyShort(M.AiCostYear) + " / " + G.MoneyShort(M.AiCostTotal), 280);
            UiKit.KV(left, Loc.T("Motivation im Schnitt", "Average motivation"), Staff.AvgMotivation().ToString("0"), 280);

            UiKit.Header(right, Loc.T("So wirkt KI", "How AI works"), "iconInfo");
            UiKit.Para(right, Loc.T("KI beschleunigt die Arbeit deines Teams an allen eigenen Spielen in Entwicklung und findet einen Teil der Bugs. Die Werkzeuge werden ab 2025 jedes Jahr besser.", "AI speeds up your team's work on all your own games in development and finds some bugs. The tools get better every year from 2025."), 12);
            UiKit.Para(right, Loc.T("Spieler reagieren anfangs ablehnend: Offengelegte KI kostet Punkte in der Spielerwertung, bis etwa 2038 verschwindet der Effekt. Verschwiegene KI kostet nichts – bis sie auffliegt. Dann folgen Skandal, Review-Bombing und Vertrauensverlust.", "Players are hostile at first: disclosed AI costs points in the player score, the effect fades by about 2038. Hidden AI costs nothing – until it is discovered. Then come scandal, review bombing and lost trust."), 12);
            UiKit.Para(right, Loc.T("Grafiker und Sounddesigner fürchten um ihre Jobs: Jede höhere Stufe kostet Motivation und Vertrauen, KI-first drückt die Stimmung jeden Monat. Zwischen Mitte 2024 und Mitte 2025 streiken die Synchronsprecher.", "Artists and sound designers fear for their jobs: every higher level costs motivation and trust, AI-first lowers morale every month. Between mid-2024 and mid-2025 voice actors go on strike."), 12);
            UiKit.Para(right, Tbl.Gray(Loc.T("Lizenzkosten stehen unter Entwicklung in der Bilanz.", "Licence costs appear under development in the balance sheet.")), 11);
        }

        // ================================================================== Convention
        void ConTab(RectTransform body)
        {
            if (Off(body, Cfg.Conventions.Value, Feat.Name("FanConvention"))) return;
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 560, 0);
            var right = UiKit.ScrollCol(cols);
            if (!Conventions.On) { UiKit.Para(left, Tbl.Gray(Loc.T("Eigene Fan-Conventions gibt es ab 1996 (QuakeCon). Bis dahin treffen sich Fans auf Messen.", "Own fan conventions start in 1996 (QuakeCon). Until then fans meet at trade fairs.")), 12); return; }
            var plan = Conventions.Planned;
            var dev = Fairs.MyDevGames().ToList();
            if (plan != null)
            {
                UiKit.Header(left, plan.Name, "iconFanEvent_Messe");
                UiKit.KV(left, Loc.T("Ort und Termin", "Place and date"), plan.City + " · " + G.MonthYear(plan.Week), 220);
                UiKit.KV(left, Loc.T("Halle", "Venue"), Conventions.SizeName(plan.Size), 220);
                UiKit.KV(left, Loc.T("Ticket", "Ticket"), G.Money0(plan.TicketPrice) + (plan.Virtual ? Loc.T($" · virtuell {G.Money0(plan.TicketPrice * 0.2)}", $" · virtual {G.Money0(plan.TicketPrice * 0.2)}") : ""), 220);
                var prog = new List<string>();
                if (plan.Panels) prog.Add(Loc.T("Panels", "panels")); if (plan.Concert) prog.Add(Loc.T("Konzert", "concert")); if (plan.Esport) prog.Add(Loc.T("E-Sport-Finale", "esports final")); if (plan.Cosplay) prog.Add("Cosplay");
                UiKit.KV(left, Loc.T("Programm", "Programme"), prog.Count > 0 ? string.Join(", ", prog) : "–", 220);
                Conventions.Forecast(plan, out double att, out double inc, out double cost);
                UiKit.KV(left, Loc.T("Erwartete Besucher", "Expected visitors"), G.Num(att) + " / " + G.Num(plan.Capacity), 220);
                UiKit.KV(left, Loc.T("Erwartetes Ergebnis", "Expected result"), G.MoneyShort(inc - cost), 220);
                UiKit.Label(left, Loc.T("Ankündigungen auf der Bühne (max. 4):", "Stage announcements (max 4):"), 13);
                foreach (var g in dev)
                {
                    var gg = g;
                    UiKit.Toggle(left, g.GetNameSimple() + (Fairs.IsAnnounced(g) ? Loc.T(" (schon angekündigt, mehr Hype)", " (already announced, more hype)") : ""), plan.Announce.Contains(g.myID), on => { Conventions.ToggleAnnounce(plan, gg.myID); Rebuild(); }, 520);
                }
                UiKit.Button(left, Loc.T("Absagen (Anzahlung verloren)", "Cancel (deposit lost)"), () => { Conventions.Cancel(plan); Rebuild(); }, 260);
            }
            else
            {
                UiKit.Header(left, Loc.T("Convention planen", "Plan a convention"), "iconFanEvent_Messe");
                var nr = UiKit.HBox(left, 30, 8);
                UiKit.Label(nr, Loc.T("Name", "Name"), 14, 150);
                if (string.IsNullOrEmpty(_conName)) _conName = Conventions.DefaultName();
                UiKit.Input(nr, _conName, v => _conName = v, 340);
                DropRow(left, Loc.T("Stadt", "City"), Conventions.Cities.Select(c => c.Name + " (" + c.Country + ")").ToList(), _conCity, v => { _conCity = v; Rebuild(); }, 150, 340);
                DropRow(left, Loc.T("Halle", "Venue"), Enumerable.Range(0, 4).Select(Conventions.SizeName).ToList(), _conSize, v => { _conSize = v; Rebuild(); }, 150, 340);
                SliderRow(left, Loc.T("Termin in Monaten", "Months ahead"), 4, 18, _conMonths, true, v => $"{v:0} → {G.MonthYear(G.Now + (int)v * 4)}", v => _conMonths = (int)v, 150, 220);
                SliderRow(left, Loc.T("Ticketpreis", "Ticket price"), 20, 300, _conTicket, true, v => $"{v:0} % = {G.Money0(Conventions.DefaultTicket() * v / 100.0)}", v => _conTicket = v, 150, 220);
                UiKit.Toggle(left, Loc.T("Panels und Entwicklerrunden", "Panels and developer talks"), _conPanels, on => { _conPanels = on; Rebuild(); }, 520);
                UiKit.Toggle(left, Loc.T("Konzert zum Abschluss", "Closing concert"), _conConcert, on => { _conConcert = on; Rebuild(); }, 520);
                UiKit.Toggle(left, Loc.T("E-Sport-Finale auf der Hauptbühne", "Esports final on the main stage"), _conEsport, on => { _conEsport = on; Rebuild(); }, 520);
                UiKit.Toggle(left, Loc.T("Cosplay-Wettbewerb", "Cosplay contest"), _conCosplay, on => { _conCosplay = on; Rebuild(); }, 520);
                if (Conventions.VirtualPossible) UiKit.Toggle(left, Loc.T("Virtuelle Tickets (Livestream mit Extras)", "Virtual tickets (livestream with extras)"), _conVirtual, on => { _conVirtual = on; Rebuild(); }, 520);
                if (dev.Count > 0) UiKit.Label(left, Loc.T("Ankündigungen auf der Bühne (max. 4):", "Stage announcements (max 4):"), 13);
                foreach (var g in dev)
                {
                    var gg = g;
                    UiKit.Toggle(left, g.GetNameSimple(), _conAnnounce.Contains(g.myID), on => { if (on && _conAnnounce.Count < 4) _conAnnounce.Add(gg.myID); else _conAnnounce.Remove(gg.myID); Rebuild(); }, 520);
                }
                var tmp = new Convention
                {
                    Size = _conSize, City = Conventions.Cities[_conCity].Name, TicketPrice = Math.Round(Conventions.DefaultTicket() * _conTicket / 100.0), Capacity = Conventions.Capacity[_conSize],
                    Virtual = _conVirtual && Conventions.VirtualPossible, Panels = _conPanels, Concert = _conConcert, Esport = _conEsport, Cosplay = _conCosplay,
                };
                tmp.Announce.AddRange(_conAnnounce.Where(id => dev.Any(g => g.myID == id)));
                Conventions.Forecast(tmp, out double att, out double inc, out double cost);
                UiKit.KV(left, Loc.T("Kosten (Anzahlung)", "Cost (deposit)"), G.MoneyShort(cost) + " (" + G.MoneyShort(Conventions.VenueCost(_conSize, _conCity) * 0.3) + ")", 220);
                UiKit.KV(left, Loc.T("Erwartete Besucher", "Expected visitors"), G.Num(att) + " / " + G.Num(tmp.Capacity), 220);
                UiKit.KV(left, Loc.T("Erwartete Einnahmen", "Expected income"), G.MoneyShort(inc), 220);
                double res = inc - cost;
                UiKit.KV(left, Loc.T("Erwartetes Ergebnis", "Expected result"), res >= 0 ? Tbl.Green(G.MoneyShort(res)) : Tbl.Red(G.MoneyShort(res)), 220);
                UiKit.Button(left, Loc.T("Convention planen", "Plan convention"), () =>
                {
                    string err = Conventions.Plan(_conCity, _conSize, _conMonths, tmp.TicketPrice, _conVirtual, _conPanels, _conConcert, _conEsport, _conCosplay, tmp.Announce, _conName);
                    if (err == null) _conAnnounce.Clear();
                    Result(err, Loc.T("Convention geplant.", "Convention planned."));
                }, 220);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Besucher kommen wegen deiner Fans, starker Marken, Vertrauen, Markenstärke und des Programms. Ein volles Haus mit fairen Preisen sorgt für Stimmung – das bringt Fans, Hype, Markenstärke und motivierte Mitarbeiter. Eine Convention je Jahr.", "Visitors come for your fans, strong brands, trust, brand strength and the programme. A full house with fair prices creates atmosphere – that brings fans, hype, brand strength and motivated staff. One convention per year.")), 11);

            UiKit.Header(right, Loc.T("Bisherige Conventions", "Past conventions"), "iconArchiv");
            var done = M.Conventions.Where(c => c.Status != 0).Reverse().Take(20).ToList();
            if (done.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Noch keine.", "None yet.")), 12);
            foreach (var c in done)
            {
                UiKit.Label(right, $"<b>{c.Name}</b> · {c.City}" + (c.Status == 2 ? Tbl.Red(Loc.T(" · abgesagt", " · cancelled")) : ""), 13);
                if (c.Status == 1) UiKit.Para(right, c.Report, 11);
            }
        }
    }
}
