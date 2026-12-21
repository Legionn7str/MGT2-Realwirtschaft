using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    public partial class CineWindow
    {
        // ================================================================== Produktionen
        static double Profit(Adaptation a) => a.Income - a.Spent;

        void ProdTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            var prod = M.Adaptations.Where(a => a.Own && a.Status == 1).OrderBy(a => a.ReleaseWeek).ToList();
            UiKit.Header(c, Loc.T($"In Arbeit ({prod.Count})", $"In the works ({prod.Count})"), "iconMoCap1");
            if (prod.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade dreht niemand. Plane im Reiter „Neuer Film“ den nächsten Hit.", "Nobody is shooting. Plan the next hit in the \"New film\" tab."));
            foreach (var a in prod)
            {
                var r = UiKit.Row(c, 46, null, false, Tip(a));
                string sub = (a.Genre >= 0 ? Cinema.GenreName(a.Genre) + " · " : "") + Adaptations.FormatName(a.Format) + " · " + Adaptations.LevelName(a.BudgetLevel) + " · " + G.MoneyShort(a.Budget) + (a.CoShare > 0 ? " · " + G.Pct(a.CoShare, 0) + " " + a.CoName : "");
                UiKit.Label(r, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : "") + "\n" + Tbl.Gray(sub), 13, 400);
                double p = Cinema.Progress(a);
                UiKit.Bar(r, (float)p, new Color(0.35f, 0.65f, 0.95f), Cinema.PhaseName(p), 190, 20);
                UiKit.Label(r, Loc.T($"Start {G.MonthYear(a.ReleaseWeek)}", $"Release {G.MonthYear(a.ReleaseWeek)}") + "\n" + Tbl.Gray(Loc.T($"noch {Math.Max(0, a.ReleaseWeek - G.Now)} Wochen", $"{Math.Max(0, a.ReleaseWeek - G.Now)} weeks left")), 13, 140);
                UiKit.Label(r, Tbl.Gray(Adaptations.TeamLine(a)), 12, -1);
                var act = UiKit.HBox(c, 32, 8);
                UiKit.Label(act, "", 12, 12);
                ProjectActions(act, a);
                if (a.Fest != "") UiKit.Label(act, Tbl.Green(Loc.T("eingereicht: ", "submitted: ") + (Cinema.Fests.FirstOrDefault(f => f.Key == a.Fest)?.Name ?? a.Fest)), 13, 200);
                else
                {
                    var fests = Cinema.FestsFor(a).ToList();
                    if (fests.Count > 0)
                    {
                        var opts = new List<string> { Loc.T("Festival …", "Festival …") };
                        opts.AddRange(fests.Select(f => $"{f.Name} ({G.MonthYear(Cinema.FestWeek(f))}, {G.MoneyShort(Cinema.FestCost(f))})"));
                        UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Cinema.Submit(a, fests[v - 1]), Loc.T("Film eingereicht.", "Film submitted.")); }, 260);
                    }
                }
            }

            var run = M.Adaptations.Where(a => a.Own && a.Status == 2 && a.InRun).ToList();
            if (run.Count > 0)
            {
                UiKit.Header(c, Loc.T($"Läuft gerade ({run.Count})", $"Running now ({run.Count})"), "iconCharts");
                foreach (var a in run)
                {
                    var r = UiKit.Row(c, 40, null, true, Tip(a));
                    UiKit.Label(r, "<b>" + a.Title + "</b>\n" + Tbl.Gray(a.Format <= 1 ? Loc.T($"Kinowoche {a.RunWeek + 1}, Platz {Film.Rank(a.Id)}", $"cinema week {a.RunWeek + 1}, #{Film.Rank(a.Id)}") : a.SoldTo), 13, 360);
                    UiKit.Label(r, Loc.T($"Kritik {a.Quality:0} %\nPublikum {a.Audience:0} %", $"Critics {a.Quality:0}%\nAudience {a.Audience:0}%"), 13, 120);
                    UiKit.Label(r, a.Format <= 1 ? G.MoneyShort(a.Gross) + Tbl.Gray(Loc.T(" eingespielt\n", " grossed\n")) + G.MoneyShort(a.WeekGross) + Tbl.Gray(Loc.T(" diese Woche", " this week")) : G.Num(a.Viewers) + Loc.T(" Std. gesehen", " h watched"), 13, 200);
                    UiKit.Label(r, Tbl.Gray(RegionLine(a)), 12, 330);
                    UiKit.Label(r, G.Colored(G.MoneyShort(Profit(a)), Profit(a)) + Tbl.Gray(Loc.T(" bisher", " so far")), 13, -1);
                }
            }

            var done = M.Adaptations.Where(a => a.Own && a.Status == 2 && !a.InRun).OrderByDescending(a => a.ReleaseWeek).ToList();
            UiKit.Header(c, Loc.T($"Fertig ({done.Count})", $"Finished ({done.Count})"), "iconMadGamesAwards");
            if (done.Count == 0) UiKit.NoEntry(c, Loc.T("Noch kein eigener Film erschienen.", "No own film released yet."));
            else Tbl.Head(c, Loc.T("Titel", "Title"), 320, Loc.T("Start", "Release"), 90, Loc.T("Kritik/Publikum", "Critics/audience"), 110, Loc.T("Einspiel / Budget", "Gross / budget"), 180, Loc.T("Ergebnis", "Result"), 100);
            foreach (var a in done.Take(40))
            {
                var r = UiKit.Row(c, 28, null, false, Tip(a) + (a.Region != null ? "\n" + RegionLine(a) : ""));
                string tags = (a.Cult ? Tbl.Green(Loc.T(" · Kult", " · cult")) : "") + (a.FestWin ? Tbl.Green(Loc.T(" · Festivalsieger", " · festival winner")) : "") + (a.TeamUp.Count > 0 ? Tbl.Gray(Loc.T(" · Teamfilm", " · team film")) : "");
                Tbl.Cell(r, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (St. {a.Season})", $" (S{a.Season})") : "") + tags, 320);
                Tbl.Cell(r, G.MonthYear(a.ReleaseWeek), 90);
                Tbl.Cell(r, a.Quality >= 0 ? $"{a.Quality:0} / {a.Audience:0} %" : "–", 110);
                Tbl.Cell(r, a.Format <= 1 ? G.MoneyShort(a.Gross) + Tbl.Gray(" / " + G.MoneyShort(a.Budget)) : G.Num(a.Viewers) + Loc.T(" Std.", " h"), 180);
                Tbl.Cell(r, G.Colored(G.MoneyShort(Profit(a)), Profit(a)), 100);
                if (a.Original && Cinema.Brand(a.BrandId) != null) UiKit.Button(r, Loc.T("Fortsetzung", "Sequel"), () => Plan(3, a.BrandId), 110, 24);
                else if (!a.Original) UiKit.Button(r, Loc.T("Fortsetzung", "Sequel"), () => Plan(0, a.IpGameId), 110, 24);
                if (Cinema.CanCampaign(a))
                {
                    UiKit.Button(r, Loc.T($"Preiskampagne ({G.MoneyShort(Cinema.AwardCost(0))})", $"Awards push ({G.MoneyShort(Cinema.AwardCost(0))})"), () => Result(Cinema.AwardCampaign(a, 0), Loc.T("Kampagne läuft.", "Campaign running.")), 200, 24, Loc.T("Vorführungen und Anzeigen für die Jurys: bessere Chancen bei allen Preisen der laufenden Saison.", "Screenings and ads for the juries: better odds at all awards this season."));
                    UiKit.Button(r, Loc.T($"Groß ({G.MoneyShort(Cinema.AwardCost(1))})", $"Big ({G.MoneyShort(Cinema.AwardCost(1))})"), () => Result(Cinema.AwardCampaign(a, 1), Loc.T("Kampagne läuft.", "Campaign running.")), 130, 24);
                }
            }
            if (C.Log.Count > 0) { UiKit.Header(c, Loc.T("Studiotagebuch", "Studio diary"), "iconPress"); foreach (var s in C.Log.AsEnumerable().Reverse().Take(12)) UiKit.Label(c, Tbl.Gray(s), 12); }
        }

        static string RegionLine(Adaptation a) => a.Region == null ? "" : string.Join(" · ", Enumerable.Range(0, Math.Min(5, a.Region.Length)).Where(i => a.Region[i] > 0.004).Select(i => $"{Cinema.RegName(i)} {G.MoneyShort(a.Gross * a.Region[i])}"));

        // ================================================================== Filmrechte
        string _rSearch = ""; int _rKind = -1, _rPage;

        static string RightText(RealFilms.Prop p)
        {
            var r = Cinema.RightOf(p.Key);
            return r == null ? Cinema.PublicDomain(p) ? Loc.T("gemeinfrei", "public domain") : "–" : r.Forever ? Loc.T("für immer", "for good") : Loc.T($"noch {r.Films} Film(e) bis {G.MonthYear(r.UntilWeek)}", $"{r.Films} film(s) left until {G.MonthYear(r.UntilWeek)}");
        }
        /// <summary>Echte Kinofilme, die nicht kommen, solange du die Rechte hast.</summary>
        static List<string> Blocked(string key) => RealFilms.Films.Where(f => f.Prop == key && f.Week > G.Now + 2 && !F.Upcoming.Any(u => u.Title == f.Title)).Select(f => f.Title).ToList();

        void RightsTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            UiKit.Para(c, Loc.T("Kaufe Marken wie Marvel, Der Herr der Ringe oder Star Wars – für drei Filme oder für immer, bis du sie verkaufst. Die Spielerechte sind immer dabei. Solange du die Rechte hast, kommen die echten Filme dazu nicht ins Kino.",
                "Buy brands such as Marvel, The Lord of the Rings or Star Wars – for three films or for good until you sell them. Game rights are always included. While you hold the rights, the real films won't come to cinemas."), 13);

            var mine = Cinema.MyProps().Where(p => !Cinema.PublicDomain(p)).ToList();
            UiKit.Header(c, Loc.T($"Deine Rechte ({mine.Count})", $"Your rights ({mine.Count})"), "iconLizenzBuch");
            if (mine.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine. Gemeinfreie Klassiker wie Dracula oder Robin Hood darfst du immer verfilmen.", "None yet. Public-domain classics such as Dracula or Robin Hood are always free to film.")), 12);
            var games = Cinema.LinkCandidates().ToList();
            foreach (var p in mine)
            {
                var rt = Cinema.RightOf(p.Key); var b = Cinema.BrandByProp(p.Key); var bl = Blocked(p.Key);
                var r = UiKit.Row(c, 32, null, true, bl.Count > 0 ? Loc.T("Kommen nicht ins Kino, solange du die Rechte hast:\n", "Won't come to cinemas while you hold the rights:\n") + string.Join("\n", bl.Take(14)) + (bl.Count > 14 ? "\n…" : "") : null);
                UiKit.Label(r, "<b>" + p.Name + "</b>", 13, 220);
                Tbl.Cell(r, RightText(p), 180);
                Tbl.Cell(r, Loc.T($"Stärke {b?.Strength ?? p.Strength:0} · {b?.Entries ?? 0} Film(e)", $"strength {b?.Strength ?? p.Strength:0} · {b?.Entries ?? 0} film(s)"), 160);
                Tbl.Cell(r, Tbl.Gray(Loc.T($"{bl.Count} echte entfallen", $"{bl.Count} real ones blocked")), 120);
                UiKit.SetInteractable(UiKit.Button(r, Loc.T("Film drehen", "Make a film"), () => { if (b != null && b.Entries > 0) Plan(3, b.Id); else Plan(2, -1, p.Key); }, 110, 26), Cinema.CanFilm(p.Key, 1));
                if (b != null) GameLink(r, b, games);
                if (!rt.Forever) Confirm(r, "ever" + p.Key, Loc.T($"Für immer ({G.MoneyShort(Cinema.ForeverPrice(p) - rt.Paid * 0.5)})", $"For good ({G.MoneyShort(Cinema.ForeverPrice(p) - rt.Paid * 0.5)})"), () => Result(Cinema.BuyProp(p, true), Loc.T("Die Marke gehört dir.", "The brand is yours.")), 170);
                else Confirm(r, "sell" + p.Key, Loc.T($"Verkaufen ({G.MoneyShort(Cinema.PropSale(p.Key))})", $"Sell ({G.MoneyShort(Cinema.PropSale(p.Key))})"), () => Result(Cinema.SellProp(p.Key), Loc.T("Rechte verkauft.", "Rights sold.")), 170);
            }

            var bundles = RealFilms.Bundles.Select(b => new { b, parts = Cinema.BundleParts(b) }).Where(x => x.parts.Count > 0).ToList();
            if (bundles.Count > 0) UiKit.Header(c, Loc.T("Komplettpakete (für immer, mit Rabatt)", "Complete packages (for good, discounted)"), "iconIP_Buy");
            foreach (var x in bundles)
            {
                var r = UiKit.Row(c, 32, null, false, string.Join("\n", x.parts.Select(p => p.Name)));
                UiKit.Label(r, "<b>" + x.b.Name + "</b>", 13, 520);
                Tbl.Cell(r, Loc.T($"{x.parts.Count} Marke(n)", $"{x.parts.Count} brand(s)") + (x.b.UniDe != null ? Loc.T(" + fertiges Universum", " + ready-made universe") : ""), 240);
                Tbl.Cell(r, Tbl.Gray(Loc.T($"{x.parts.Sum(p => Blocked(p.Key).Count)} echte Filme entfallen", $"{x.parts.Sum(p => Blocked(p.Key).Count)} real films blocked")), 180);
                Confirm(r, "bund" + x.b.Key, Loc.T($"Kaufen ({G.MoneyShort(Cinema.BundlePrice(x.b))})", $"Buy ({G.MoneyShort(Cinema.BundlePrice(x.b))})"), () => Result(Cinema.BuyBundle(x.b), Loc.T("Das ganze Paket gehört dir!", "The whole package is yours!")), 220);
            }

            UiKit.Header(c, Loc.T("Rechtemarkt", "Rights market"), "iconIP");
            var bar = UiKit.HBox(c, 32, 10);
            UiKit.Input(bar, _rSearch, v => { _rSearch = v ?? ""; _rPage = 0; Rebuild(); }, 240, 30, Loc.T("Suchen …", "Search …"));
            var kinds = new[] { -1, 0, 1, 2, 3, 4, 7 }.ToList();
            UiKit.Dropdown(bar, kinds.Select(k => k < 0 ? Loc.T("alle Arten", "all types") : RealFilms.KindName(k)).ToList(), Math.Max(0, kinds.IndexOf(_rKind)), v => { _rKind = kinds[v]; _rPage = 0; Rebuild(); }, 200);
            int key = SortKey("rights", 4, out bool desc);
            var src = Cinema.PropMarket().Where(p => (_rKind < 0 || p.Kind == _rKind) && (_rSearch.Trim() == "" || p.De.IndexOf(_rSearch.Trim(), StringComparison.OrdinalIgnoreCase) >= 0 || p.En.IndexOf(_rSearch.Trim(), StringComparison.OrdinalIgnoreCase) >= 0));
            var l = (key == 1 ? Order(src, p => p.Name, !desc) : key == 3 ? Order(src, p => Cinema.GenreName(p.Genre), !desc) : Order(src, p => key == 5 ? (Cinema.OnlyForever(p) ? -1 : Cinema.PropPrice(p)) : key == 6 ? Cinema.ForeverPrice(p) : key == 7 ? Blocked(p.Key).Count : p.Strength, desc)).ToList();
            const int per = 25; int pages = Math.Max(1, (l.Count + per - 1) / per); _rPage = G.Clamp(_rPage, 0, pages - 1);
            UiKit.Space(bar, -1, -1, 1);
            UiKit.SetInteractable(UiKit.Button(bar, "◀", () => { _rPage--; Rebuild(); }, 40, 28), _rPage > 0);
            UiKit.Label(bar, $"{_rPage + 1}/{pages}", 13, 50, TextAnchor.MiddleCenter);
            UiKit.SetInteractable(UiKit.Button(bar, "▶", () => { _rPage++; Rebuild(); }, 40, 28), _rPage < pages - 1);
            var head = UiKit.HBox(c, 24, 8, TextAnchor.MiddleLeft, 8);
            SortHead(head, Loc.T("Marke", "Brand"), 260, "rights", 1);
            UiKit.Label(head, "<b>" + Loc.T("Art", "Type") + "</b>", 13, 110);
            SortHead(head, "Genre", 130, "rights", 3);
            SortHead(head, Loc.T("Stärke", "Strength"), 80, "rights", 4);
            SortHead(head, Loc.T("Echte Filme", "Real films"), 100, "rights", 7);
            SortHead(head, Loc.T("Drei Filme", "Three films"), 190, "rights", 5);
            SortHead(head, Loc.T("Für immer", "For good"), 200, "rights", 6);
            if (l.Count == 0) UiKit.NoEntry(c, Loc.T("Nichts gefunden.", "Nothing found."));
            foreach (var p in l.Skip(_rPage * per).Take(per))
            {
                var bl = Blocked(p.Key);
                var r = UiKit.Row(c, 28, null, false, bl.Count > 0 ? Loc.T("Diese Filme kommen dann nicht mehr:\n", "These films won't come any more:\n") + string.Join("\n", bl.Take(14)) + (bl.Count > 14 ? "\n…" : "") : null);
                UiKit.Label(r, "<b>" + p.Name + "</b>", 13, 260);
                Tbl.Cell(r, RealFilms.KindName(p.Kind), 110);
                Tbl.Cell(r, Cinema.GenreName(p.Genre), 130);
                Tbl.Cell(r, $"{p.Strength:0}", 80);
                Tbl.Cell(r, bl.Count > 0 ? bl.Count.ToString() : "–", 100);
                if (Cinema.OnlyForever(p)) Tbl.Cell(r, Tbl.Gray(p.To == 0 ? Loc.T("nur komplett", "outright only") : Loc.T("an ein Studio vergeben", "taken by a studio")), 190);
                else Confirm(r, "b3" + p.Key, G.MoneyShort(Cinema.PropPrice(p)) + Loc.T($" + {p.Royalty * 100:0.#} %", $" + {p.Royalty * 100:0.#}%"), () => Result(Cinema.BuyProp(p, false), Loc.T("Rechte gesichert.", "Rights secured.")), 190, 24, Loc.T("Drei Filme innerhalb von acht Jahren, der Rechteinhaber bekommt einen Anteil der Kinokasse. Jeder Film verlängert die Frist.", "Three films within eight years, the owner gets a share of the box office. Each film extends the term."));
                Confirm(r, "bf" + p.Key, G.MoneyShort(Cinema.ForeverPrice(p)), () => Result(Cinema.BuyProp(p, true), Loc.T("Die Marke gehört dir.", "The brand is yours.")), 200, 24, Loc.T("Alle Film- und Spielerechte ohne Beteiligung, bis du sie verkaufst.", "All film and game rights without a share, until you sell them."));
            }
        }

        void GameLink(Transform r, FilmBrand b, List<gameScript> games)
        {
            string n = b.Games.Count > 0 ? Loc.T($" ({b.Games.Count})", $" ({b.Games.Count})") : "";
            if (games.Count == 0) { Tbl.Cell(r, Tbl.Gray(Loc.T("Spiel: keins in Entwicklung", "game: none in development") + n), 190); return; }
            var opts = new List<string> { Loc.T("Spiel dazu …", "Make a game …") + n }; opts.AddRange(games.Select(g => g.GetNameSimple()));
            UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(Cinema.LinkGame(b, games[v - 1]), Loc.T("Das Spiel trägt jetzt die Marke.", "The game now carries the brand.")); }, 190, 26);
        }

        // ================================================================== Stoffe & Marken
        string _uniName = "";

        void ScriptTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            var my = Cinema.MyScripts().ToList();
            UiKit.Header(c, Loc.T($"Deine Drehbücher ({my.Count})", $"Your scripts ({my.Count})"), "iconNewAufgaben");
            foreach (var s in my) ScriptRow(c, s);
            var com = UiKit.HBox(c, 32, 8);
            UiKit.Label(com, Loc.T("In Auftrag geben", "Commission one"), 14, 150);
            UiKit.Input(com, _comTitle, v => _comTitle = v ?? "", 280, 30, Loc.T("eigener Titel (optional)", "own title (optional)"));
            UiKit.Dropdown(com, Enumerable.Range(0, Cinema.Genres.Length).Select(g => Cinema.GenreName(g) + PopText(g)).ToList(), _comGenre, v => _comGenre = v, 260);
            UiKit.Button(com, Loc.T("Autor wählen", "Choose a writer"), () => OpenPick("commission"), 170, 30);

            var mk = Cinema.MarketScripts().ToList();
            UiKit.Header(c, Loc.T($"Auf dem Markt ({mk.Count})", $"On the market ({mk.Count})"), "iconMarketAnalyse");
            if (mk.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Neue Drehbücher kommen jeden Monat.", "New scripts arrive every month.")), 12);
            foreach (var s in mk) ScriptRow(c, s);

            var br = Cinema.C.Brands.Where(b => b.Entries > 0 || b.PropKey != "" && Cinema.HasProp(b.PropKey)).OrderByDescending(b => b.Strength).ToList();
            UiKit.Header(c, Loc.T($"Deine Filmmarken ({br.Count})", $"Your film brands ({br.Count})"), "iconIP");
            if (br.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Jeder Film nach Drehbuch oder Filmrechten begründet eine Marke – für Fortsetzungen, Universen, Teamfilme und Spiele.", "Every film based on a script or film rights creates a brand – for sequels, universes, team films and games.")), 12);
            var games = Cinema.LinkCandidates().ToList();
            foreach (var b in br)
            {
                var u = Cinema.UniverseOfBrand(b.Id);
                var r = UiKit.Row(c, 32, null, false, (b.Stars.Count > 0 ? Loc.T("Stammbesetzung: ", "Regular cast: ") + string.Join(", ", b.Stars.Select(Film.TalName)) + "\n" : "") + (b.Games.Count > 0 ? Loc.T("Spiele: ", "Games: ") + string.Join(", ", b.Games.Select(i => { var g = G.Game(i); return g ? g.GetNameSimple() : "?"; })) : Loc.T("Noch kein Spiel zur Marke", "No game for the brand yet")));
                UiKit.Label(r, "<b>" + b.Name + "</b>" + Tbl.Gray(" · " + Cinema.GenreName(b.Genre)), 13, 300);
                UiKit.Bar(r, (float)(b.Strength / 100), UiKit.ValueColor(b.Strength / 100), Loc.T($"Stärke {b.Strength:0}", $"strength {b.Strength:0}"), 130, 18);
                Tbl.Cell(r, Loc.T($"{b.Entries} Film(e) · {G.MoneyShort(b.Gross)}", $"{b.Entries} film(s) · {G.MoneyShort(b.Gross)}"), 150);
                Tbl.Cell(r, b.Fatigue > 15 ? Tbl.Red(Loc.T($"Ermüdung {b.Fatigue:0}", $"fatigue {b.Fatigue:0}")) : Tbl.Gray(u?.Name ?? ""), 150);
                if (b.Entries > 0) UiKit.Button(r, Loc.T("Fortsetzung", "Sequel"), () => Plan(3, b.Id), 110, 26);
                GameLink(r, b, games);
                if (u == null && F.Universes.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Zum Universum …", "Add to universe …") }; opts.AddRange(F.Universes.Select(x => x.Name));
                    UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(Cinema.AddBrandToUniverse(F.Universes[v - 1], b), Loc.T("Marke hinzugefügt.", "Brand added.")); }, 180, 26);
                }
            }

            UiKit.Header(c, Loc.T("Filmuniversen", "Film universes"), "iconMMOWorld");
            foreach (var u in F.Universes)
            {
                var r = UiKit.Row(c, 40);
                var names = u.Ips.Select(i => { var g = G.Game(i); return g ? g.GetIpName() : "?"; }).Concat((u.Brands ?? new List<int>()).Select(i => Cinema.Brand(i)?.Name ?? "?")).ToList();
                UiKit.Label(r, "<b>" + u.Name + "</b>\n" + Tbl.Gray(string.Join(", ", names.Take(12)) + (names.Count > 12 ? " …" : "")), 13, 800);
                UiKit.Label(r, Loc.T($"Vorfreude {u.Hype:0} · Ermüdung {u.Fatigue:0}\n{u.Entries} Teil(e)", $"hype {u.Hype:0} · fatigue {u.Fatigue:0}\n{u.Entries} entr(ies)"), 13, -1);
            }
            var fb = br.Where(b => Cinema.UniverseOfBrand(b.Id) == null).ToList();
            if (fb.Count > 0)
            {
                var row = UiKit.HBox(c, 32, 8);
                UiKit.Label(row, Loc.T("Neues Universum", "New universe"), 14, 150);
                UiKit.Input(row, _uniName, v => _uniName = v ?? "", 260, 30, Loc.T("Name", "Name"));
                var opts = new List<string> { Loc.T("Anlegen mit …", "Create with …") }; opts.AddRange(fb.Select(b => b.Name));
                UiKit.Dropdown(row, opts, 0, v => { if (v > 0) { string e = Cinema.CreateUniverse(_uniName, fb[v - 1]); if (e == null) _uniName = ""; Result(e, Loc.T("Universum angelegt.", "Universe created.")); } }, 260);
            }
        }

        void ScriptRow(Transform c, Screenplay s)
        {
            bool ready = s.DueWeek <= G.Now;
            var r = UiKit.Row(c, 40);
            UiKit.Label(r, "<b>" + s.Title + "</b>" + (s.WriterId >= 0 ? Tbl.Gray(Loc.T(" von ", " by ") + Film.TalName(s.WriterId)) : "") + "\n" + Tbl.Gray(Cinema.Logline(s)), 13, 590);
            UiKit.Label(r, Cinema.GenreName(s.Genre) + PopText(s.Genre), 13, 190);
            UiKit.Label(r, ready ? Loc.T($"Qualität {s.Quality:0}\nPublikumsnähe {s.Commercial:0}", $"Quality {s.Quality:0}\nAppeal {s.Commercial:0}") : Tbl.Gray(Loc.T($"wird geschrieben\nfertig {G.DateOf(s.DueWeek)}", $"being written\ndone {G.DateOf(s.DueWeek)}")), 13, 160);
            if (!s.Owned) { UiKit.Button(r, Loc.T($"Kaufen ({G.MoneyShort(s.Price)})", $"Buy ({G.MoneyShort(s.Price)})"), () => Result(Cinema.BuyScript(s), Loc.T("Drehbuch gekauft.", "Script bought.")), 170, 28); return; }
            if (!ready) return;
            UiKit.Button(r, Loc.T("Verfilmen", "Film it"), () => Plan(1, s.Id), 100, 28);
            UiKit.SetInteractable(UiKit.Button(r, Loc.T($"Überarbeiten ({G.MoneyShort(Cinema.PolishCost(s))})", $"Polish ({G.MoneyShort(Cinema.PolishCost(s))})"), () => Result(Cinema.Polish(s), Loc.T("Drehbuch überarbeitet.", "Script polished.")), 180, 28, Loc.T("Höchstens dreimal, jedes Mal etwas besser.", "Three times at most, a bit better each time.")), s.Polishes < 3);
        }

        // ================================================================== Talente & Verträge
        int _role = 2;
        static readonly int[] Roles = { 2, 0, 1, 3, 4 };
        void TalentTab(RectTransform body)
        {
            var top = UiKit.HBox(body, 32, 8);
            UiKit.Label(top, Loc.T("Bereich", "Role"), 14, 70);
            UiKit.Dropdown(top, Roles.Select(x => Film.RoleName(x) + Tbl.Gray($"  ({Film.Pool(x).Count()})")).ToList(), Array.IndexOf(Roles, _role), v => { _role = Roles[v]; ResetPicker(); Rebuild(); }, 240);
            UiKit.Label(top, Tbl.Gray(Loc.T("Echte Filmleute kommen ab ihrem Karrierestart dazu, ab 2026 altert niemand mehr. Verträge: 22 % günstiger, Gage eingefroren.", "Real film people join from the start of their career; from 2026 nobody ages. Contracts: 22% cheaper, fee frozen.")), 12);
            TalentList(body, _role, -1, false, Film.Fee, Loc.T("Gage", "Fee"), (r, t) =>
            {
                if (Cinema.DealOf(t.Id) != null) return;
                foreach (int n in new[] { 3, 5 })
                {
                    int nn = n;
                    UiKit.Button(r, Loc.T($"{n} Filme", $"{n} films"), () => Result(Cinema.SignDeal(t, nn), Loc.T("Vertrag unterschrieben.", "Contract signed.")), 74, 24, Loc.T($"Sofort {G.MoneyShort(Cinema.DealRetainer(t, n))}, danach {G.MoneyShort(Cinema.DealFee(t))} je Film.", $"{G.MoneyShort(Cinema.DealRetainer(t, n))} now, then {G.MoneyShort(Cinema.DealFee(t))} per film."));
                }
            });
            UiKit.Para(body, Tbl.Gray(Loc.T("Können und Bekanntheit sind Spielwerte, keine Urteile über die Personen.", "Skill and fame are game values, not judgements of the people.")), 12);
        }

        // ================================================================== Bibliothek
        void LibTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            UiKit.Header(c, Loc.T("Deine Filmbibliothek", "Your film library"), "iconArchiv");
            UiKit.KV(c, Loc.T("Titel", "Titles"), Cinema.LibraryTitles().ToString(), 240);
            UiKit.KV(c, Loc.T("Einnahmen im Jahr", "Income a year"), G.MoneyShort(Cinema.LibraryIncome()) + Tbl.Gray(Loc.T($"  (dieses Jahr {G.MoneyShort(C.LibYear)}, gesamt {G.MoneyShort(C.LibTotal)})", $"  (this year {G.MoneyShort(C.LibYear)}, total {G.MoneyShort(C.LibTotal)})")), 240);
            UiKit.KV(c, Loc.T("Geschätzter Wert", "Estimated value"), G.MoneyShort(Cinema.LibraryValue()), 240);
            if (Cinema.Licensed) UiKit.Para(c, Loc.T($"Bis {G.MonthYear(C.LibLicUntil)} exklusiv an {C.LibLicTo} vergeben.", $"Exclusively licensed to {C.LibLicTo} until {G.MonthYear(C.LibLicUntil)}."), 13);
            else if (Cinema.LibLicenceOffer() >= 1000)
            {
                var row = UiKit.HBox(c, 32, 8);
                Confirm(row, "liblic", Loc.T($"Drei Jahre exklusiv vergeben: {G.MoneyShort(Cinema.LibLicenceOffer())} sofort", $"Licence for three years: {G.MoneyShort(Cinema.LibLicenceOffer())} now"), () => Result(Cinema.LicenseLibrary(), Loc.T("Bibliothek vergeben.", "Library licensed.")), 440, 30, Loc.T("Geld sofort, dafür drei Jahre keine laufenden Einnahmen – und eigene Sender und Streamingdienste dürfen die Filme so lange nicht zeigen.", "Cash now, but no running income for three years – and your own channel and streaming service can't show the films meanwhile."));
            }
            var own = M.Adaptations.Where(a => Cinema.LibIncome(a) > 0).OrderByDescending(Cinema.LibIncome).ToList();
            if (own.Count > 0)
            {
                Tbl.Head(c, Loc.T("Eigene Titel", "Own titles"), 380, Loc.T("Start", "Release"), 100, Loc.T("Publikum", "Audience"), 80, Loc.T("Pro Jahr", "Per year"), 100, Loc.T("Bisher", "So far"), 100);
                foreach (var a in own.Take(40))
                {
                    var r = Tbl.Row(c);
                    Tbl.Cell(r, "<b>" + a.Title + "</b>" + (a.Cult ? Tbl.Green(Loc.T(" · Kult", " · cult")) : ""), 380);
                    Tbl.Cell(r, G.MonthYear(a.ReleaseWeek), 100); Tbl.Cell(r, $"{a.Audience:0} %", 80);
                    Tbl.Cell(r, G.MoneyShort(Cinema.LibIncome(a)), 100); Tbl.Cell(r, G.MoneyShort(a.LibIncome), 100);
                    if (Cinema.CanReissue(a, out _)) UiKit.Button(r, Cinema.ReissueName() + $" ({G.MoneyShort(Cinema.ReissueCost(a))})", () => Result(Cinema.Reissue(a), Loc.T("Wieder im Kino!", "Back in cinemas!")), 330, 24, Loc.T("Lohnt sich vor allem bei beliebten Filmen und Kultfilmen.", "Pays off mostly for popular and cult films."));
                }
            }
            else UiKit.Para(c, Tbl.Gray(Loc.T("Sobald eigene Filme Kino, Heimkino und Fernsehen hinter sich haben, verdienen sie hier jedes Jahr weiter.", "Once your films have been through cinemas, home video and TV, they keep earning here every year.")), 12);

            UiKit.Header(c, Loc.T("Gekaufte Bibliotheken", "Bought libraries"), "iconIP_Buy");
            foreach (var p in C.Packs)
            {
                var r = Tbl.Row(c, true);
                Tbl.Cell(r, "<b>" + p.Name + "</b>", 380); Tbl.Cell(r, Loc.T($"{p.Titles} Titel", $"{p.Titles} titles"), 100);
                Tbl.Cell(r, G.MoneyShort(Cinema.PackIncome(p)) + Loc.T(" im Jahr", " a year"), 180); Tbl.Cell(r, Tbl.Gray(Loc.T($"gekauft {p.Year} für {G.MoneyShort(p.Price)}", $"bought {p.Year} for {G.MoneyShort(p.Price)}")), 240);
                Confirm(r, "pack" + p.Key, Loc.T($"Verkaufen ({G.MoneyShort(Cinema.PackSale(p))})", $"Sell ({G.MoneyShort(Cinema.PackSale(p))})"), () => Result(Cinema.SellPack(p), Loc.T("Bibliothek verkauft.", "Library sold.")), 200, 24);
            }
            var offers = Cinema.PackOffers().ToList();
            if (offers.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Gerade steht keine Bibliothek zum Verkauf.", "No library is for sale right now.")), 12);
            foreach (var d in offers)
            {
                var r = Tbl.Row(c);
                Tbl.Cell(r, "<b>" + (Loc.De ? d.De : d.En) + "</b>", 380); Tbl.Cell(r, Loc.T($"{d.Titles} Titel", $"{d.Titles} titles"), 100);
                Tbl.Cell(r, Loc.T("etwa ", "about ") + G.MoneyShort(Cinema.PackPrice(d) * d.Yield) + Loc.T(" im Jahr", " a year"), 180); Tbl.Cell(r, Tbl.Gray(Loc.T($"zu haben bis {d.To}", $"available until {d.To}")), 240);
                Confirm(r, "bp" + d.Key, Loc.T($"Kaufen ({G.MoneyShort(Cinema.PackPrice(d))})", $"Buy ({G.MoneyShort(Cinema.PackPrice(d))})"), () => Result(Cinema.BuyPack(d), Loc.T("Bibliothek gekauft.", "Library bought.")), 200, 24);
            }
        }

        // ================================================================== Spiele zum Film
        void LicTab(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            UiKit.Para(c, Loc.T("Andere Studios suchen Entwickler für das Spiel zu ihrem nächsten großen Film. Biete auf die Lizenz, ordne ein Spiel in Entwicklung zu und bring es rund um den Kinostart heraus: Dann trägt der Film dein Spiel. Zu spät oder schlecht wird es ein zweites „E.T.“.",
                "Other studios look for developers for the game of their next big film. Bid on the licence, assign a game in development and release it around the film's opening: then the film carries your game. Late or bad, it becomes another \"E.T.\"."), 13);
            var open = C.Lics.Where(x => x.Status == 0).OrderBy(x => x.FilmWeek).ToList();
            UiKit.Header(c, Loc.T($"Ausschreibungen ({open.Count})", $"Tenders ({open.Count})"), "iconMarketAnalyse");
            if (open.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade keine Ausschreibung. Neue kommen, sobald Studios große Filme ankündigen.", "No tender right now. New ones arrive as studios announce big films."));
            foreach (var x in open)
            {
                var r = UiKit.Row(c, 40);
                UiKit.Label(r, "<b>" + x.Title + "</b>\n" + Tbl.Gray(x.Studio + " · " + Cinema.GenreName(x.Genre) + Loc.T(" · Filmbudget ", " · film budget ") + G.MoneyShort(x.Budget)), 13, 400);
                UiKit.Label(r, Loc.T($"Film: {G.MonthYear(x.FilmWeek)}\nin {x.FilmWeek - G.Now} Wochen", $"Film: {G.MonthYear(x.FilmWeek)}\nin {x.FilmWeek - G.Now} weeks"), 13, 140);
                UiKit.Label(r, Loc.T($"{x.Royalty * 100:0} % vom Spielumsatz\nZuschlag {G.DateOf(x.CloseWeek)}", $"{x.Royalty * 100:0}% of game revenue\naward {G.DateOf(x.CloseWeek)}"), 13, 170);
                for (int i = 0; i < 3; i++)
                {
                    int ii = i; double bid = Cinema.BidAmount(x, i); bool on = Math.Abs(x.Bid - bid) < 1;
                    UiKit.Button(r, (on ? "✓ " : "") + G.MoneyShort(bid) + $" · {Cinema.BidChance(x, bid) * 100:0} %", () => Result(Cinema.BidLic(x, ii), Loc.T("Gebot abgegeben. Bezahlt wird nur bei Zuschlag.", "Bid placed. You only pay if you win.")), 155, 28, Loc.T("Garantiesumme und Chance auf den Zuschlag. Die Garantie wird mit der Umsatzbeteiligung verrechnet.", "Guarantee and chance to win. The guarantee is offset against the revenue share."));
                }
            }
            var my = C.Lics.Where(x => x.Status == 1).OrderBy(x => x.FilmWeek).ToList();
            UiKit.Header(c, Loc.T($"Deine Lizenzen ({my.Count})", $"Your licences ({my.Count})"), "iconLizenzBuch");
            if (my.Count == 0) UiKit.Para(c, Tbl.Gray(Loc.T("Noch keine.", "None yet.")), 12);
            var dev = Adaptations.TieInCandidates().Where(g => !C.Lics.Any(x => x.GameId == g.myID)).ToList();
            foreach (var x in my)
            {
                var g = x.GameId >= 0 ? G.Game(x.GameId) : null;
                var r = UiKit.Row(c, 40, null, true);
                UiKit.Label(r, "<b>" + x.Title + "</b>\n" + Tbl.Gray(x.Studio + Loc.T(" · bezahlt ", " · paid ") + G.MoneyShort(x.Paid)), 13, 360);
                UiKit.Label(r, x.FilmDone ? Loc.T("Film läuft oder lief", "film is out") : Loc.T($"Film: {G.DateOf(x.FilmWeek)}\nin {x.FilmWeek - G.Now} Wochen", $"Film: {G.DateOf(x.FilmWeek)}\nin {x.FilmWeek - G.Now} weeks"), 13, 170);
                if (g) UiKit.Label(r, "<b>" + g.GetNameSimple() + "</b>\n" + Tbl.Gray(g.inDevelopment ? Loc.T("in Entwicklung", "in development") : x.Result != "" ? x.Result + (x.BoostUntil >= G.Now ? $" · ×{x.Boost:0.00}" : "") : Loc.T("erschienen, wartet auf den Film", "released, waiting for the film")), 13, -1);
                else if (x.GameId < 0 && dev.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Spiel zuordnen …", "Assign a game …") }; opts.AddRange(dev.Select(q => q.GetNameSimple()));
                    UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(Cinema.AttachLic(x, dev[v - 1]), Loc.T("Spiel zugeordnet.", "Game assigned.")); }, 360);
                }
                else UiKit.Label(r, Tbl.Red(Loc.T("Beginne ein Spiel und ordne es dann hier zu.", "Start a game, then assign it here.")), 13, -1);
            }
            var old = C.Lics.Where(x => x.Status == 3).OrderByDescending(x => x.FilmWeek).Take(15).ToList();
            if (old.Count > 0) UiKit.Header(c, Loc.T("Abgeschlossen", "Finished"), "iconArchiv");
            foreach (var x in old)
            {
                var r = Tbl.Row(c); var g = x.GameId >= 0 ? G.Game(x.GameId) : null;
                Tbl.Cell(r, x.Title, 340); Tbl.Cell(r, g ? g.GetNameSimple() : "–", 300); Tbl.Cell(r, x.Result, 240); Tbl.Cell(r, Loc.T("bezahlt ", "paid ") + G.MoneyShort(x.Paid), 160);
            }
        }

        // ================================================================== TV & Streaming
        readonly string[] _outName = { "", "" };
        void OutletTab(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 14); UiKit.LE(cols, -1, -1, 1, 1);
            for (int k = 0; k < 2; k++) OutletCol(UiKit.ScrollCol(cols), k);
        }

        void OutletCol(Transform c, int kind)
        {
            var o = kind == 0 ? C.Tv : C.Stream;
            UiKit.Header(c, o.Active ? o.Name : kind == 0 ? Loc.T("Fernsehsender", "TV channel") : Loc.T("Streamingdienst", "Streaming service"), kind == 0 ? "iconMAR_Streamer" : "iconOnlineVertrieb");
            UiKit.KV(c, Loc.T("Weltmarkt", "World market"), kind == 1 && G.Year < Cinema.StreamFrom ? Loc.T($"entsteht ab {Cinema.StreamFrom}", $"emerges from {Cinema.StreamFrom}") : G.MoneyShort(Cinema.OutletMarket(kind)) + Loc.T(" im Jahr", " a year"), 200);
            if (!o.Active)
            {
                UiKit.Para(c, kind == 0
                    ? Loc.T("Ein eigener Sender lebt von Werbung und Kabelgebühren. Er zeigt deine Filme, Serien und die ganze Bibliothek; zugekauftes Programm füllt den Rest. Die Reichweite wächst langsam – rechne mit einigen Jahren Anlauf.", "Your own channel lives on ads and cable fees. It shows your films, series and the whole library; bought programming fills the rest. Reach grows slowly – expect a few years of build-up.")
                    : Loc.T("Ein eigener Streamingdienst braucht viele neue Titel und jahrelange Verluste, kann dann aber richtig groß werden. Eine große Bibliothek und exklusive Serien sind die halbe Miete; dein Spiele-Abo lässt sich bündeln.", "Your own streaming service needs many new titles and years of losses, but can become huge. A large library and exclusive series are half the battle; your game subscription can be bundled."), 13);
                if (kind == 1 && G.Year < Cinema.StreamFrom) return;
                var row = UiKit.HBox(c, 32, 8);
                UiKit.Input(row, _outName[kind], v => _outName[kind] = v ?? "", 240, 30, Film.StudioName + (kind == 0 ? " TV" : "+"));
                Confirm(row, "open" + kind, Loc.T($"Starten ({G.MoneyShort(Cinema.OutletFound(kind))})", $"Launch ({G.MoneyShort(Cinema.OutletFound(kind))})"), () => Result(Cinema.OpenOutlet(kind, _outName[kind]), Loc.T("Wir sind auf Sendung!", "We are live!")), 230, 30);
                return;
            }
            if (kind == 1) UiKit.KV(c, Loc.T("Abonnenten", "Subscribers"), "<b>" + G.Num(o.Subs) + "</b>" + Tbl.Gray($"  ({G.Pct(o.Share, 2)})"), 200);
            else UiKit.KV(c, Loc.T("Marktanteil", "Market share"), "<b>" + G.Pct(o.Share, 2) + "</b>", 200);
            double t = Cinema.TargetShare(o);
            UiKit.KV(c, Loc.T("Entwickelt sich Richtung", "Heading for"), kind == 1 ? G.Num(Cinema.RevenueYear(o, t) / 12 / (Cinema.MarketPrice() * o.Price)) + Loc.T(" Abonnenten", " subscribers") : G.Pct(t, 2), 200);
            UiKit.KV(c, Loc.T("Umsatz / Kosten im Monat", "Revenue / costs a month"), G.MoneyShort(o.Revenue) + " / " + G.MoneyShort(o.Cost) + "  " + G.Colored(G.MoneyShort(o.Revenue - o.Cost), o.Revenue - o.Cost), 200);
            double long1 = Cinema.RevenueYear(o, t) - Cinema.CostYear(o, t);
            UiKit.KV(c, Loc.T("Langfristig im Jahr", "Long-term per year"), G.Colored(G.MoneyShort(long1), long1), 200, 14, Loc.T("Wenn Programm und Werbung so bleiben und die Zuschauer nachgezogen sind.", "If programming and ads stay as they are and the audience has caught up."));
            UiKit.KV(c, Loc.T($"{G.Year} / gesamt", $"{G.Year} / total"), G.Colored(G.MoneyShort(o.RevYear - o.CostYear), o.RevYear - o.CostYear) + " / " + G.Colored(G.MoneyShort(o.RevTotal - o.CostTotal), o.RevTotal - o.CostTotal), 200);
            if (o.Hist.Count > 2) UiKit.LineChart(c, o.Hist, 600, 150, new Color(0.2f, 0.45f, 0.85f), kind == 1 ? Loc.T("Abonnenten in Mio.", "Subscribers (m)") : Loc.T("Marktanteil in %", "Market share in %"));
            double max = Math.Max(Cinema.OutletMarket(kind) * 0.12, Math.Max(o.Programme, o.Marketing) * 1.5);
            SliderRow(c, Loc.T("Programm im Jahr", "Programming a year"), 0, (float)(max / 1e6), (float)(o.Programme / 1e6), false, v => G.MoneyShort(v * 1e6), v => o.Programme = Math.Round(v, 1) * 1e6, 200, 260);
            SliderRow(c, Loc.T("Werbung im Jahr", "Marketing a year"), 0, (float)(max * 0.4 / 1e6), (float)(o.Marketing / 1e6), false, v => G.MoneyShort(v * 1e6), v => o.Marketing = Math.Round(v, 1) * 1e6, 200, 260);
            if (kind == 1)
            {
                SliderRow(c, Loc.T("Preis im Monat", "Price a month"), 0.4f, 2.2f, (float)o.Price, false, v => $"{Cinema.MarketPrice() * v:0.00} $", v => o.Price = Math.Round(v, 2), 200, 260);
                UiKit.Toggle(c, Loc.T("Mit Werbung (etwas mehr Umsatz und Abonnenten)", "With ads (slightly more revenue and subscribers)"), o.Ads, v => { o.Ads = v; Rebuild(); }, 480);
                UiKit.Toggle(c, Loc.T("Im Paket mit deinem Spiele-Abo", "Bundled with your game subscription") + (PassDeals.PassActive ? "" : Tbl.Gray(Loc.T(" (kein Spiele-Abo aktiv)", " (no game subscription active)"))), o.Bundle, v => { o.Bundle = v; Rebuild(); }, 480);
            }
            UiKit.Toggle(c, Loc.T("Eigene Serien exklusiv hier statt sie zu verkaufen", "Own series exclusive here instead of selling them"), o.OwnSeries, v => { o.OwnSeries = v; Rebuild(); }, 480);
            UiKit.Toggle(c, Loc.T("Eigene Filme nach dem Kino exklusiv hier", "Own films exclusive here after cinemas"), o.OwnFilms, v => { o.OwnFilms = v; Rebuild(); }, 480);
            UiKit.Button(c, Loc.T("Prognose aktualisieren", "Refresh forecast"), Rebuild, 220, 28);
            if (o.Shows.Count > 0) UiKit.Para(c, Tbl.Gray(Loc.T("Eigene Premieren: ", "Own premieres: ") + string.Join(", ", o.Shows.AsEnumerable().Reverse().Take(8).Select(s => s.Title))), 12);
            Confirm(c, "close" + kind, Loc.T($"Verkaufen ({G.MoneyShort(Cinema.OutletValue(o))})", $"Sell ({G.MoneyShort(Cinema.OutletValue(o))})"), () => Result(Cinema.CloseOutlet(kind), Loc.T("Verkauft.", "Sold.")), 260, 28);
        }

        // ================================================================== Rekorde
        int _recMode;
        void RecordTab(RectTransform body)
        {
            var top = UiKit.HBox(body, 30, 8);
            UiKit.Dropdown(top, new[] { Loc.T("Alle Zeiten", "All time"), Loc.T("Alle Zeiten, inflationsbereinigt", "All time, inflation-adjusted"), Loc.T("Dieses Jahr", "This year"), Loc.T("Nur deine Filme", "Your films only") }, _recMode, v => { _recMode = v; Rebuild(); }, 320);
            double Adj(FilmRecord r) => r.Gross * (_recMode == 1 ? Econ.Cpi() / Econ.Cpi(r.Year) : 1);
            var l = C.Records.Where(r => (_recMode != 2 || r.Year == G.Year) && (_recMode != 3 || r.Mine)).OrderByDescending(Adj).Take(50).ToList();
            Tbl.Head(body, "#", 40, Loc.T("Film", "Film"), 480, "Studio", 260, Loc.T("Jahr", "Year"), 70, Loc.T("Einspielergebnis", "Gross"), 160);
            UiKit.Scroll(body, out var c, 2);
            if (l.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Einträge.", "No entries yet."));
            int i = 1;
            foreach (var x in l)
            {
                var r = Tbl.Row(c, x.Mine);
                Tbl.Cell(r, (i++).ToString(), 40); Tbl.Cell(r, x.Mine ? "<b>" + x.Title + "</b>" : x.Title, 480); Tbl.Cell(r, x.Studio, 260); Tbl.Cell(r, x.Year.ToString(), 70); Tbl.Cell(r, G.MoneyShort(Adj(x)), 160);
            }
        }
    }
}
