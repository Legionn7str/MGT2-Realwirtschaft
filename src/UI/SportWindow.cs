using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Sportlizenzen (seit 1.15): Lizenzmarkt, Ausschreibungen und Gebote, eigene Lizenzen, Sportarten.</summary>
    public class SportWindow : ModWindow
    {
        protected override string Title => Loc.T("Sportlizenzen", "Sports licenses");
        protected override string IconName => "iconLizenzBuch";
        protected override Vector2 Size => new Vector2(1280, 840);

        string _sel;
        // Gebotsformular
        bool _excl;
        int _model;
        float _fee = -1, _roy = 0.08f, _mg = -1;
        string _formFor;
        int _joinModel;
        float _joinRoy = 0.1f;

        public void ShowLeague(string key) { _sel = key; SetTab(1); Open(); }

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Lizenzmarkt", "License market"), Loc.T("Ausschreibung & Angebot", "Tender & offer"), Loc.T("Meine Lizenzen", "My licenses"), Loc.T("Sportarten", "Sports") });
            if (!State.Active || !SportLicenses.On) { UiKit.NoEntry(body, Loc.T("Die Sportlizenzen sind für diesen Spielstand ausgeschaltet (Features).", "Sports licenses are switched off for this save (features).")); return; }
            switch (Tab)
            {
                case 0: Market(body); break;
                case 1: Detail(body); break;
                case 2: Mine(body); break;
                default: Sports(body); break;
            }
        }

        static IEnumerable<RealLeague> Active() => RealLeagues.All.Where(l => l.ActiveIn(G.Year) && SportLicenses.StateOf(l) != null);

        static string Holders(RealLeague l)
        {
            var c = SportLicenses.Current(l).ToList();
            if (c.Count == 0) return Tbl.Gray(Loc.T("frei", "free"));
            return string.Join(", ", c.Select(h => h.Mine ? Tbl.Green("<b>" + Loc.T("Du", "You") + "</b>") : h.Name)) + (c.Any(h => h.Excl) ? Tbl.Red(Loc.T(" (exklusiv)", " (exclusive)")) : "");
        }

        static string Status(RealLeague l)
        {
            var ls = SportLicenses.StateOf(l);
            if (ls?.Tender != null && !ls.Tender.Resolved) return "<color=#A46000>" + Loc.T($"Ausschreibung bis {G.MonthYear(ls.Tender.CloseWeek)}", $"Tender until {G.MonthYear(ls.Tender.CloseWeek)}") + "</color>";
            if (ls?.Tender != null && ls.Tender.Resolved)
                return ls.Tender.Next.Any(h => h.Mine) ? Tbl.Green(Loc.T($"ab {ls.PeriodEnd + 1} deine", $"yours from {ls.PeriodEnd + 1}")) : Tbl.Gray(Loc.T($"vergeben ab {ls.PeriodEnd + 1}", $"awarded from {ls.PeriodEnd + 1}"));
            if (SportLicenses.CanJoin(l, out _)) return Tbl.Green(Loc.T("Einstieg möglich", "can join"));
            return Tbl.Gray(Loc.T($"nächste Ausschreibung {(ls != null ? ls.PeriodEnd : G.Year)}", $"next tender {(ls != null ? ls.PeriodEnd : G.Year)}"));
        }

        void Market(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Ligen, Verbände und Turniere vergeben ihre Rechte für Perioden von zwei bis fünf Jahren. Im September des letzten Periodenjahres beginnt die Ausschreibung. Ohne Lizenz gibt es Fantasienamen – ab 1995 merken das Käufer und Magazine. Klick auf eine Zeile für Details und Gebote.",
                "Leagues, federations and tournaments award their rights for periods of two to five years. The tender opens in September of the period's last year. Without a license you get made-up names – from 1995 buyers and magazines notice. Click a row for details and bids."), 13);
            int key = SortKey("sport", 1, out bool desc);
            var h = UiKit.HBox(body, 24, 6, TextAnchor.MiddleLeft, 8);
            SortHead(h, Loc.T("Liga / Turnier", "League / tournament"), 280, "sport", 1);
            SortHead(h, Loc.T("Sportart", "Sport"), 150, "sport", 2);
            SortHead(h, Loc.T("Prestige", "Prestige"), 80, "sport", 3);
            SortHead(h, Loc.T("Reichweite", "Reach"), 100, "sport", 4);
            SortHead(h, Loc.T("Richtpreis/Jahr", "Guide price/yr"), 120, "sport", 5);
            UiKit.Label(h, Tbl.Gray(Loc.T("Periode", "Period")), 12, 90);
            UiKit.Label(h, Tbl.Gray(Loc.T("Lizenznehmer", "Licensees")), 12, 230);
            UiKit.Label(h, Tbl.Gray(Loc.T("Status", "Status")), 12, -1);
            UiKit.Scroll(body, out var c, 2);
            IEnumerable<RealLeague> rows = Active();
            switch (key)
            {
                case 2: rows = Order(rows, l => RealLeagues.SportName(l.Sport), desc); break;
                case 3: rows = Order(rows, l => l.Prestige, desc); break;
                case 4: rows = Order(rows, l => SportLicenses.ReachWorld(l), desc); break;
                case 5: rows = Order(rows, l => SportLicenses.FeeYear(l), desc); break;
                default: rows = Order(rows, l => l.NameIn(G.Year), !desc); break;
            }
            foreach (var l in rows)
            {
                var ll = l;
                var ls = SportLicenses.StateOf(l);
                bool mine = SportLicenses.MineIn(l) != null;
                var row = UiKit.Row(c, 34, () => { _sel = ll.Key; SetTab(1); Rebuild(); }, mine, l.Note != "" ? Loc.T(l.Note, l.NoteEn) : null);
                string nm = "<b>" + l.NameIn(G.Year) + "</b>" + (l.IsUnion ? Tbl.Gray(Loc.T("  · Spielernamen", "  · player names")) : "") + (l.TournamentYear(G.Year) ? Tbl.Green(Loc.T("  · Turnierjahr", "  · tournament year")) : "");
                UiKit.Label(row, nm, 13, 280);
                UiKit.Label(row, RealLeagues.SportName(l.Sport), 12, 150);
                UiKit.Label(row, new string('★', Math.Max(1, l.Prestige / 2)) + Tbl.Gray(" " + l.Prestige), 12, 80);
                UiKit.Label(row, $"{SportLicenses.ReachWorld(l) * 100:0} %", 12, 100);
                UiKit.Label(row, G.MoneyShort(SportLicenses.FeeYear(l)), 12, 120);
                UiKit.Label(row, ls != null ? $"{ls.PeriodStart}–{ls.PeriodEnd}" : "–", 12, 90);
                UiKit.Label(row, Holders(l), 12, 230);
                UiKit.Label(row, Status(l), 12, -1);
            }
        }

        RealLeague Selected()
        {
            var l = _sel != null ? RealLeagues.Get(_sel) : null;
            if (l == null || !l.ActiveIn(G.Year) || SportLicenses.StateOf(l) == null)
            {
                l = Active().FirstOrDefault(x => { var s = SportLicenses.StateOf(x); return s?.Tender != null && !s.Tender.Resolved; }) ?? Active().FirstOrDefault();
                _sel = l?.Key;
            }
            return l;
        }

        static void PopBar(Transform parent, string label, double v)
        {
            var r = UiKit.HBox(parent, 22, 8);
            UiKit.Label(r, label, 13, 130);
            UiKit.Bar(r, (float)G.Clamp(v, 0, 1), new Color(0.3f, 0.55f, 0.9f), $"{v * 100:0} %", 200, 16);
        }

        void Detail(RectTransform body)
        {
            var list = Active().OrderBy(l => l.Sport).ThenByDescending(l => l.Prestige).ToList();
            var l = Selected();
            if (l == null) { UiKit.NoEntry(body, Loc.T("Noch keine Ligen aktiv.", "No leagues active yet.")); return; }
            var top = UiKit.HBox(body, 34, 8);
            UiKit.Label(top, Loc.T("Liga", "League"), 14, 50);
            UiKit.Dropdown(top, list.Select(x => RealLeagues.SportName(x.Sport) + " · " + x.NameIn(G.Year)).ToList(), Math.Max(0, list.IndexOf(l)), i => { _sel = list[i].Key; _formFor = null; Rebuild(); }, 460);

            var ls = SportLicenses.StateOf(l);
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 480, 0);
            var right = UiKit.ScrollCol(cols, -1, 1);

            // ---------------------------------------------------------------- Links: Steckbrief
            UiKit.Header(left, l.NameIn(G.Year), "iconLizenzBuch");
            if (l.Note != "") UiKit.Para(left, Tbl.Gray(Loc.T(l.Note, l.NoteEn)), 12);
            UiKit.KV(left, Loc.T("Sportart", "Sport"), RealLeagues.SportName(l.Sport), 170);
            UiKit.KV(left, Loc.T("Prestige", "Prestige"), $"{l.Prestige}/10", 170);
            UiKit.KV(left, Loc.T("Richtpreis", "Guide price"), Loc.T($"{G.MoneyShort(SportLicenses.FeeYear(l))} pro Jahr (nicht exklusiv)", $"{G.MoneyShort(SportLicenses.FeeYear(l))} per year (non-exclusive)"), 170);
            UiKit.KV(left, Loc.T("Laufende Periode", "Current period"), $"{ls.PeriodStart}–{ls.PeriodEnd}", 170);
            UiKit.KV(left, Loc.T("Lizenznehmer", "Licensees"), Holders(l), 170);
            if (l.IsUnion) UiKit.Para(left, Loc.T("Spielergewerkschaft: liefert die echten Spielernamen. Allein nützt sie wenig – zusammen mit einer Liga-Lizenz wirkt die Liga voll, ohne sie nur zu etwa zwei Dritteln.", "Players' union: provides the real player names. Alone it does little – together with a league license the league works fully, without it only about two thirds."), 12);
            else if (l.Union != "")
            {
                var u = RealLeagues.Get(l.Union);
                if (u != null && u.ActiveIn(G.Year))
                    UiKit.KV(left, Loc.T("Spielernamen über", "Player names via"), u.NameIn(G.Year) + (SportLicenses.MineIn(u) != null ? Tbl.Green(Loc.T("  · hast du", "  · you hold it")) : Tbl.Red(Loc.T("  · fehlt dir", "  · you lack it"))), 170);
            }
            if (l.Cycle > 0)
            {
                var next = Enumerable.Range(G.Year, 12).Where(y => l.TournamentYear(y)).Take(3).ToList();
                UiKit.KV(left, Loc.T("Turniere", "Tournaments"), string.Join(", ", next) + Tbl.Gray(Loc.T("  · +25 % im Turnierjahr", "  · +25% in tournament years")), 170);
            }
            if (G.Year < l.ExclFrom) UiKit.KV(left, Loc.T("Exklusivrechte", "Exclusive rights"), Tbl.Gray(Loc.T($"üblich ab {l.ExclFrom}", $"common from {l.ExclFrom}")), 170);
            UiKit.Header(left, Loc.T("Wo die Liga zieht", "Where the league sells"), null);
            PopBar(left, "USA", l.US); PopBar(left, Loc.T("Europa", "Europe"), l.EU); PopBar(left, Loc.T("Japan", "Japan"), l.JP); PopBar(left, Loc.T("Rest der Welt", "Rest of world"), l.World);
            UiKit.Para(left, Tbl.Gray(Loc.T($"Weltweite Reichweite heute: {SportLicenses.ReachWorld(l) * 100:0} %. Bei deinen Spielen zählt zusätzlich, ob sie in der Landessprache erscheinen (Lokalisierung).", $"Worldwide reach today: {SportLicenses.ReachWorld(l) * 100:0}%. For your games it also matters whether they ship in the local language (localization).")), 12);
            double img = SportLicenses.Image(l.Sport, out double avg);
            UiKit.Header(left, Loc.T("Dein Image bei der Liga", "Your image with the league"), null);
            UiKit.Para(left, avg < 0 ? Tbl.Gray(Loc.T("Noch keine eigenen Spiele dieser Sportart in den letzten zehn Jahren – neutral.", "No own games of this sport in the last ten years – neutral."))
                : Loc.T($"Ø-Wertung deiner {RealLeagues.SportName(l.Sport)}-Spiele: <b>{avg:0}</b> → deine Gebote zählen ×{img:0.00}.", $"Average rating of your {RealLeagues.SportName(l.Sport)} games: <b>{avg:0}</b> → your bids count ×{img:0.00}."), 13);

            // ---------------------------------------------------------------- Rechts: Angebot
            var mine = SportLicenses.MineIn(l);
            if (mine != null)
            {
                UiKit.Header(right, Loc.T("Deine Lizenz", "Your license"), "iconLizenzBuch");
                HolderInfo(right, l, mine);
            }
            if (SportLicenses.CanJoin(l, out string jwhy)) JoinForm(right, l, ls);
            else if (mine == null && (ls.Tender == null || ls.Tender.Resolved)) UiKit.Para(right, Tbl.Gray(jwhy), 13);

            var t = ls.Tender;
            if (t != null && !t.Resolved) BidForm(right, l, ls, t);
            else if (t != null && t.Resolved)
            {
                UiKit.Header(right, Loc.T($"Vergeben für {ls.PeriodEnd + 1}–{ls.PeriodEnd + t.Years}", $"Awarded for {ls.PeriodEnd + 1}–{ls.PeriodEnd + t.Years}"), null);
                if (t.Next.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("An niemanden – die Liga sucht später neu.", "To no one – the league will look again later.")), 13);
                foreach (var h in t.Next)
                    UiKit.KV(right, h.Mine ? Tbl.Green("<b>" + Loc.T("Du", "You") + "</b>") : h.Name, (h.Excl ? Tbl.Red(Loc.T("exklusiv · ", "exclusive · ")) : "") + Terms(h), 230);
            }
            else
            {
                UiKit.Header(right, Loc.T("Nächste Ausschreibung", "Next tender"), null);
                UiKit.Para(right, Loc.T($"Im September {ls.PeriodEnd} für die Periode ab {ls.PeriodEnd + 1}. Die Ligen-Pressemitteilung kommt als Nachricht, wenn du Spiele der Sportart hast oder die Lizenz hältst.", $"In September {ls.PeriodEnd} for the period from {ls.PeriodEnd + 1}. The league announces it in the news if you have games of the sport or hold the license."), 13);
            }
        }

        static string Terms(LicHolder h)
        {
            if (h.Royalty > 0) return Loc.T($"{h.Royalty * 100:0} % vom Umsatz, Mindestgarantie {G.MoneyShort(h.MG)}/Jahr", $"{h.Royalty * 100:0}% of revenue, minimum guarantee {G.MoneyShort(h.MG)}/yr");
            return Loc.T($"{G.MoneyShort(h.Fee)} pro Jahr", $"{G.MoneyShort(h.Fee)} per year");
        }

        void HolderInfo(Transform parent, RealLeague l, LicHolder h)
        {
            UiKit.KV(parent, Loc.T("Laufzeit", "Term"), $"{h.StartYear}–{h.EndYear}" + (h.Excl ? Tbl.Red(Loc.T("  · exklusiv", "  · exclusive")) : ""), 200);
            UiKit.KV(parent, Loc.T("Konditionen", "Terms"), Terms(h), 200);
            if (h.MG > 0) UiKit.KV(parent, Loc.T($"Beteiligung {G.Year}", $"Royalties {G.Year}"), G.MoneyShort(h.RoyYear) + Tbl.Gray(h.RoyYear < h.MG ? Loc.T($"  · im Januar wird auf {G.MoneyShort(h.MG)} aufgefüllt", $"  · topped up to {G.MoneyShort(h.MG)} in January") : ""), 200);
            UiKit.KV(parent, Loc.T("Bisher bezahlt", "Paid so far"), G.MoneyShort(h.PaidTotal), 200);
            var cov = SportLicenses.Covered(l).ToList();
            UiKit.KV(parent, Loc.T("Abgedeckte Spiele", "Covered games"), cov.Count == 0 ? Tbl.Gray(Loc.T("keins im Handel", "none on sale")) : string.Join(", ", cov.Select(g => g.GetNameSimple())), 200);
        }

        void JoinForm(Transform parent, RealLeague l, LeagueState ls)
        {
            UiKit.Header(parent, Loc.T($"Jetzt einsteigen (bis {ls.PeriodEnd})", $"Join now (until {ls.PeriodEnd})"), null);
            double fee = SportLicenses.JoinFee(l);
            UiKit.Para(parent, Loc.T($"Die Liga nimmt dich als zusätzlichen, nicht exklusiven Lizenznehmer bis zum Periodenende – mit Aufschlag: {G.MoneyShort(fee)} pro Jahr, im ersten Jahr anteilig.",
                $"The league takes you as an additional non-exclusive licensee until the end of the period – at a premium: {G.MoneyShort(fee)} per year, pro rata in the first year."), 13);
            DropRow(parent, Loc.T("Modell", "Model"), new[] { Loc.T("Pauschale pro Jahr", "Flat fee per year"), Loc.T("Umsatzbeteiligung + Mindestgarantie", "Royalty + minimum guarantee") }, _joinModel, i => { _joinModel = i; Rebuild(); }, 200, 320);
            if (_joinModel == 1)
            {
                SliderRow(parent, Loc.T("Beteiligung", "Royalty"), 0.05f, 0.2f, _joinRoy, false, v => $"{v * 100:0} %", v => _joinRoy = v, 200, 280);
                UiKit.Para(parent, Tbl.Gray(Loc.T($"Mindestgarantie {G.MoneyShort(Math.Round(fee * 0.55 / 1000) * 1000)} pro Jahr – reicht die Beteiligung nicht, zahlst du im Januar die Differenz.", $"Minimum guarantee {G.MoneyShort(Math.Round(fee * 0.55 / 1000) * 1000)} per year – if royalties fall short, you pay the difference in January.")), 12);
            }
            else UiKit.Para(parent, Tbl.Gray(Loc.T($"Jetzt fällig: {G.MoneyShort(fee * (13 - G.Month) / 12.0)}", $"Due now: {G.MoneyShort(fee * (13 - G.Month) / 12.0)}")), 12);
            var r = UiKit.HBox(parent, 32, 8);
            UiKit.Button(r, Loc.T("Lizenz nehmen", "Take license"), () => Result(SportLicenses.Join(l, _joinModel, _joinRoy), Loc.T("Lizenz erworben.", "License acquired.")), 200, 30);
        }

        void BidForm(Transform parent, RealLeague l, LeagueState ls, SportTender t)
        {
            int from = ls.PeriodEnd + 1, to = ls.PeriodEnd + t.Years;
            UiKit.Header(parent, Loc.T($"Ausschreibung {from}–{to} · Gebote bis {G.MonthYear(t.CloseWeek)}", $"Tender {from}–{to} · bids until {G.MonthYear(t.CloseWeek)}"), null);
            double fy = SportLicenses.FeeYear(l);
            if (_formFor != l.Key)
            {
                _formFor = l.Key;
                var m = t.Mine;
                _excl = m?.Excl ?? false; _model = m?.Model ?? 0;
                _fee = (float)(m != null && m.Model == 0 ? m.Fee : fy);
                _roy = (float)(m != null && m.Model == 1 ? m.Royalty : 0.08);
                _mg = (float)(m != null && m.Model == 1 ? m.MG : fy * 0.5);
            }
            UiKit.Para(parent, Loc.T($"{t.Bids.Count} weitere Interessenten (Gebote verdeckt). Die Liga vergibt an bis zu drei Hersteller – oder exklusiv an einen, wenn dessen Gebot mehr wert ist als die besten drei anderen zusammen. Beteiligungen bewertet sie nach deinen erwarteten Umsätzen, alles mal deinem Image.",
                $"{t.Bids.Count} other bidders (sealed bids). The league awards up to three publishers – or one exclusively, if its bid is worth more than the best three others combined. Royalties are valued by your expected revenue, everything times your image."), 13);
            if (G.Year >= l.ExclFrom) UiKit.Toggle(parent, Loc.T("Exklusiv bieten (Konkurrenten bekommen die Lizenz nicht)", "Bid exclusive (rivals don't get the license)"), _excl, v => { _excl = v; if (v && _model == 0 && _fee < fy * 2.4) _fee = (float)(fy * 2.6); Rebuild(); }, 480, 26);
            else UiKit.Para(parent, Tbl.Gray(Loc.T($"Exklusivverträge vergibt diese Liga erst ab {l.ExclFrom}.", $"This league awards exclusive deals only from {l.ExclFrom}.")), 12);
            DropRow(parent, Loc.T("Modell", "Model"), new[] { Loc.T("Pauschale pro Jahr", "Flat fee per year"), Loc.T("Umsatzbeteiligung + Mindestgarantie", "Royalty + minimum guarantee") }, _model, i => { _model = i; Rebuild(); }, 200, 320);
            float max = (float)(fy * (_excl ? 5 : 2.5));
            if (_model == 0)
                SliderRow(parent, Loc.T("Pauschale pro Jahr", "Flat fee per year"), (float)(fy * 0.4), max, Mathf.Clamp(_fee, (float)(fy * 0.4), max), false, v => G.MoneyShort(v), v => _fee = v, 200, 280);
            else
            {
                SliderRow(parent, Loc.T("Beteiligung", "Royalty"), 0.03f, 0.25f, _roy, false, v => $"{v * 100:0} %", v => _roy = v, 200, 280);
                SliderRow(parent, Loc.T("Mindestgarantie pro Jahr", "Minimum guarantee per year"), 0, max, Mathf.Clamp(_mg, 0, max), false, v => G.MoneyShort(v), v => _mg = v, 200, 280);
                UiKit.Para(parent, Tbl.Gray(Loc.T($"Erwarteter Umsatz der Sportart pro Jahr (Schätzung der Liga): {G.MoneyShort(SportLicenses.ExpectedRevenue(l))}.", $"Expected yearly revenue of the sport (league's estimate): {G.MoneyShort(SportLicenses.ExpectedRevenue(l))}.")), 12);
            }
            var probe = new SportBid { CompanyId = G.PlayerId, Excl = _excl, Model = _model, Fee = _model == 0 ? _fee : 0, Royalty = _model == 1 ? _roy : 0, MG = _model == 1 ? _mg : 0 };
            probe.Value = SportLicenses.ValueOf(l, probe);
            UiKit.KV(parent, Loc.T("Wert für die Liga", "Value to the league"), G.MoneyShort(probe.Value) + Loc.T(" pro Jahr", " per year"), 200);
            UiKit.KV(parent, Loc.T("Aussicht", "Outlook"), SportLicenses.Outlook(l, probe), 200);
            UiKit.Para(parent, Tbl.Gray(Loc.T("Die Aussicht kennt die verdeckten Gebote nur ungefähr; bisherige Lizenznehmer haben außerdem ein Vorkaufsrecht.", "The outlook only roughly knows the sealed bids; current licensees also have a right of first refusal.")), 12);
            var r = UiKit.HBox(parent, 32, 8);
            UiKit.Button(r, t.Mine != null ? Loc.T("Gebot ändern", "Change bid") : Loc.T("Gebot abgeben", "Place bid"),
                () => Result(SportLicenses.PlaceBid(l, _excl, _model, _fee, _roy, _mg), Loc.T("Gebot abgegeben.", "Bid placed.")), 200, 30);
            UiKit.Button(r, Loc.T("Aussicht prüfen", "Check outlook"), Rebuild, 150, 30, Loc.T("Bewertet das Gebot mit den eingestellten Werten neu.", "Re-evaluates the bid with the current values."));
            if (t.Mine != null)
            {
                UiKit.Label(r, Tbl.Green(Loc.T("Dein Gebot liegt vor: ", "Your bid is in: ")) + (t.Mine.Excl ? Loc.T("exklusiv, ", "exclusive, ") : "") + (t.Mine.Model == 0 ? G.MoneyShort(t.Mine.Fee) + Loc.T("/Jahr", "/yr") : $"{t.Mine.Royalty * 100:0} % + MG {G.MoneyShort(t.Mine.MG)}"), 13, -1);
                UiKit.Button(r, Loc.T("Zurückziehen", "Withdraw"), () => { t.Mine = null; _formFor = null; Rebuild(); }, 140, 30);
            }
        }

        void Mine(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            bool any = false;
            foreach (var l in RealLeagues.All)
            {
                var ls = SportLicenses.StateOf(l); if (ls == null) continue;
                var hs = ls.Holders.Where(h => h.Mine && h.EndYear >= G.Year).ToList();
                if (ls.Tender != null && ls.Tender.Resolved) hs.AddRange(ls.Tender.Next.Where(h => h.Mine && !hs.Contains(h)));
                foreach (var h in hs)
                {
                    any = true;
                    var ll = l;
                    var row = UiKit.Row(c, 30, () => { _sel = ll.Key; SetTab(1); Rebuild(); }, true);
                    bool future = h.StartYear > G.Year || (ls.Tender?.Next.Contains(h) ?? false);
                    UiKit.Label(row, "<b>" + l.NameIn(G.Year) + "</b>" + Tbl.Gray("  " + RealLeagues.SportName(l.Sport)), 13, 380);
                    UiKit.Label(row, (future ? Loc.T($"ab {ls.PeriodEnd + 1}", $"from {ls.PeriodEnd + 1}") : $"{h.StartYear}–{h.EndYear}") + (h.Excl ? Tbl.Red(Loc.T(" · exklusiv", " · exclusive")) : ""), 12, 200);
                    UiKit.Label(row, Terms(h), 12, 380);
                    UiKit.Label(row, Tbl.Gray(Loc.T($"bezahlt {G.MoneyShort(h.PaidTotal)}", $"paid {G.MoneyShort(h.PaidTotal)}")), 12, -1);
                }
            }
            if (!any) UiKit.NoEntry(c, Loc.T("Du hältst keine Sportlizenz. Im Lizenzmarkt siehst du freie Ligen und laufende Ausschreibungen.", "You hold no sports license. The license market shows free leagues and open tenders."));

            UiKit.Header(c, Loc.T("Kader-Updates", "Roster updates"), "iconGameUpdate");
            UiKit.Para(c, Tbl.Gray(Loc.T("Einmal pro Jahr: aktuelle Kader, Trikots und Tabellen für ein lizenziertes Spiel im Handel. Bringt Hype und hält die Verkäufe für eine Saison (16 Wochen) frischer.", "Once a year: current rosters, kits and tables for a licensed game on sale. Adds hype and keeps sales fresher for a season (16 weeks).")), 12);
            var games = G.AllGames.Where(g => g.isOnMarket && SportLicenses.IsMine(g) && SportLicenses.SportOf(g) != null).OrderByDescending(g => g.date_year * 12 + g.date_month).ToList();
            if (games.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Kein eigenes Sportspiel im Handel.", "No own sports game on sale.")), 13);
            foreach (var g in games)
            {
                var gg = g;
                var row = UiKit.Row(c, 32);
                UiKit.Label(row, "<b>" + g.GetNameSimple() + "</b>" + Tbl.Gray("  " + RealLeagues.SportName(SportLicenses.SportOf(g))), 13, 380);
                var st = State.S.X.Sport;
                if (st.RosterUntil.TryGetValue(g.myID, out int until) && until >= G.Now) UiKit.Label(row, Tbl.Green(Loc.T($"Kader aktuell bis {G.MonthYear(until)}", $"roster current until {G.MonthYear(until)}")), 12, 260);
                else UiKit.Label(row, "", 12, 260);
                if (SportLicenses.CanRoster(g, out string why))
                    UiKit.Button(row, Loc.T($"Kader-Update {G.MoneyShort(SportLicenses.RosterCost(g))}", $"Roster update {G.MoneyShort(SportLicenses.RosterCost(g))}"), () => Result(SportLicenses.Roster(gg), Loc.T("Kader-Update veröffentlicht.", "Roster update released.")), 230, 28);
                else UiKit.Label(row, Tbl.Gray(why), 12, -1);
            }

            var log = State.S.X.Sport.Log;
            if (log.Count > 0)
            {
                UiKit.Header(c, Loc.T("Verlauf", "History"), null);
                foreach (var s in Enumerable.Reverse(log).Take(25)) UiKit.Para(c, Tbl.Gray(s), 12);
            }
        }

        void Sports(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Je Sportart: deine Spiele, dein Image bei den Ligen und wer die Rechte hält. Sportspiele, Manager-Simulationen und (bei Motorsport) Rennspiele mit passendem Thema zählen.",
                "Per sport: your games, your image with the leagues and who holds the rights. Sports games, manager sims and (for motorsport) racing games with a matching theme count."), 13);
            UiKit.Scroll(body, out var c, 4);
            foreach (var grp in Active().GroupBy(l => l.Sport))
            {
                string s = grp.Key;
                var mine = SportLicenses.MyGamesOf(s).OrderByDescending(g => g.date_year).ToList();
                double img = SportLicenses.Image(s, out double avg);
                UiKit.Header(c, RealLeagues.SportName(s), null);
                UiKit.KV(c, Loc.T("Deine Spiele", "Your games"), mine.Count == 0 ? Tbl.Gray(Loc.T("keine", "none")) : $"{mine.Count}" + Tbl.Gray("  · " + string.Join(", ", mine.Take(4).Select(g => $"{g.GetNameSimple()} ({g.reviewTotal})"))), 200);
                UiKit.KV(c, Loc.T("Image", "Image"), avg < 0 ? Tbl.Gray(Loc.T("neutral", "neutral")) : $"×{img:0.00}" + Tbl.Gray(Loc.T($"  · Ø {avg:0} in zehn Jahren", $"  · avg {avg:0} over ten years")), 200);
                foreach (var l in grp.OrderByDescending(x => x.Prestige))
                {
                    var ll = l;
                    var row = UiKit.Row(c, 28, () => { _sel = ll.Key; SetTab(1); Rebuild(); }, SportLicenses.MineIn(l) != null);
                    UiKit.Label(row, l.NameIn(G.Year) + (l.IsUnion ? Tbl.Gray(Loc.T(" · Spielernamen", " · player names")) : ""), 12, 320);
                    UiKit.Label(row, Holders(l), 12, 360);
                    string tour = "";
                    if (l.Cycle > 0) { int ny = Enumerable.Range(G.Year, 8).FirstOrDefault(y => l.TournamentYear(y)); if (ny > 0) tour = ny == G.Year ? Tbl.Green(Loc.T("Turnier dieses Jahr", "tournament this year")) : Loc.T($"nächstes Turnier {ny}", $"next tournament {ny}"); }
                    UiKit.Label(row, tour, 12, 200);
                    UiKit.Label(row, Status(l), 12, -1);
                }
            }
        }
    }
}
