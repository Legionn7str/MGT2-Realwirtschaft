using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmstudio“, vierter Teil (seit 1.19.2): Ansicht eines erschienenen Films und die Übernahme der Besetzung in die Fortsetzung.</summary>
    public partial class CineWindow
    {
        // ================================================================== Geld, das noch kommt
        static string DueName(Adaptations.Due d)
        {
            switch (d.Key)
            {
                case "cinema": return Loc.T("Restliche Kinowochen", "Remaining cinema weeks");
                case "extra": return Loc.T("Merch & Soundtrack", "Merch & soundtrack");
                case "rerun": return Loc.T("Wiederholungen & Ausland", "Reruns & abroad");
                default: return Adaptations.WindowName(d.Key[1] - '0', d.Week / 48);
            }
        }
        static string DueWhen(Adaptations.Due d) => d.Key[0] == 'w' || d.Key == "rerun" ? G.MonthYear(d.Week) : Loc.T("bis ", "until ") + G.MonthYear(d.Week);

        /// <summary>Tooltip einer Zeile: die ausstehenden Einnahmen mit Termin.</summary>
        internal static string DueTip(Adaptation a)
        {
            var l = Adaptations.Pending(a);
            if (l.Count > 0) return Loc.T("Das kommt noch:\n", "Still to come:\n") + string.Join("\n", l.Select(d => $"{DueName(d)}, {DueWhen(d)}: {G.MoneyShort(d.Mine)}"));
            double lib = Cinema.LibIncome(a);
            return lib > 0 ? Loc.T($"Läuft in der Filmbibliothek: etwa {G.MoneyShort(lib)} im Jahr", $"In the film library: about {G.MoneyShort(lib)} a year") : Loc.T("Die Auswertung ist abgeschlossen.", "All windows are done.");
        }

        /// <summary>Drei Zellen: bisher, kommt noch, am Ende.</summary>
        static void MoneyCells(Transform r, Adaptation a)
        {
            double now = Profit(a), more = Adaptations.Pending(a).Sum(d => d.Mine);
            Tbl.Cell(r, G.Colored(G.MoneyShort(now), now), 100);
            Tbl.Cell(r, more >= 1000 ? Tbl.Green("+" + G.MoneyShort(more)) : Tbl.Gray(Cinema.LibIncome(a) > 0 ? Loc.T("Bibliothek", "library") : "–"), 120);
            Tbl.Cell(r, "<b>" + G.Colored(G.MoneyShort(now + more), now + more) + "</b>", 110);
        }

        /// <summary>Öffnet das Fenster direkt beim Film (Klick in der Filmleiste).</summary>
        public void ShowFilm(int id) { SetTab(2); Open(); _pick = ""; _proj = id; Rebuild(); }

        void OpenFilm(Transform r, Adaptation a) { int id = a.Id; UiKit.Button(r, Loc.T("Ansehen", "View"), () => { _proj = id; Rebuild(); }, 110, 28, Loc.T("Darsteller, Team, Einnahmen, Preise und die ganze Geschichte des Films.", "Cast, team, income, awards and the film's whole history.")); }

        static bool CanSequel(Adaptation a) => !a.Original || Cinema.Brand(a.BrandId) != null;
        void PlanSequel(Adaptation a) { if (a.Original) Plan(3, a.BrandId, "", a); else Plan(0, a.IpGameId, "", a); }
        void PlanReboot(Adaptation a) { if (a.Original) Plan(3, a.BrandId, reboot: true); else Plan(0, a.IpGameId, reboot: true); }
        static string RebootTip() => Loc.T("Dieselbe Marke noch einmal von vorn: neue Besetzung, neue Geschichte. Der alten Reihe schadet das nicht, sie lässt sich weiter fortsetzen.", "The same brand from scratch: new cast, new story. The old series isn't harmed and can still be continued.");

        // ================================================================== Fortsetzung oder Neustart
        /// <summary>Hat die Marke schon einen Film, steht hier die Wahl: eine ihrer Reihen fortsetzen oder neu anfangen.</summary>
        void LineRows(Transform c)
        {
            var lines = Cinema.Lines(_p); if (lines.Count == 0) { _p.Reboot = false; return; }
            int src = _p.Src, id = src == 3 ? _p.BrandId : _p.IpId; var prev = _p.Reboot ? null : Adaptations.Get(_p.PrevId);
            var at = lines.FindIndex(x => prev != null && x.Line == prev.Line); if (at >= 0) lines[at] = prev;   // gewählt ist vielleicht ein früherer Teil
            var opts = lines.Select(x => Loc.T($"Fortsetzung von „{x.Title}“", $"Sequel to \"{x.Title}\"") + Tbl.Gray($"  {x.ReleaseWeek / 48}")).ToList();
            opts.Add(Loc.T("Neustart (Reboot)", "Reboot") + Tbl.Gray(Loc.T("  neue Besetzung, neue Geschichte", "  new cast, new story")));
            DropRow(c, Loc.T("Was wird es?", "What will it be?"), opts, _p.Reboot ? lines.Count : Math.Max(0, at), v => { if (v < lines.Count) SetSource(src, id, "", lines[v]); else SetSource(src, id, reboot: true); Rebuild(); }, 170, 440);
            if (!_p.Reboot) return;
            var r = Cinema.RipeFor(_p); if (r == null) return;
            string last = Loc.T($"„{r.Last.Title}“ liegt beim Start {r.Years:0.#} Jahre zurück und kam beim Publikum auf {r.Last.Audience:0} %. ", $"\"{r.Last.Title}\" will be {r.Years:0.#} years old at release and scored {r.Last.Audience:0}% with audiences. ");
            string more = r.Over >= 4 ? "" : Loc.T($" Am meisten bringt es ab {r.BestWeek / 48}.", $" It works best from {r.BestWeek / 48}.");
            UiKit.Para(c, last + (r.Over < 0 ? Tbl.Red(Loc.T($"Das ist noch zu früh: Bis {G.MonthYear(r.ReadyWeek)} vermissen viele Fans die alte Besetzung.", $"That's too soon: until {G.MonthYear(r.ReadyWeek)} many fans miss the old cast.")) : Tbl.Green(Loc.T("Die Fans sind bereit für einen Neuanfang.", "Fans are ready for a fresh start."))) + more, 12);
            if (r.Again > 0) UiKit.Para(c, Tbl.Gray(r.Again == 1 ? Loc.T("Es gab in den letzten 15 Jahren schon einen Neustart, deshalb brauchen die Fans etwas mehr Abstand.", "There was already a reboot in the last 15 years, so fans need a bit more distance.") : Loc.T($"Es gab in den letzten 15 Jahren schon {r.Again} Neustarts, deshalb brauchen die Fans mehr Abstand.", $"There were already {r.Again} reboots in the last 15 years, so fans need more distance.")), 12);
            UiKit.Para(c, Tbl.Gray(Loc.T("Abnutzung und Umbesetzung spielen keine Rolle, gezählt wird wieder ab Teil 1.", "Wear and recasting don't matter, and counting starts again at part one.")), 12);
        }

        // ================================================================== Besetzung
        static readonly int[] CrewRoles = { 0, 1, 3, 4 };
        static int CrewId(Adaptation a, int role) => role == 0 ? a.Director : role == 1 ? a.Writer : role == 3 ? a.Composer : a.Producer;
        static string KindTitle(int k) => k == 0 ? Loc.T("Hauptrollen", "Leads") : k == 1 ? Loc.T("Nebenrollen", "Supporting roles") : Loc.T("Gastauftritte", "Cameos");

        /// <summary>Alle Beteiligten in wenigen Zeilen (laufendes Projekt).</summary>
        void CastLines(Transform c, Adaptation a)
        {
            foreach (int role in CrewRoles) { int id = CrewId(a, role); if (Film.Tal(id) != null) UiKit.Para(c, Film.RoleName(role, a.Format >= 2) + ": <b>" + Film.TalName(id) + "</b>", 12); }
            var cast = Cinema.CastOf(a);
            for (int k = 0; k < 3; k++)
            {
                var l = cast.Where(x => x.Kind == k && Film.Tal(x.Id) != null).Select(x => Film.TalName(x.Id)).ToList();
                if (l.Count > 0) UiKit.Para(c, KindTitle(k) + ": " + (k == 0 ? "<b>" + string.Join(", ", l) + "</b>" : string.Join(", ", l)), 12);
            }
            UiKit.Para(c, Tbl.Gray(Adaptations.FidelityName(G.Clamp(a.Fidelity, 0, 2)) + ", " + Adaptations.ToneName(G.Clamp(a.Tone, 0, 2))), 12);
        }

        void PersonCard(Transform c, int id, string role, double fee)
        {
            var t = Film.Tal(id); if (t == null) return;
            int age = Film.AgeOf(t);
            var r = UiKit.Row(c, 38, null, false, Loc.T($"Hits {t.Hits} · Flops {t.Flops} · Preise {t.Wins}", $"Hits {t.Hits} · flops {t.Flops} · awards {t.Wins}") + (age > 0 ? Loc.T($" · {age} Jahre alt", $" · age {age}") : ""));
            UiKit.Label(r, "<b>" + t.Name + "</b>" + (role != "" ? Tbl.Gray("  " + role) : "") + "\n" + Tbl.Gray(Loc.T($"Können {t.Skill:0} · bekannt {t.Fame:0} · ", $"skill {t.Skill:0} · fame {t.Fame:0} · ") + Cinema.TagText(Film.TagsOf(t))), 12, -1);
            UiKit.Label(r, (fee > 0 ? Loc.T("Gage ", "fee ") + G.MoneyShort(fee) : "") + "\n" + StatusOf(t), 12, 150, TextAnchor.MiddleRight);
        }

        // ================================================================== Erschienener Film
        static string SourceName(string k)
        {
            switch (k)
            {
                case "rent": return Loc.T("Dein Anteil an der Kinokasse", "Your share of the box office");
                case "after": return Loc.T("Heimkino & Fernsehen", "Home video & TV");
                case "sold": return Loc.T("Verkauf & Wiederholungen", "Sale & reruns");
                case "merch": return Loc.T("Merch", "Merch");
                case "sound": return Loc.T("Soundtrack", "Soundtrack");
                default: return Loc.T("Filmbibliothek", "Film library");
            }
        }

        void DoneView(RectTransform body, Adaptation a)
        {
            bool film = a.Format <= 1;
            var due = Adaptations.Pending(a); double now = Profit(a), more = due.Sum(d => d.Mine);
            var top = UiKit.HBox(body, 40, 10);
            UiKit.Button(top, "◀ " + Loc.T("Alle Filme", "All films"), () => { _proj = -1; Rebuild(); }, 150, 32);
            UiKit.Label(top, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : "") + Tbl.Gray("  " + (a.Genre >= 0 ? Cinema.GenreName(a.Genre) + " · " : "") + Adaptations.FormatName(a.Format) + " · " + Adaptations.LevelName(a.BudgetLevel)), 16, -1);
            var next = due.FirstOrDefault(d => d.Key[0] == 'w');
            string state = a.InRun ? (film ? Loc.T($"Im Kino, Woche {a.RunWeek + 1}, Platz {Film.Rank(a.Id)}", $"In cinemas, week {a.RunWeek + 1}, #{Film.Rank(a.Id)}") : Loc.T("Läuft bei ", "Running on ") + a.SoldTo)
                : next != null ? Loc.T($"Als Nächstes: {DueName(next)}, {G.MonthYear(next.Week)}", $"Next: {DueName(next)}, {G.MonthYear(next.Week)}") : Cinema.LibIncome(a) > 0 ? Loc.T("In deiner Filmbibliothek", "In your film library") : "";
            UiKit.Label(top, Loc.T($"Start {G.MonthYear(a.ReleaseWeek)}", $"Release {G.MonthYear(a.ReleaseWeek)}") + "\n" + Tbl.Gray(state), 13, 300);
            if (CanSequel(a))
            {
                UiKit.Button(top, Loc.T("Fortsetzung planen", "Plan a sequel"), () => PlanSequel(a), 170, 32, Loc.T("Alle Darsteller und das Team sind dann schon ausgewählt. Du kannst jeden wieder entfernen.", "The whole cast and team will already be selected. You can remove anyone."));
                UiKit.Button(top, Loc.T("Neustart planen", "Plan a reboot"), () => PlanReboot(a), 150, 32, RebootTip());
            }

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 430, 0); var m = UiKit.ScrollCol(cols, 440, 0); var r = UiKit.ScrollCol(cols);

            // --- links: Erfolg und Geld
            UiKit.Header(l, Loc.T("So kam er an", "How it was received"), "iconUserReviews");
            if (a.Quality >= 0) UiKit.KV(l, Loc.T("Kritik / Publikum", "Critics / audience"), $"<b>{a.Quality:0} %</b> / <b>{a.Audience:0} %</b>", 190);
            if (film)
            {
                UiKit.KV(l, Loc.T("Weltweites Einspiel", "Worldwide gross"), "<b>" + G.MoneyShort(a.Gross) + "</b>" + (a.InRun ? Tbl.Gray(Loc.T(" bis jetzt", " so far")) : ""), 190);
                if (a.Opening > 0) UiKit.KV(l, Loc.T("Startwoche", "Opening week"), G.MoneyShort(a.Opening), 190);
                string reg = RegionLine(a); if (reg != "") UiKit.Para(l, Tbl.Gray(reg), 12);
            }
            else { UiKit.KV(l, Loc.T("Gesehen", "Watched"), G.Num(a.Viewers) + Loc.T(" Stunden", " hours"), 190); if (a.SoldTo != "") UiKit.KV(l, Loc.T("Läuft bei", "Runs on"), a.SoldTo, 190); }

            SetRows(l, a);
            UiKit.Header(l, Loc.T("Dein Geld bis jetzt", "Your money so far"), "iconDollar");
            foreach (var x in Cinema.Earned(a)) Line2(l, SourceName(x.Key), G.Colored(G.MoneyShort(x.Value), x.Value));
            double mkt = film ? a.Budget * Cinema.MktPct(a.Mkt) * (1 - a.CoShare) : 0, bud = a.Budget * (1 - a.CoShare);
            Line2(l, Loc.T("Alle Kosten", "All costs"), G.Colored(G.MoneyShort(-a.Spent), -a.Spent), Loc.T($"Budget {G.MoneyShort(bud)}", $"Budget {G.MoneyShort(bud)}") + (mkt > 0 ? Loc.T($", Kinowerbung {G.MoneyShort(mkt)}", $", film marketing {G.MoneyShort(mkt)}") : "") + Loc.T($", Gagen und alles andere {G.MoneyShort(Math.Max(0, a.Spent - bud - mkt))}", $", fees and everything else {G.MoneyShort(Math.Max(0, a.Spent - bud - mkt))}"));
            UiKit.Separator(l);
            Line2(l, "<b>" + Loc.T("Ergebnis bis jetzt", "Result so far") + "</b>", "<b>" + G.Colored(G.MoneyShort(now), now) + "</b>");

            if (due.Count > 0)
            {
                UiKit.Header(l, Loc.T("Das kommt noch", "Still to come"), "iconCharts");
                foreach (var d in due) Line2(l, DueName(d) + Tbl.Gray("  " + DueWhen(d)), Tbl.Green("+" + G.MoneyShort(d.Mine)), d.Sales > 0 && d.Key[0] == 'w' ? Loc.T($"Umsatz im Handel und bei Sendern etwa {G.MoneyShort(d.Sales)}, davon geht der größte Teil an Hersteller, Händler und Partner.", $"Sales at retail and networks about {G.MoneyShort(d.Sales)}; most of it goes to makers, retailers and partners.") : null);
                UiKit.Separator(l);
                Line2(l, "<b>" + Loc.T("Am Ende etwa", "In the end about") + "</b>", "<b>" + G.Colored(G.MoneyShort(now + more), now + more) + "</b>");
                UiKit.Para(l, Tbl.Gray(Loc.T("Das Geld kommt von selbst, du musst nichts tun.", "The money comes in by itself, you don't have to do anything.")), 12);
            }
            double lib = Cinema.LibIncome(a), later = Cinema.LibLater(a);
            if (lib > 0) UiKit.Para(l, Loc.T($"Läuft in deiner Filmbibliothek und bringt dort etwa {G.MoneyShort(lib)} im Jahr.", $"Runs in your film library and earns about {G.MoneyShort(lib)} a year."), 12);
            else if (later >= 1000) UiKit.Para(l, Tbl.Gray(Loc.T($"Danach kommt er in deine Filmbibliothek und bringt anfangs etwa {G.MoneyShort(later)} im Jahr.", $"After that it moves to your film library and earns about {G.MoneyShort(later)} a year at first.")), 12);
            if (Cinema.CanReissue(a, out _)) UiKit.Button(l, Cinema.ReissueName() + $" ({G.MoneyShort(Cinema.ReissueCost(a))})", () => Result(Cinema.Reissue(a), Loc.T("Wieder im Kino!", "Back in cinemas!")), 330, 28);

            // --- Mitte: Leute
            var cast = Cinema.CastOf(a).Where(x => Film.Tal(x.Id) != null).ToList();
            UiKit.Header(m, Loc.T($"Darsteller ({cast.Count})", $"Cast ({cast.Count})"), "iconFans");
            if (cast.Count == 0) UiKit.Para(m, Tbl.Gray(film && a.Format != 1 ? Loc.T("Zu diesem Film ist keine Besetzung gespeichert.", "No cast is stored for this film.") : Loc.T("Ohne bekannte Sprecher.", "No known voices.")), 12);
            for (int k = 0; k < 3; k++)
            {
                var g = cast.Where(x => x.Kind == k).ToList(); if (g.Count == 0) continue;
                UiKit.Label(m, "<b>" + KindTitle(k) + "</b>", 13);
                foreach (var x in g) PersonCard(m, x.Id, "", x.Fee);
            }
            UiKit.Header(m, Loc.T("Team", "Team"), "iconPersonal");
            foreach (int role in CrewRoles) PersonCard(m, CrewId(a, role), Film.RoleName(role, a.Format >= 2), 0);

            // --- rechts: Preise, Reaktionen, Verlauf
            UiKit.Header(r, Loc.T("Preise & Besonderes", "Awards & highlights"), "iconMadGamesAwards");
            var aw = Cinema.AwardsOf(a); int won = aw.Count(x => x.Won);
            foreach (var x in aw) UiKit.Para(r, (x.Won ? Tbl.Green(Loc.T("Gewonnen: ", "Won: ")) : Tbl.Gray(Loc.T("Nominiert: ", "Nominated: "))) + $"{x.Show} {x.Year}, {x.Cat}" + (x.Who != "" ? Tbl.Gray(" (" + x.Who + ")") : ""), 12);
            if (a.FestWin) UiKit.Para(r, Tbl.Green(Loc.T("Festivalsieger", "Festival winner")), 12);
            if (a.Cult) UiKit.Para(r, Tbl.Green(Loc.T("Kultfilm: im Kino untergegangen, im Heimkino geliebt", "Cult film: sank in cinemas, loved on home video")), 12);
            if (a.SoundHit) UiKit.Para(r, Tbl.Green(Loc.T("Der Soundtrack war in den Charts", "The soundtrack made the charts")), 12);
            if (a.Backlash) UiKit.Para(r, Tbl.Red(Loc.T("Fans der Vorlage haben protestiert", "Fans of the source protested")), 12);
            if (aw.Count == 0 && !a.FestWin && !a.Cult && !a.SoundHit && !a.Backlash) UiKit.Para(r, Tbl.Gray(Loc.T("Bisher keine Nominierungen.", "No nominations so far.")), 12);
            if (Cinema.CanCampaign(a))
            {
                var row = UiKit.HBox(r, 32, 8); string tip = Loc.T("Vorführungen und Anzeigen für die Jurys: bessere Chancen bei allen Preisen der laufenden Saison.", "Screenings and ads for the juries: better odds at all awards this season.");
                for (int i = 0; i < 2; i++) { int size = i; UiKit.Button(row, (i == 0 ? Loc.T("Preiskampagne", "Awards push") : Loc.T("Groß", "Big")) + $" ({G.MoneyShort(Cinema.AwardCost(i))})", () => Result(Cinema.AwardCampaign(a, size), Loc.T("Kampagne läuft.", "Campaign running.")), i == 0 ? 210 : 140, 28, tip); }
            }
            var tie = a.TieInGameId >= 0 ? G.Game(a.TieInGameId) : null;
            if (tie) UiKit.Para(r, Loc.T("Spiel zum Film: ", "Tie-in game: ") + "<b>" + tie.GetNameSimple() + "</b>", 12);

            var scr = a.Screens.LastOrDefault();
            if (scr != null && scr.Praise + scr.Blame != "")
            {
                UiKit.Header(r, Loc.T("Was dem Testpublikum auffiel", "What the test audience noticed"), "iconUserReviews");
                string Names(string keys) => string.Join(", ", keys.Split(',').Where(k => k != "").Select(k => PartName(k)));
                if (scr.Praise != "") UiKit.Para(r, Tbl.Green(Loc.T("Gelobt: ", "Praised: ")) + Names(scr.Praise), 12);
                if (scr.Blame != "") UiKit.Para(r, Tbl.Red(Loc.T("Bemängelt: ", "Criticised: ")) + Names(scr.Blame), 12);
            }
            UiKit.Header(r, Loc.T("Von der Idee bis heute", "From idea to today"), "iconPress");
            foreach (var s in a.Log.AsEnumerable().Reverse()) UiKit.Para(r, Tbl.Gray(s), 12);
        }

        /// <summary>Bezeichnung links, Betrag rechtsbündig.</summary>
        static void Line2(Transform c, string name, string value, string tip = null)
        {
            var row = UiKit.HBox(c, 22, 6);
            UiKit.Label(row, name, 13, -1);
            UiKit.Label(row, value, 13, 120, TextAnchor.MiddleRight);
            if (!string.IsNullOrEmpty(tip)) UiKit.Tooltip(row.gameObject, tip);
        }

        // ================================================================== Fortsetzung: Besetzung vom Vorgänger
        void SequelNote(Transform c)
        {
            var prev = _p.PrevId >= 0 ? Adaptations.Get(_p.PrevId) : null;
            if (prev != null && Cinema.CastOf(prev).Any(x => Film.Tal(x.Id) != null))
            {
                bool same = Cinema.SameCast(_p, prev);
                var row = UiKit.HBox(c, -1, 8);
                UiKit.Label(row, Tbl.Gray(same ? Loc.T($"Alle Darsteller aus „{prev.Title}“ sind wieder ausgewählt. Ein Klick auf einen Namen entfernt ihn. Fans mögen es, wenn die Hauptrollen bleiben.", $"The whole cast of \"{prev.Title}\" is selected again. Click a name to remove it. Fans like it when the leads stay.")
                    : Loc.T($"Du hast die Besetzung aus „{prev.Title}“ geändert.", $"You changed the cast of \"{prev.Title}\".")), 12, -1);
                if (!same) UiKit.Button(row, Loc.T("Alte Besetzung zurückholen", "Bring back the old cast"), () => { Cinema.TakeCast(_p, prev); Rebuild(); }, 230, 26);
            }
            if (_p.Reboot && Cinema.RipeFor(_p)?.OldCast == true) UiKit.Para(c, Tbl.Red(Loc.T("Die meisten alten Hauptrollen sind wieder dabei. So wirkt es nicht wie ein Neuanfang, und der Reiz des Neuen entfällt.", "Most of the old leads are back. That doesn't feel like a fresh start, so the appeal of the new is lost.")), 12);
            var busy = Cinema.Blockers(_p); if (busy.Count == 0) return;
            var b = UiKit.HBox(c, -1, 8);
            UiKit.Label(b, Tbl.Red(Loc.T("Noch nicht frei: ", "Not available yet: ")) + string.Join(", ", busy.Select(t => Loc.T($"{t.Name} (bis {G.MonthYear(t.BusyUntil)})", $"{t.Name} (until {G.MonthYear(t.BusyUntil)})"))) + Tbl.Gray(Loc.T($". Alle zusammen hast du ab {G.MonthYear(busy.Max(t => t.BusyUntil))}.", $". You can have all of them from {G.MonthYear(busy.Max(t => t.BusyUntil))}.")), 12, -1);
            UiKit.Button(b, Loc.T("Durch freie Leute ersetzen", "Replace with available people"), () => { Cinema.ReplaceBusy(_p); Rebuild(); }, 230, 26);
        }
    }
}
