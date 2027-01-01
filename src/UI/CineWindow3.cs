using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>„Filmstudio“, dritter Teil (seit 1.18.3): Prognose mit Rechenweg und die Ansicht eines laufenden Projekts.</summary>
    public partial class CineWindow
    {
        int _proj = -1;      // geöffnetes laufendes Projekt

        // ================================================================== Namen der Posten
        static string Pts(double v) { string s = Math.Abs(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); if (Loc.De) s = s.Replace('.', ','); return Math.Abs(v) < 0.05 ? "0" : (v > 0 ? "+" : "−") + s; }

        /// <summary>Klartext zu einem Posten. <paramref name="aud"/>: Publikum statt Kritik.</summary>
        static string PartName(string k, bool aud = false)
        {
            switch (k)
            {
                case "base": return Loc.T("Ausgangswert", "Starting point");
                case "crit": return Loc.T("Kritik als Grundlage", "Critics as a basis");
                case "climate": return Loc.T("Ruf der Spieleverfilmungen", "Reputation of game films");
                case "brand": return Loc.T("Stärke der Spielmarke", "Strength of the game brand");
                case "prop": return Loc.T("Art der Vorlage", "Type of source");
                case "sequel": return Loc.T("Fortsetzung", "Sequel");
                case "reboot": return Loc.T("Neustart der Marke", "Reboot of the brand");
                case "script": return aud ? Loc.T("Drehbuch: Publikumsnähe", "Script: audience appeal") : Loc.T("Drehbuch: Qualität", "Script: quality");
                case "genre": return Loc.T("Genre", "Genre");
                case "dir": return Loc.T("Regie", "Director");
                case "writer": return Loc.T("Autor", "Writer");
                case "cast": return Loc.T("Darsteller", "Cast");
                case "chem": return Loc.T("Chemie der Hauptrollen", "Chemistry of the leads");
                case "music": return Loc.T("Filmmusik", "Score");
                case "prod": return Loc.T("Produzent", "Producer");
                case "loc": return Loc.T("Drehort", "Location");
                case "dept": return Loc.T("Eigene Abteilung", "Own department");
                case "boss": return Loc.T("Studiochef", "Studio head");
                case "rep": return Loc.T("Ruf deines Studios", "Your studio's reputation");
                case "size": return Loc.T("Größe", "Size");
                case "fid": return Loc.T("Werktreue", "Faithfulness");
                case "tone": return Loc.T("Ton", "Tone");
                case "season": return Loc.T("Vorige Staffel", "Previous season");
                case "shoot": return Loc.T("Entscheidungen beim Dreh", "Decisions on set");
                case "form": return Loc.T("Eindruck der Aufnahmen", "How the footage looks");
                case "cap": return aud ? Loc.T("Luft nach oben wird dünn", "Diminishing returns") : Loc.T("Luft nach oben wird dünn", "Diminishing returns");
                case "limit": return Loc.T("Grenze der Skala", "End of the scale");
                case "fame": return Loc.T("Bekannte Hauptrolle", "Famous lead");
                case "fanlove": return Loc.T("Respekt vor der Vorlage", "Respect for the source");
                case "return": return Loc.T("Stammbesetzung", "Regular cast");
                case "team": return Loc.T("Teamfilm", "Team film");
                case "time": return Loc.T("Zeitfenster", "Time window");
                case "plan": return Loc.T("Vertrauen in die Reihe", "Faith in the series");
                case "mkt": return Loc.T("Kinowerbung", "Film marketing");
                case "style": return Loc.T("Animationsstil", "Animation style");
                case "premium": return Loc.T("Kinofassung", "Cinema format");
                case "dist": return Loc.T("Eigener Verleih", "Own distribution");
                case "regions": return Loc.T("Weltweite Märkte", "World markets");
                case "uni": return Loc.T("Filmuniversum", "Film universe");
                case "cofin": return Loc.T("Mitfinanzierung", "Co-financing");
                default: return k;
            }
        }

        static string PartTip(string k, bool aud)
        {
            switch (k)
            {
                case "base": return Loc.T("Hier beginnt jede Rechnung. Spieleverfilmungen starten deutlich niedriger und werden erst mit den Jahren besser.", "Every sum starts here. Game films start much lower and only improve over the years.");
                case "crit": return Loc.T("Gute Kritiken sprechen sich herum: Das Publikum startet beim Wert der Kritik.", "Good reviews get around: the audience starts at the critics' score.");
                case "rep": return Loc.T("Erfolge und Preise heben den Ruf, Flops senken ihn. Höchstens +7,2.", "Hits and awards raise your reputation, flops lower it. At most +7.2.");
                case "cap": return aud ? Loc.T("Ab 74 zählt jeder weitere Punkt nur noch gut halb.", "Above 74 each further point counts for just over half.") : Loc.T("Ab 64 zählt jeder weitere Punkt nur noch zu etwa zwei Dritteln: Von gut zu herausragend ist es ein weiter Weg.", "Above 64 each further point counts for about two thirds: from good to outstanding is a long way.");
                case "form": return Loc.T("Was nach Drehwochen und Testvorführungen vom fertigen Film schon zu sehen ist.", "What can already be seen of the finished film after weeks of shooting and test screenings.");
                case "size": return Loc.T("Mehr Geld heißt mehr Zeit und bessere Technik: +1,5 je Größenstufe.", "More money means more time and better technology: +1.5 per size step.");
                case "time": return Loc.T("Mehr Zeit als üblich bringt höchstens 2,5 Punkte bei der Kritik, Hetze kostet bis zu 5,5.", "More time than usual brings at most 2.5 points with critics, haste costs up to 5.5.");
                case "plan": return Loc.T("Wer mehrere Filme am Stück dreht, zeigt den Fans von Anfang an einen Plan. Nach jedem Start zählt, wie der letzte Teil ankam.", "Shooting several films back to back shows fans a plan from the start. After each release, what counts is how the last part was received.");
                case "boss": return Loc.T("Ein guter Studiochef hebt alle Filme um bis zu 3,6 Punkte.", "A good studio head lifts all films by up to 3.6 points.");
                default: return null;
            }
        }

        // ================================================================== Bausteine
        /// <summary>Kurzfassung der Erwartung: Kritik, Publikum, Einspiel und das Ergebnis für drei Verläufe.</summary>
        void Outlook(Transform r, Cinema.Forecast f, bool film, float w = 210)
        {
            UiKit.KV(r, Loc.T("Kritik", "Critics"), $"<b>{f.QLow:0} – {f.QHigh:0} %</b>" + Tbl.Gray(Loc.T($"   Mitte {f.QMid:0}", $"   middle {f.QMid:0}")), w);
            UiKit.KV(r, Loc.T("Publikum", "Audience"), $"<b>{f.ALow:0} – {f.AHigh:0} %</b>" + Tbl.Gray(Loc.T($"   Mitte {f.AMid:0}", $"   middle {f.AMid:0}")), w);
            if (film) UiKit.KV(r, Loc.T("Weltweites Einspiel", "Worldwide gross"), $"{G.MoneyShort(f.GLow)} – {G.MoneyShort(f.GHigh)}", w, 14, Loc.T("So viel geben alle Zuschauer an der Kinokasse aus. Dein Anteil daran ist kleiner.", "What all viewers spend at the box office. Your share of it is smaller."));
            UiKit.Label(r, "<b>" + Loc.T("Das bleibt dir nach allen Kosten", "What you keep after all costs") + "</b>", 14);
            UiKit.KV(r, Loc.T("   wenn es schwach läuft", "   if it goes badly"), G.Colored(G.MoneyShort(f.PLow), f.PLow), w);
            UiKit.KV(r, Loc.T("   wenn es normal läuft", "   if it goes normally"), "<b>" + G.Colored(G.MoneyShort(f.PMid), f.PMid) + "</b>", w);
            UiKit.KV(r, Loc.T("   wenn es stark läuft", "   if it goes well"), G.Colored(G.MoneyShort(f.PHigh), f.PHigh), w);
            double inc = f.Rows.Where(x => x.V[1] > 0).Sum(x => x.V[1]), cost = -f.Rows.Where(x => x.V[1] < 0).Sum(x => x.V[1]);
            string how = film ? Loc.T($"Normal: {G.MoneyShort(inc)} aus Kino, Heimkino und Fernsehen, abzüglich {G.MoneyShort(cost)} Kosten und Abgaben.", $"Normal: {G.MoneyShort(inc)} from cinemas, home video and TV, minus {G.MoneyShort(cost)} costs and shares.")
                : f.Outlet != "" ? Loc.T($"Die Serie läuft exklusiv bei {f.Outlet}. Deshalb gibt es keinen Verkaufserlös, sie bringt dort Zuschauer.", $"The series runs exclusively on {f.Outlet}. There is no sale, it draws viewers there.")
                : Loc.T($"Normal: {G.MoneyShort(inc)} aus dem Verkauf an {f.Buyer} und Wiederholungen, abzüglich {G.MoneyShort(cost)} Kosten.", $"Normal: {G.MoneyShort(inc)} from the sale to {f.Buyer} and reruns, minus {G.MoneyShort(cost)} costs.");
            UiKit.Para(r, Tbl.Gray(how), 12);
        }

        /// <summary>Die stärksten Gründe in zwei Zeilen.</summary>
        void Shorts(Transform r, List<Part> l)
        {
            var x = l.Where(p => p.Key != "base" && p.Key != "crit" && p.Key != "cap" && p.Key != "limit").ToList();
            string up = string.Join(", ", x.Where(p => p.V >= 0.5).OrderByDescending(p => p.V).Take(3).Select(p => $"{PartName(p.Key)} {Pts(p.V)}")), down = string.Join(", ", x.Where(p => p.V <= -0.5).OrderBy(p => p.V).Take(3).Select(p => $"{PartName(p.Key)} {Pts(p.V)}"));
            if (up != "") UiKit.Para(r, Tbl.Green(Loc.T("Hebt die Kritik: ", "Lifts critics: ")) + up, 12);
            if (down != "") UiKit.Para(r, Tbl.Red(Loc.T("Drückt die Kritik: ", "Drags critics: ")) + down, 12);
        }

        static void Line(Transform c, string name, string value, string why, string tip = null, bool bold = false, float nameW = 168, float valueW = 52)
        {
            var row = UiKit.HBox(c, -1, 8);
            UiKit.Label(row, bold ? "<b>" + name + "</b>" : name, 13, nameW);
            UiKit.Label(row, bold ? "<b>" + value + "</b>" : value, 13, valueW, TextAnchor.MiddleRight);
            UiKit.Label(row, Tbl.Gray(why ?? ""), 12, -1);
            if (!string.IsNullOrEmpty(tip)) UiKit.Tooltip(row.gameObject, tip);
        }

        /// <summary>Alle Posten einer Wertung, vom Ausgangswert bis zur Summe.</summary>
        void Reasons(Transform c, List<Part> l, bool aud, double sum, bool game, Func<string, string> who = null)
        {
            var first = l.FirstOrDefault(p => p.Key == (aud ? "crit" : "base"));
            if (first != null) Line(c, PartName(first.Key, aud), $"{first.V:0.0}".Replace('.', Loc.De ? ',' : '.'), aud ? "" : game ? Loc.T($"Spieleverfilmungen haben es {G.Year} {(G.Year < 2005 ? "schwer" : G.Year < 2016 ? "noch schwer" : "leichter als früher")}", $"game films {(G.Year < 2016 ? "have a hard time" : "do better than they used to")} in {G.Year}") : Loc.T("damit startet jede Produktion", "every production starts here"), PartTip(first.Key, aud));
            var rest = l.Where(p => p != first).ToList();
            foreach (var p in rest.Where(p => Math.Abs(p.V) >= 0.05).OrderByDescending(p => p.V))
            {
                string n = who?.Invoke(p.Key); string why = string.IsNullOrEmpty(n) || p.Why.Contains(n) ? p.Why : p.Why == "" ? n : n + ": " + p.Why;
                Line(c, PartName(p.Key, aud), G.Colored(Pts(p.V), p.V), why, PartTip(p.Key, aud));
            }
            UiKit.Separator(c);
            Line(c, aud ? Loc.T("Erwartung Publikum", "Expected audience") : Loc.T("Erwartung Kritik", "Expected critics"), $"{sum:0} %", Loc.T("Mitte der Spanne", "middle of the range"), null, true);
            var idle = rest.Where(p => Math.Abs(p.V) < 0.05 && (p.Key == "boss" || p.Key == "prod" || p.Key == "dept")).ToList();
            if (idle.Count > 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch ungenutzt: ", "Still unused: ") + string.Join(", ", idle.Select(p => PartName(p.Key) + (p.Why != "" ? $" ({p.Why})" : "")))), 12);
        }

        static string MoneyName(string k, Cinema.Forecast f)
        {
            switch (k)
            {
                case "rent": return Loc.T("Dein Anteil an der Kinokasse", "Your share of the box office");
                case "home": return Adaptations.WindowName(1);
                case "tv": return Loc.T("Fernsehen und Streaming", "TV and streaming");
                case "owner": return Loc.T("Abgabe an den Rechteinhaber", "Share of the rights owner");
                case "sale": return Loc.T("Verkauf der Staffel", "Sale of the season");
                case "rerun": return Loc.T("Zweitverwertung", "Secondary sales");
                case "co": return Loc.T("Anteil des Koproduzenten", "Co-producer's share");
                case "budget": return Loc.T("Produktionsbudget", "Production budget");
                case "fees": return Loc.T("Gagen", "Fees");
                case "mkt": return Loc.T("Kinowerbung", "Film marketing");
                case "script": return Loc.T("Drehbuch", "Script");
                case "got": return Loc.T("Schon eingenommen", "Already earned");
                case "spent": return Loc.T("Schon ausgegeben", "Already spent");
                case "due": return Loc.T("Noch zu zahlen", "Still to pay");
                default: return k;
            }
        }

        /// <summary>Geldrechnung für schwachen, normalen und starken Verlauf.</summary>
        void MoneyTable(Transform c, Cinema.Forecast f, bool film)
        {
            void Row(string name, Func<int, string> v, bool bold = false, string tip = null)
            {
                var row = UiKit.HBox(c, 22, 4);
                UiKit.Label(row, bold ? "<b>" + name + "</b>" : name, 13, -1);
                for (int i = 0; i < 3; i++) UiKit.Label(row, bold ? "<b>" + v(i) + "</b>" : v(i), 13, 78, TextAnchor.MiddleRight);
                if (!string.IsNullOrEmpty(tip)) UiKit.Tooltip(row.gameObject, tip);
            }
            string[] head = { Loc.T("schwach", "weak"), Loc.T("normal", "normal"), Loc.T("stark", "strong") };
            Row("", i => Tbl.Gray(head[i]));
            if (film) { double[] g = { f.GLow, f.GMid, f.GHigh }; Row(Tbl.Gray(Loc.T("Weltweites Einspiel", "Worldwide gross")), i => Tbl.Gray(G.MoneyShort(g[i])), false, Loc.T("Nur zur Einordnung: Das geben die Zuschauer an der Kinokasse aus.", "For orientation only: what viewers spend at the box office.")); }
            foreach (var r in f.Rows) Row(MoneyName(r.Key, f), i => G.Colored(G.MoneyShort(r.V[i]), r.V[i]), false, r.Why);
            UiKit.Separator(c);
            double[] p = { f.PLow, f.PMid, f.PHigh };
            Row(Loc.T("Das bleibt dir", "What you keep"), i => G.Colored(G.MoneyShort(p[i]), p[i]), true);
            foreach (var r in f.Rows.Where(r => r.V[1] > 0 && r.Why != "")) UiKit.Para(c, Tbl.Gray($"{MoneyName(r.Key, f)}: {r.Why}."), 12);
            if (f.Outlet != "" && !film) UiKit.Para(c, Tbl.Gray(Loc.T($"Die Staffel läuft exklusiv bei {f.Outlet} statt verkauft zu werden. Das kannst du unter „TV & Streaming“ ändern.", $"The season runs exclusively on {f.Outlet} instead of being sold. You can change that under \"TV & streaming\".")), 12);
            UiKit.Para(c, Tbl.Gray(Loc.T("Nicht eingerechnet, kommt also obendrauf: Merch, Soundtrack, Filmbibliothek und mehr Verkäufe deiner Spiele.", "Not included, so it comes on top: merch, soundtrack, film library and higher sales of your games.")), 12);
        }

        /// <summary>Was mehr oder weniger Leute ins Kino bringt (Faktoren).</summary>
        void Crowd(Transform c, List<Part> l)
        {
            foreach (var p in l.Where(p => Math.Abs(p.V - 1) >= 0.015).OrderByDescending(p => p.V))
                Line(c, p.Key == "cast" ? Loc.T("Zugkraft der Besetzung", "Pull of the cast") : p.Key == "genre" ? Loc.T("Nachfrage nach dem Genre", "Demand for the genre") : PartName(p.Key), G.Colored((p.V >= 1 ? "+" : "−") + $"{Math.Abs(p.V - 1) * 100:0} %", p.V - 1), p.Why);
        }

        // ================================================================== Planung: Warum diese Prognose?
        void WhyView(RectTransform body)
        {
            if (_p.Director < 0 || _p.Writer < 0) { UiKit.NoEntry(body, Loc.T("Wähle zuerst Regie und Drehbuch.", "Pick a director and writer first.")); return; }
            var f = Cinema.Predict(_p); bool film = _p.Format <= 1, game = _p.Src == 0;
            string Who(string k) => k == "dir" ? Film.TalName(_p.Director) : k == "writer" ? Film.TalName(_p.Writer) : null;
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var m = UiKit.ScrollCol(cols, 430, 0); var q = UiKit.ScrollCol(cols, 450, 0); var a = UiKit.ScrollCol(cols);

            UiKit.Header(m, Loc.T("Dein Ergebnis", "Your result"), "iconDollar");
            MoneyTable(m, f, film);
            UiKit.Header(m, Loc.T("Warum eine Spanne?", "Why a range?"), "iconInfo");
            UiKit.Para(m, Loc.T($"Wie gut ein Film wirklich wird, zeigt sich erst beim Dreh. „Schwach“ und „stark“ liegen etwa {f.QHigh - f.QMid:0} Punkte Kritik unter und über der Mitte. In zwei von drei Fällen landest du dazwischen. Ein guter Produzent und ein erfahrener Studiochef machen die Spanne kleiner.", $"How good a film really is only shows during the shoot. \"Weak\" and \"strong\" are about {f.QHigh - f.QMid:0} critics' points below and above the middle. Two times out of three you land in between. A good producer and an experienced studio head narrow the range."), 13);

            UiKit.Header(q, Loc.T($"Kritik: {f.QLow:0} – {f.QHigh:0} %", $"Critics: {f.QLow:0} – {f.QHigh:0}%"), "iconPress");
            Reasons(q, f.Q, false, f.QMid, game, Who);
            var hints = Cinema.Hints(_p, f);
            UiKit.Header(q, Loc.T("Das würde die Kritik heben", "This would lift the critics"), "iconFirmaAufwerten");
            if (hints.Count == 0) UiKit.Para(q, Tbl.Gray(Loc.T("In diesem Preisrahmen ist schon alles gut besetzt.", "Within this price range everything is already well cast.")), 12);
            foreach (var h in hints)
            {
                var hh = h; var row = UiKit.HBox(q, 34, 6);
                UiKit.Label(row, PartName(h.Key) + ": <b>" + h.Name + "</b>\n" + Tbl.Gray(Loc.T("Ergebnis ", "result ") + (h.Money >= 0 ? "+" : "−") + G.MoneyShort(Math.Abs(h.Money))), 12, -1);
                UiKit.Label(row, Tbl.Green(Pts(h.Q)), 13, 44, TextAnchor.MiddleRight);
                UiKit.Button(row, Loc.T("Übernehmen", "Apply"), () => { _p = hh.To; Rebuild(); }, 104, 26, Loc.T("Ändert deine Planung. Du kannst es im Formular jederzeit zurücknehmen.", "Changes your plan. You can undo it in the form at any time."));
            }

            UiKit.Header(a, Loc.T($"Publikum: {f.ALow:0} – {f.AHigh:0} %", $"Audience: {f.ALow:0} – {f.AHigh:0}%"), "iconFans");
            Reasons(a, f.A, true, f.AMid, game, null);
            if (film)
            {
                UiKit.Header(a, Loc.T("Was Leute ins Kino bringt", "What brings people to cinemas"), "iconCharts");
                Crowd(a, f.Reach);
                UiKit.Para(a, Tbl.Gray(Loc.T($"Dazu zählen vor allem das Budget, die Stärke des Stoffs ({Cinema.StrengthOf(_p):0} von 100) und wie gut der Film ankommt.", $"On top of that the budget, the strength of the material ({Cinema.StrengthOf(_p):0} of 100) and how well the film is received matter most.")), 12);
            }
            else UiKit.Para(a, Tbl.Gray(f.Outlet != "" ? Loc.T("Je beliebter die Serie, desto mehr Zuschauer bringt sie deinem Kanal.", "The more popular the series, the more viewers it brings your channel.") : Loc.T($"Der Verkaufspreis hängt am Budget und daran, wie gut die Serie beim Publikum ankommt. Stars und Stoff bringen bei Serien mehr Zuschauer, aber keinen höheren Preis.", $"The sale price depends on the budget and on how well the series goes down with the audience. For series, stars and material bring more viewers but not a higher price.")), 12);
        }

        // ================================================================== Laufendes Projekt
        internal static bool Waiting(Adaptation a) => State.S.Decisions.Any(d => d.Type == "film_shoot" && d.A == a.Id);

        void ProjView(RectTransform body, Adaptation a)
        {
            bool film = a.Format <= 1; double p = Cinema.Progress(a); int left = Math.Max(0, a.ReleaseWeek - G.Now);
            var f = Cinema.PredictRun(a);
            var top = UiKit.HBox(body, 40, 10);
            UiKit.Button(top, "◀ " + Loc.T("Alle Projekte", "All projects"), () => { _proj = -1; Rebuild(); }, 150, 32);
            UiKit.Label(top, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : "") + Tbl.Gray("  " + (a.Genre >= 0 ? Cinema.GenreName(a.Genre) + " · " : "") + Adaptations.FormatName(a.Format) + " · " + Adaptations.LevelName(a.BudgetLevel)), 16, -1);
            UiKit.Bar(top, (float)p, new Color(0.35f, 0.65f, 0.95f), Cinema.PhaseName(a) + $" · {p * 100:0} %", 260, 22);
            UiKit.Label(top, Loc.T($"Start {G.MonthYear(a.ReleaseWeek)}", $"Release {G.MonthYear(a.ReleaseWeek)}") + "\n" + Tbl.Gray(Loc.T($"noch {left} Wochen", $"{left} weeks left")), 13, 130);

            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            var l = UiKit.ScrollCol(cols, 400, 0); var m = UiKit.ScrollCol(cols, 440, 0); var r = UiKit.ScrollCol(cols);

            // --- links: Stand
            UiKit.Header(l, Loc.T("So läuft es", "How it's going"), "iconInfo");
            if (Waiting(a)) UiKit.Para(l, Tbl.Red(Loc.T("Am Set wartet eine Entscheidung auf dich.", "A decision is waiting for you on set.")), 13);
            if (Cinema.Waits(a)) UiKit.Para(l, Loc.T($"Alles ist gedreht. Der Schnitt beginnt etwa {G.MonthYear(Cinema.CutFrom(a))}, wenn der vorige Teil im Kino ist. Bis dahin belegt dieser Teil keinen Studioplatz.", $"Everything is shot. Editing starts around {G.MonthYear(Cinema.CutFrom(a))}, once the previous part is in cinemas. Until then this part uses no studio slot."), 12);
            Outlook(l, f, film, 190);
            UiKit.Para(l, Tbl.Gray(a.Screens.Count > 0 ? Loc.T("Die Spanne ist nach der Testvorführung deutlich enger.", "The range is much narrower after the test screening.") : p < 0.2 ? Loc.T("Noch ist nichts gedreht. Mit jeder Drehwoche wird die Erwartung genauer.", "Nothing has been shot yet. The outlook gets more precise with every week of shooting.") : Loc.T("Die Erwartung wird mit jeder Woche genauer. Am meisten verrät eine Testvorführung.", "The outlook gets more precise every week. A test screening reveals the most.")), 12);

            SetRows(l, a);
            UiKit.Header(l, Loc.T("Testvorführungen", "Test screenings"), "iconUserReviews");
            bool anim = a.Format == 1 || a.Format == 3;
            string Names(string keys) => string.Join(", ", keys.Split(',').Where(k => k != "").Select(k => k == "dept" ? anim ? Loc.T("Animation", "Animation") : Loc.T("Effekte", "Effects") : k == "script" ? Loc.T("Drehbuch", "Script") : PartName(k)));
            foreach (var s in a.Screens.AsEnumerable().Reverse())
            {
                UiKit.Para(l, "<b>" + G.MonthYear(s.Week) + "</b>  " + Loc.T($"Kritik etwa {s.Q:0} %, Publikum etwa {s.A:0} %", $"critics about {s.Q:0}%, audience about {s.A:0}%") + Tbl.Gray($"  (±{s.Err:0})"), 13);
                if (s.Praise != "") UiKit.Para(l, Tbl.Green(Loc.T("   Gelobt: ", "   Praised: ")) + Names(s.Praise), 12);
                if (s.Blame != "") UiKit.Para(l, Tbl.Red(Loc.T("   Bemängelt: ", "   Criticised: ")) + Names(s.Blame), 12);
            }
            bool can = Cinema.CanTest(a, out string why);
            UiKit.SetInteractable(UiKit.Button(l, Loc.T($"Testpublikum einladen ({G.MoneyShort(Cinema.TestCost(a) * (1 - a.CoShare))})", $"Invite a test audience ({G.MoneyShort(Cinema.TestCost(a) * (1 - a.CoShare))})"), () => Result(Cinema.TestScreening(a), Loc.T("Die Fragebögen sind ausgewertet.", "The questionnaires are in.")), 300, 30, Loc.T("Zeigt recht genau, wo der Film steht und was gefällt oder stört. Nach jeder Vorführung kannst du eine Schwäche beheben.", "Shows quite precisely where the film stands and what people like or dislike. After each screening you can fix one weakness.")), can);
            if (!can) UiKit.Para(l, Tbl.Gray(why), 12);

            UiKit.Header(l, Loc.T("Team", "Team"), "iconPersonal");
            CastLines(l, a);
            UiKit.Header(l, Loc.T("Drehtagebuch", "Production diary"), "iconPress");
            foreach (var s in a.Log.AsEnumerable().Reverse().Take(14)) UiKit.Para(l, Tbl.Gray(s), 12);

            // --- Mitte: Gründe
            UiKit.Header(m, Loc.T("Dein Ergebnis", "Your result"), "iconDollar");
            MoneyTable(m, f, film);
            string Who(string k) => k == "dir" ? Film.TalName(a.Director) : k == "writer" ? Film.TalName(a.Writer) : null;
            if (a.Genre >= 0 || !a.Original)
            {
                UiKit.Header(m, Loc.T("Warum diese Kritik?", "Why these reviews?"), "iconPress");
                Reasons(m, f.Q, false, f.QMid, !a.Original, Who);
                UiKit.Header(m, Loc.T("Warum dieses Publikum?", "Why this audience score?"), "iconFans");
                Reasons(m, f.A, true, f.AMid, !a.Original);
                if (film) { UiKit.Header(m, Loc.T("Was Leute ins Kino bringt", "What brings people to cinemas"), "iconCharts"); Crowd(m, f.Reach); }
            }

            // --- rechts: was noch geht
            UiKit.Header(r, Loc.T("Das kannst du noch ändern", "What you can still change"), "iconOptions");
            UiKit.Para(r, Tbl.Gray(Loc.T("Die Wirkung ist jeweils vorausberechnet, Kosten eingeschlossen.", "Each effect is calculated in advance, costs included.")), 12);
            void TweakRow(Cinema.Tweak t, string block, bool done, Func<string> act)
            {
                var row = UiKit.HBox(r, 46, 8);
                string eff = ""; int shift = 0;
                if (block == null)
                {
                    var e = Cinema.TweakEffect(a, t, f); shift = e.Weeks;
                    var li = new List<string>();
                    if (Math.Abs(e.Q) >= 0.05) li.Add(Loc.T("Kritik ", "critics ") + G.Colored(Pts(e.Q), e.Q));
                    if (Math.Abs(e.A) >= 0.05) li.Add(Loc.T("Publikum ", "audience ") + G.Colored(Pts(e.A), e.A));
                    li.Add(Loc.T("Ergebnis ", "result ") + G.Colored((e.Money >= 0 ? "+" : "−") + G.MoneyShort(Math.Abs(e.Money)), e.Money));
                    if (e.Weeks > 0) li.Add(Loc.T($"Start dann {G.MonthYear(a.ReleaseWeek + e.Weeks)}", $"release then {G.MonthYear(a.ReleaseWeek + e.Weeks)}"));
                    eff = string.Join(" · ", li);
                }
                UiKit.Label(row, (done ? Tbl.Green("✓ " + t.Name) : block != null ? Tbl.Gray(t.Name) : "<b>" + t.Name + "</b>") + "\n" + (block != null ? Tbl.Gray(block) : eff), 12, -1);
                if (block == null) UiKit.Button(row, G.MoneyShort(t.Cost * (1 - a.CoShare)), () => Result(act(), Loc.T("Erledigt.", "Done.")), 110, 30, t.Info + (shift > 0 ? Loc.T($" Der Start verschiebt sich um {shift} Wochen, das kann mehr oder weniger Zuschauer bringen.", $" The release moves by {shift} weeks, which can bring more or fewer viewers.") : t.Weeks > 0 ? Loc.T(" Der Start bleibt, das Zeitfenster hat genug Luft.", " The release stays, the time window has enough slack.") : ""));
                else UiKit.Tooltip(row.gameObject, t.Info);
            }
            foreach (var t in Cinema.Tweaks(a))
            {
                string block = Cinema.TweakBlock(a, t, out bool later), key = t.Key; bool done = a.Tweaks.Contains(key);
                if (block == null || done || later) TweakRow(t, block, done, () => Cinema.DoTweak(a, key));      // zu spät: nicht mehr zeigen
            }

            string noFix = Cinema.FixBlock(a); bool more = a.Screens.Count < Cinema.MaxTests;
            if (a.Genre >= 0 && (noFix == null || a.Fixes.Count > 0 || more && Cinema.Progress(a) < 0.95))
            {
                UiKit.Header(r, Loc.T("Schwächen beheben", "Fix weaknesses"), "iconUserReviews");
                var fixes = Cinema.Fixes(a);
                UiKit.Para(r, Tbl.Gray(a.Screens.Count == 0 ? Loc.T("Nach jeder Testvorführung kannst du eine Schwäche beheben, die das Publikum bemängelt hat.", "After each test screening you can fix one weakness the audience criticised.")
                    : fixes.Count == 0 ? Loc.T("Das Testpublikum hat nichts mehr zu bemängeln.", "The test audience has nothing left to criticise.")
                    : noFix == null ? Loc.T($"Such dir aus, was du verbesserst. Noch möglich: {Cinema.FixesFree(a)}.", $"Pick what to improve. Still possible: {Cinema.FixesFree(a)}.")
                    : more ? Loc.T("Lade noch einmal ein Testpublikum ein, dann kannst du die nächste Schwäche beheben.", "Invite another test audience, then you can fix the next weakness.") : Loc.T("Mehr lässt sich an diesem Film nicht verbessern.", "Nothing more can be improved on this film.")), 12);
                if (a.Fixes.Count > 0) UiKit.Para(r, Tbl.Green(Loc.T("✓ Behoben: ", "✓ Fixed: ")) + Names(string.Join(",", a.Fixes)), 12);
                if (noFix == null) foreach (var t in fixes) { string key = t.Key; TweakRow(t, null, false, () => Cinema.DoFix(a, key)); }
            }

            if (Cinema.CanAddMusic(a) || Cinema.CanAddCameo(a))
            {
                UiKit.Header(r, Loc.T("Nachbesetzen", "Add people"), "iconPersonal");
                if (Cinema.CanAddMusic(a))
                {
                    var row = UiKit.HBox(r, 30, 8);
                    UiKit.Label(row, Loc.T("Filmmusik: ", "Score: ") + (a.Composer >= 0 ? "<b>" + Film.TalName(a.Composer) + "</b>" : Tbl.Red(Loc.T("niemand", "nobody"))), 13, -1);
                    UiKit.Button(row, a.Composer >= 0 ? Loc.T("Austauschen", "Replace") : Loc.T("Verpflichten", "Hire"), () => { ResetPicker(true); _pick = "pmusic"; Rebuild(); }, 130, 28);
                }
                if (Cinema.CanAddCameo(a))
                {
                    var row = UiKit.HBox(r, 30, 8);
                    UiKit.Label(row, Loc.T($"Gastauftritte: {a.Cast.Count(x => x.Kind == 2)} von {Cinema.MaxCameo}", $"Cameos: {a.Cast.Count(x => x.Kind == 2)} of {Cinema.MaxCameo}"), 13, -1);
                    UiKit.Button(row, Loc.T("Gast einladen", "Invite a guest"), () => { ResetPicker(); _pick = "pcameo"; Rebuild(); }, 130, 28);
                }
            }

            UiKit.Header(r, Loc.T("Start & Werbung", "Release & marketing"), "iconMarketing");
            if (film)
            {
                double comp = Film.CompetitionAt(a.ReleaseWeek, a.Id);
                UiKit.Para(r, comp > 0 ? Loc.T($"In deiner Startwoche laufen Filme mit etwa {G.MoneyShort(comp)} an. Das kostet dich Zuschauer.", $"Films worth about {G.MoneyShort(comp)} open in your release week. That costs you viewers.") : Loc.T("In deiner Startwoche ist keine Konkurrenz angekündigt.", "No competition is announced for your release week."), 12);
            }
            WindowState(r, a);
            DateAction(UiKit.HBox(r, 32, 8), a);
            if (Cinema.CanMarket(a))
                DropRow(r, Loc.T("Kinowerbung", "Film marketing"), Enumerable.Range(0, 5).Select(i =>
                {
                    var x = a.Shallow(); x.Mkt = i; double d = i == a.Mkt ? 0 : Cinema.PredictRun(x).PMid - f.PMid;
                    return Cinema.MktName(i) + Tbl.Gray("  " + G.MoneyShort(a.Budget * Cinema.MktPct(i) * (1 - a.CoShare)) + (i == a.Mkt ? "" : Loc.T(", Ergebnis ", ", result ") + (d >= 0 ? "+" : "−") + G.MoneyShort(Math.Abs(d))));
                }).ToList(), a.Mkt, v => Result(Cinema.SetMarketing(a, v), Loc.T("Werbung geändert. Bezahlt wird zum Start.", "Marketing changed. You pay at release.")), 110, 330);
            if (a.Fest != "") UiKit.Para(r, Tbl.Green(Loc.T("Eingereicht bei: ", "Submitted to: ") + (Cinema.Fests.FirstOrDefault(x => x.Key == a.Fest)?.Name ?? a.Fest)), 13);
            else
            {
                var fests = Cinema.FestsFor(a).ToList();
                if (fests.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Beim Festival einreichen …", "Submit to a festival …") };
                    opts.AddRange(fests.Select(x => $"{x.Name} ({G.MonthYear(Cinema.FestWeek(x))}, {G.MoneyShort(Cinema.FestCost(x))})"));
                    UiKit.Dropdown(UiKit.HBox(r, 32, 8), opts, 0, v => { if (v > 0) Result(Cinema.Submit(a, fests[v - 1]), Loc.T("Film eingereicht.", "Film submitted.")); }, 330);
                }
            }
            CampaignAction(UiKit.HBox(r, 32, 8), a);
            TieInAction(UiKit.HBox(r, 32, 8), a);

            UiKit.Space(r, -1, 8);
            var after = new List<Adaptation> { a }; after.AddRange(Cinema.NextParts(a)); double gone = after.Sum(x => x.Spent), saved = after.Sum(Cinema.StillDue);
            Confirm(r, "abandon" + a.Id, Loc.T("Produktion einstellen", "Shelve the production"), () => { string e = Cinema.Abandon(a); if (e == null) _proj = -1; Result(e, Loc.T("Produktion eingestellt.", "Production shelved.")); }, 260, 28,
                Loc.T($"Die ausgegebenen {G.MoneyShort(gone)} sind verloren, aber {G.MoneyShort(saved)} musst du nicht mehr zahlen. Dein Ruf leidet etwas.", $"The {G.MoneyShort(gone)} already spent are lost, but you won't have to pay another {G.MoneyShort(saved)}. Your reputation suffers a little.") + (after.Count > 1 ? Loc.T(" Auch alle Teile danach entfallen.", " All parts after it are dropped too.") : ""));
        }

        /// <summary>Musik oder Gast für ein laufendes Projekt aussuchen.</summary>
        void ProjPick(RectTransform body, RectTransform top)
        {
            var a = Adaptations.Get(_proj);
            if (a == null || a.Status != 1) { _pick = ""; _proj = -1; UiKit.NoEntry(body, Loc.T("Das Projekt ist schon fertig.", "The project is already finished.")); return; }
            bool anim = a.Format == 1 || a.Format == 3, music = _pick == "pmusic"; double k = a.Format >= 2 ? 0.6 : 1;
            UiKit.Label(top, "<b>" + (music ? Loc.T($"Filmmusik für „{a.Title}“", $"Score for \"{a.Title}\"") : Loc.T($"Gastauftritt in „{a.Title}“", $"Cameo in \"{a.Title}\"")) + "</b>", 15);
            TalentList(body, music ? 3 : 2, a.Genre, anim, t => (music ? Cinema.FeeOf(t.Id, -1) : Cinema.FeeOf(t.Id, 2, anim)) * k, Loc.T("Gage", "Fee"), (r, t) =>
            {
                if (music ? a.Composer == t.Id : a.Cast.Any(x => x.Id == t.Id)) { UiKit.Label(r, Tbl.Green(Loc.T("dabei", "on board")), 12, 110); return; }
                UiKit.Button(r, Loc.T("Verpflichten", "Hire"), () => { string e = music ? Cinema.SetComposer(a, t) : Cinema.AddCameo(a, t); if (e == null) _pick = ""; Result(e, Loc.T($"{t.Name} ist dabei.", $"{t.Name} is on board.")); }, 110, 24);
            });
        }
    }
}
