using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>
    /// „Filmbranche & Lizenzen“: alles, was andere drehen – Verfilmungen durch Partner, Kinocharts, Spiele zu fremden Filmen, Parks, Preise.
    /// Eigene Filme, Talente, Universen und Rechte stehen nur im Fenster „Filmstudio“. Ist der Ausbau des Filmstudios in einem Spielstand
    /// ausgeschaltet, zeigt dieses Fenster wie bis 1.17 alles selbst („Film & Serien“).
    /// </summary>
    public partial class FilmWindow : FilmBase
    {
        protected override string Title => Cinema.Ext ? Loc.T("Filmbranche & Lizenzen", "Film industry & licences") : Loc.T("Film & Serien", "Film & TV");
        protected override string HelpText => Help.For(Cinema.Ext ? "FilmWindowExt" : "FilmWindow");
        protected override string IconName => "iconMoCap1";
        protected override Vector2 Size => new Vector2(1320, 820);

        // Formular
        int _mode, _ip = -1, _format, _partner, _control = 1, _co, _level = 1, _uni = -1, _ip2 = -1, _role;
        readonly Adaptations.TeamPick _pick = new Adaptations.TeamPick();
        int _chart;      // 0 = diese Woche, danach Rekorde
        static readonly double[] CoOpts = { 0, 0.1, 0.25, 0.5 };

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Adaptations.Value) { UiKit.Label(body, Tbl.Red(Loc.T($"In diesem Spielstand ausgeschaltet (Feature „{Feat.Name("Verfilmungen")}“).", $"Switched off in this save (feature \"{Feat.Name("Verfilmungen")}\").")), 14); return; }
            bool ext = Cinema.Ext;
            if (Tab < 0 || Tab > 7 || (ext ? Tab == 3 || Tab == 4 : Tab == 7)) Tab = 0;
            TabBar(body, new[]
            {
                ext ? Loc.T("Verfilmungen", "Adaptations") : Loc.T("Projekte", "Projects"), ext ? Loc.T("Lizenz vergeben", "Grant a licence") : Loc.T("Neue Verfilmung", "New adaptation"),
                ext ? Loc.T("Kinocharts & Rekorde", "Box office & records") : Loc.T("Kinocharts", "Box office"), ext ? null : Loc.T("Talente", "Talent"),
                ext ? null : Loc.T("Filmstudio", "Film studio"), ext ? Loc.T("Parks & Merch", "Parks & merch") : Loc.T("Rechte & Parks", "Rights & parks"), Loc.T("Filmpreise", "Awards"),
                ext ? Loc.T("Spiele zu fremden Filmen", "Games for others' films") : null,
            });
            if (M == null || F == null) { UiKit.NoEntry(body, Loc.T("Kein Spielstand geladen.", "No save loaded.")); return; }
            if (!Adaptations.On) { UiKit.NoEntry(body, Loc.T("Verfilmungen von Spielmarken gibt es ab den 1980ern.", "Game brand adaptations start in the 1980s.")); return; }
            Film.EnsurePool();
            switch (Tab)
            {
                case 0: Projects(body); break;
                case 1: New(body); break;
                case 2: Charts(body); break;
                case 3: Talents(body); break;
                case 4: Studio(body); break;
                case 5: Rights(body); break;
                case 7: LicTab(body); break;
                default: Awards(body); break;
            }
        }

        static string Views(double v) => G.Num(v) + Loc.T(" Std.", " h");

        // ================================================================== Projekte
        void Projects(RectTransform body)
        {
            var kpi = UiKit.HBox(body, 28, 16);
            bool ext = Cinema.Ext;
            var all = M.Adaptations.Where(a => !ext || !a.Own).ToList();
            double inc = M.AdaptIncomeYear + (ext ? 0 : F.YearIncome);
            UiKit.Label(kpi, Loc.T($"Einnahmen {G.Year}: <b>{G.MoneyShort(inc)}</b>", $"Income {G.Year}: <b>{G.MoneyShort(inc)}</b>"), 14, 240);
            if (!ext) UiKit.Label(kpi, Loc.T($"Kosten {G.Year}: <b>{G.MoneyShort(F.YearCost)}</b>", $"Costs {G.Year}: <b>{G.MoneyShort(F.YearCost)}</b>"), 14, 210);
            string clim = F.Climate >= 5 ? Tbl.Green(Loc.T("gut", "good")) : F.Climate <= -5 ? Tbl.Red(Loc.T("schlecht", "poor")) : Loc.T("neutral", "neutral");
            UiKit.Label(kpi, Loc.T("Ruf der Spieleverfilmungen: ", "Reputation of game adaptations: ") + clim, 14, 330);
            if (ext) UiKit.Label(kpi, Tbl.Gray(Loc.T($"Eigene Filme ({M.Adaptations.Count(a => a.Own && (a.Status == 1 || a.Status == 2))}) stehen unter „Filmstudio“.", $"Own films ({M.Adaptations.Count(a => a.Own && (a.Status == 1 || a.Status == 2))}) are under \"Film studio\".")), 14, -1);
            else UiKit.Label(kpi, Film.HasStudio ? Loc.T($"Studio: <b>{Film.StudioName}</b> ({Film.OwnRunning}/{Film.Capacity})", $"Studio: <b>{Film.StudioName}</b> ({Film.OwnRunning}/{Film.Capacity})") : Tbl.Gray(Loc.T("kein eigenes Filmstudio", "no own film studio")), 14, -1);

            UiKit.Scroll(body, out var c, 3);
            var open = all.Where(a => a.Status == 0).ToList();
            if (open.Count > 0)
            {
                UiKit.Header(c, Loc.T($"Vorschläge und Angebote ({open.Count})", $"Pitches and offers ({open.Count})"), "iconIP");
                foreach (var a in open)
                {
                    var r = UiKit.Row(c, 28, null, false, Tip(a));
                    UiKit.Label(r, "<b>" + a.Title + "</b>" + Tbl.Gray(" · " + Adaptations.FormatName(a.Format) + " · " + a.Partner), 13, 560);
                    UiKit.Label(r, a.FromOffer || a.Answered ? Loc.T("Angebot liegt vor – Entscheidung im Ereignisfenster", "offer pending – decide in the event window") : Loc.T($"Antwort in etwa {Math.Max(0, 6 - (G.Now - a.PitchWeek))} Wochen", $"answer in about {Math.Max(0, 6 - (G.Now - a.PitchWeek))} weeks"), 13, -1);
                }
            }

            var prod = all.Where(a => a.Status == 1).OrderBy(a => a.ReleaseWeek).ToList();
            UiKit.Header(c, Loc.T($"In Produktion ({prod.Count})", $"In production ({prod.Count})"), "iconMoCap1");
            if (prod.Count == 0) UiKit.NoEntry(c, ext ? Loc.T("Gerade dreht kein Partner. Im zweiten Reiter vergibst du eine Lizenz.", "No partner is filming. Grant a licence in the second tab.") : Loc.T("Nichts in Produktion. Neue Verfilmung im zweiten Reiter.", "Nothing in production. Start one in the second tab."));
            foreach (var a in prod) ProdRow(c, a);

            var run = all.Where(a => a.Status == 2 && a.InRun).ToList();
            UiKit.Header(c, Loc.T($"Läuft gerade ({run.Count})", $"Running now ({run.Count})"), "iconCharts");
            if (run.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade läuft nichts im Kino oder Stream.", "Nothing in cinemas or streaming right now."));
            foreach (var a in run)
            {
                var r = UiKit.Row(c, 40, null, true, Tip(a));
                UiKit.Label(r, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : "") + "\n" + Tbl.Gray(Adaptations.FormatName(a.Format) + " · " + (a.Own ? a.SoldTo != "" ? a.SoldTo : a.Partner : a.Partner)), 13, 330);
                UiKit.Label(r, Loc.T($"Kritik {a.Quality:0} %\nPublikum {a.Audience:0} %", $"Critics {a.Quality:0}%\nAudience {a.Audience:0}%"), 13, 120);
                if (Adaptations.IsFilm(a))
                {
                    int rank = Film.Rank(a.Id);
                    UiKit.Label(r, Loc.T($"Woche {a.RunWeek + 1}", $"Week {a.RunWeek + 1}") + (rank > 0 ? Tbl.Gray(Loc.T($"\nPlatz {rank}", $"\n#{rank}")) : ""), 13, 110);
                    UiKit.Label(r, G.MoneyShort(a.WeekGross) + Tbl.Gray(Loc.T(" diese Woche", " this week")) + "\n" + G.MoneyShort(a.Gross) + Tbl.Gray(Loc.T(" gesamt", " total")), 13, 230);
                }
                else
                {
                    UiKit.Label(r, a.Binge ? Loc.T($"Woche {a.RunWeek + 1}", $"Week {a.RunWeek + 1}") : Loc.T($"Folge {Math.Min(a.Episodes, a.RunWeek + 1)}/{a.Episodes}", $"Episode {Math.Min(a.Episodes, a.RunWeek + 1)}/{a.Episodes}"), 13, 110);
                    UiKit.Label(r, Views(a.WeekViews) + Tbl.Gray(Loc.T(" diese Woche", " this week")) + "\n" + Views(a.Viewers) + Tbl.Gray(Loc.T(" gesamt", " total")), 13, 230);
                }
                double boost = Adaptations.CurrentBoost(a.IpGameId);
                UiKit.Label(r, (boost > 1.001 ? Tbl.Green(Loc.T($"Spiele der Marke ×{boost:0.00}", $"brand games ×{boost:0.00}")) : "") + "\n" + Tbl.Gray(Loc.T("Einnahmen ", "income ") + G.MoneyShort(a.Income)), 13, -1);
            }

            var done = all.Where(a => a.Status == 2 && !a.InRun).OrderByDescending(a => a.ReleaseWeek).Take(30).ToList();
            UiKit.Header(c, Loc.T($"Erschienen ({all.Count(a => a.Status == 2 && !a.InRun)})", $"Released ({all.Count(a => a.Status == 2 && !a.InRun)})"), "iconMadGamesAwards");
            if (done.Count > 0) Tbl.Head(c, Loc.T("Titel", "Title"), 300, Loc.T("Partner", "Partner"), 150, Loc.T("Kritik/Publikum", "Critics/audience"), 120, Loc.T("Ergebnis", "Result"), 170, Loc.T("Verwertung", "Windows"), 150, Loc.T("Einnahmen", "Income"), 100);
            foreach (var a in done)
            {
                var r = UiKit.Row(c, 26, null, false, Tip(a));
                string tags = (a.Cult ? Tbl.Green(Loc.T(" · Kult", " · cult")) : "") + (a.Backlash ? Tbl.Red(Loc.T(" · Fan-Protest", " · fan backlash")) : "") + (a.Cancelled && a.Cliff ? Tbl.Red(Loc.T(" · Cliffhanger abgesetzt", " · cancelled on a cliffhanger")) : "");
                Tbl.Cell(r, a.Title + (a.Season > 1 ? Loc.T($" (St. {a.Season})", $" (S{a.Season})") : "") + tags, 300);
                Tbl.Cell(r, a.Own ? (a.SoldTo != "" ? a.SoldTo : a.Partner) : a.Partner, 150);
                Tbl.Cell(r, a.Quality >= 0 ? (a.Audience >= 0 ? $"{a.Quality:0} / {a.Audience:0} %" : $"{a.Quality:0} %") : "–", 120);
                Tbl.Cell(r, Adaptations.IsFilm(a) ? G.MoneyShort(a.Gross) + Tbl.Gray(" / " + G.MoneyShort(a.Budget)) : (a.Viewers > 0 ? Views(a.Viewers) : "–"), 170);
                Tbl.Cell(r, a.Ver < 112 ? "–" : Adaptations.IsFilm(a) ? (a.Window >= 4 ? Loc.T("abgeschlossen", "done") : a.Window == 0 ? Loc.T("nach dem Kino", "after cinema") : Adaptations.WindowName(a.Window)) : (a.Cancelled ? Loc.T("beendet", "ended") : Loc.T("Staffel durch", "season done")), 150);
                Tbl.Cell(r, a.Own ? G.Colored(G.MoneyShort(a.Income - a.Spent), a.Income - a.Spent) : G.MoneyShort(a.Income), 100, true);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Zeile anfassen zeigt den Verlauf. Kinofilme laufen Woche für Woche; danach folgen Heimkino, Pay-TV/Streaming und Free-TV. Serien sammeln wöchentlich Abrufe – Streamingdienste mit allen Folgen auf einmal setzen schneller ab. Ein Hit schiebt alle Spiele der Marke an, Serien noch stärker als Filme („Fallout-Effekt“).",
                "Hover a row for its history. Films run week by week, then home video, pay TV/streaming and free TV follow. Series collect weekly views – binge services cancel faster. A hit lifts all games of the brand, series even more than films (\"Fallout effect\").")), 12);
        }

        void ProdRow(Transform c, Adaptation a)
        {
            var r = UiKit.Row(c, 44, null, false, Tip(a));
            UiKit.Label(r, "<b>" + a.Title + "</b>" + (a.Season > 1 ? Loc.T($" (Staffel {a.Season})", $" (season {a.Season})") : "") + "\n" + Tbl.Gray(Adaptations.FormatName(a.Format) + " · " + (a.Own ? Loc.T("Eigenproduktion", "own production") : a.Partner)), 13, 300);
            UiKit.Label(r, Tbl.Gray(Adaptations.TeamLine(a)), 12, 520);
            int left = Math.Max(0, a.ReleaseWeek - G.Now);
            UiKit.Label(r, Loc.T($"Start {G.MonthYear(a.ReleaseWeek)}", $"Release {G.MonthYear(a.ReleaseWeek)}") + "\n" + Tbl.Gray(Loc.T($"noch {left} Wochen", $"{left} weeks left")), 13, -1);

            var act = UiKit.HBox(c, 32, 8);
            UiKit.Label(act, "", 12, 20);
            ProjectActions(act, a);
        }

        // ================================================================== Neue Verfilmung
        static string TalOpt(Talent t) => t.Name + Tbl.Gray(Loc.T($"  Können {t.Skill:0} · bekannt {t.Fame:0} · Vorlagentreue {t.FanLove:0} · {G.MoneyShort(Film.Fee(t))}", $"  skill {t.Skill:0} · fame {t.Fame:0} · respect for source {t.FanLove:0} · {G.MoneyShort(Film.Fee(t))}"));

        void TalentRow(Transform c, int role, bool series, string none, Func<int> get, Action<int> set)
        {
            var list = Film.Pool(role).Where(Film.Free).Take(60).ToList();
            var sel = Film.Tal(get()); if (sel != null && Film.Free(sel) && !list.Contains(sel)) list.Insert(0, sel);
            var opts = new List<string> { none };
            opts.AddRange(list.Select(TalOpt));
            int cur = list.FindIndex(t => t.Id == get());
            if (cur < 0 && get() >= 0) set(-1);
            DropRow(c, Film.RoleName(role, series), opts, cur + 1, v => { set(v == 0 ? -1 : list[v - 1].Id); Rebuild(); }, 220, 700);
        }

        void StyleRows(Transform c, gameScript ip)
        {
            DropRow(c, Loc.T("Werktreue", "Faithfulness"), new[] { 0, 1, 2 }.Select(Adaptations.FidelityName).ToList(), _pick.Fidelity, v => { _pick.Fidelity = v; Rebuild(); }, 220, 300);
            UiKit.Para(c, Tbl.Gray(Adaptations.FidelityInfo(_pick.Fidelity)), 12);
            DropRow(c, Loc.T("Ton", "Tone"), new[] { 0, 1, 2 }.Select(Adaptations.ToneName).ToList(), _pick.Tone, v => { _pick.Tone = v; Rebuild(); }, 220, 300);
            if (ip)
            {
                string fit = _pick.Tone == 0 && ip.usk >= 4 ? Tbl.Red(Loc.T("Ein Familienfilm passt nicht zu einem Spiel mit hoher Altersfreigabe – Fans und Kritik strafen das ab.", "A family film doesn't fit a game with a high age rating – fans and critics punish that."))
                           : _pick.Tone == 2 && ip.usk <= 1 ? Tbl.Red(Loc.T("Eine harte Umsetzung passt nicht zu einem Kinderspiel.", "A mature take doesn't fit a kids' game."))
                           : _pick.Tone == 2 ? Tbl.Gray(Loc.T("Hart: kleineres Publikum, passt zu Spielen ab 16/18 und bringt dann bessere Kritiken.", "Mature: smaller audience, fits games rated 16/18 and then gets better reviews."))
                           : _pick.Tone == 0 ? Tbl.Gray(Loc.T("Familie: größtes Publikum und das meiste Merch, wenn das Spiel jugendfrei ist.", "Family: largest audience and the most merch if the game is family-friendly."))
                           : Tbl.Gray(Loc.T("Abenteuer: der Normalfall.", "Adventure: the default."));
                UiKit.Para(c, fit, 12);
            }
        }

        void New(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 5);
            if (Cinema.Ext)
            {
                UiKit.Para(c, Loc.T("Du gibst eine deiner Spielmarken an ein Filmstudio, einen Sender oder einen Streamingdienst: wenig Risiko, dafür nur Gebühr und Beteiligung. Selbst drehst du im Fenster „Filmstudio“.", "You hand one of your game brands to a studio, network or streamer: little risk, but only a fee and a share. You shoot your own films in the \"Film studio\" window."), 13);
                Licensed(c);
                return;
            }
            var modes = new List<string> { Loc.T("Lizenz an einen Partner (Filmstudio, Sender, Streamingdienst)", "Licence to a partner (studio, network, streamer)") };
            if (Film.HasStudio) modes.Add(Loc.T($"Eigenproduktion bei {Film.StudioName}", $"Own production at {Film.StudioName}"));
            if (_mode >= modes.Count) _mode = 0;
            DropRow(c, Loc.T("Weg", "Route"), modes, _mode, v => { _mode = v; _ip = -1; Rebuild(); }, 220, 560);
            if (!Film.HasStudio) UiKit.Para(c, Tbl.Gray(Loc.T($"Mit einem eigenen Filmstudio (Reiter „Filmstudio“, ab {Film.StudioFrom}) produzierst du selbst: volles Risiko, volle Einnahmen, auch fremde Marken und Filmuniversen.", $"With your own film studio (tab \"Film studio\", from {Film.StudioFrom}) you produce yourself: full risk, full income, also other brands and film universes.")), 12);
            if (_mode == 0) Licensed(c); else Own(c);
        }

        void Licensed(Transform c)
        {
            var ips = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).ToList();
            if (ips.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Du hast noch keine eigene Marke mit veröffentlichtem Spiel.", "You don't own a brand with a released game yet.")), 13); return; }
            if (!ips.Any(x => x.myID == _ip)) _ip = ips[0].myID;
            var ip = G.Game(_ip);
            DropRow(c, Loc.T("Marke", "Brand"), ips.Select(x => $"{x.GetIpName()} ({Adaptations.IpScore(x):0})").ToList(), ips.FindIndex(x => x.myID == _ip), v => { _ip = ips[v].myID; Rebuild(); }, 220, 420);
            var formats = Enumerable.Range(0, 4).Where(f => G.Year >= Adaptations.FormatFrom[f] && Adaptations.PartnersFor(f).Any()).ToList();
            if (formats.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Noch kein Format verfügbar.", "No format available yet.")), 13); return; }
            if (!formats.Contains(_format)) _format = formats[0];
            DropRow(c, Loc.T("Format", "Format"), formats.Select(Adaptations.FormatName).ToList(), formats.IndexOf(_format), v => { _format = formats[v]; _partner = 0; Rebuild(); }, 220, 420);
            var parts = Adaptations.PartnersFor(_format).ToList();
            _partner = G.Clamp(_partner, 0, parts.Count - 1);
            DropRow(c, Loc.T("Partner", "Partner"), parts.Select(p => p.Name + Tbl.Gray(Loc.T($"  Qualität {p.Q * 100:0} · Reichweite {p.Reach * 100:0}", $"  quality {p.Q * 100:0} · reach {p.Reach * 100:0}"))).ToList(), _partner, v => { _partner = v; Rebuild(); }, 220, 420);
            DropRow(c, Loc.T("Deine Rolle", "Your role"), Enumerable.Range(0, 4).Select(Adaptations.ControlName).ToList(), _control, v => { _control = v; Rebuild(); }, 220, 420);
            DropRow(c, Loc.T("Mitfinanzierung", "Co-financing"), CoOpts.Select(x => x == 0 ? Loc.T("keine", "none") : G.Pct(x, 0)).ToList(), _co, v => { _co = v; Rebuild(); }, 220, 420);
            var p0 = parts[_partner];
            if (_control >= 2)
            {
                UiKit.Header(c, Loc.T("Kreativteam, Werktreue und Ton", "Creative team, faithfulness and tone"), "iconMoCap1");
                string none = Loc.T("– wählt der Partner –", "– partner chooses –");
                TalentRow(c, 0, _format >= 2, none, () => _pick.Director, v => _pick.Director = v);
                TalentRow(c, 1, _format >= 2, none, () => _pick.Writer, v => _pick.Writer = v);
                if (_format != 3) TalentRow(c, 2, _format >= 2, none, () => _pick.Star, v => _pick.Star = v);
                StyleRows(c, ip);
                UiKit.Para(c, Tbl.Gray(Loc.T("Gagen zahlt der Partner aus dem Budget. Wer bis zur Unterschrift anderweitig gebunden ist, wird ersetzt.", "The partner pays fees from the budget. Anyone booked elsewhere by signing is replaced.")), 12);
            }
            else UiKit.Para(c, Tbl.Gray(Loc.T("Ohne Mitsprache beim Drehbuch bestimmt der Partner Team, Werktreue und Ton.", "Without a say in the script the partner picks team, faithfulness and tone.")), 12);

            UiKit.Header(c, Loc.T("Angebot", "Offer"), "iconInfo");
            double sc = Adaptations.IpScore(ip);
            double fee = Adaptations.FeeFor(_format, sc, _control), back = Adaptations.BackendFor(_format, _control), bud = Adaptations.BudgetFor(_format, sc, p0);
            UiKit.KV(c, Loc.T("Lizenzgebühr", "Licence fee"), G.MoneyShort(fee) + (Adaptations.StreamingWar(_format) > 1.01 ? Tbl.Gray(Loc.T("  (Streamingkrieg: Dienste zahlen mehr)", "  (streaming wars: services pay more)")) : ""), 260);
            UiKit.KV(c, Loc.T("Beteiligung", "Backend"), back > 0 ? G.Pct(back, 0) + Loc.T(" vom Einspielergebnis und der Verwertung", " of the gross and later windows") : Loc.T("Bonus je erfolgreicher Staffel", "bonus per successful season"), 260);
            UiKit.KV(c, Loc.T("Budget (geschätzt)", "Budget (estimate)"), G.MoneyShort(bud), 260);
            if (CoOpts[_co] > 0) UiKit.KV(c, Loc.T("Dein Anteil am Budget", "Your share of the budget"), G.MoneyShort(bud * CoOpts[_co]) + Loc.T(" (halb bei Vertrag, halb zur Halbzeit)", " (half at signing, half at midpoint)"), 260);
            UiKit.KV(c, Loc.T("Chance auf Zusage", "Chance of a yes"), G.Pct(Adaptations.AcceptChance(ip, p0, _format, _control), 0), 260);
            var pick = new Adaptations.TeamPick { Director = _pick.Director, Writer = _pick.Writer, Star = _pick.Star, Fidelity = _pick.Fidelity, Tone = _pick.Tone };
            UiKit.Button(c, Loc.T("Vorschlagen", "Pitch"), () => Result(Adaptations.Pitch(ip, p0, _format, _control, CoOpts[_co], pick), Loc.T($"Vorschlag an {p0.Name} verschickt – Antwort in etwa sechs Wochen.", $"Pitch sent to {p0.Name} – answer in about six weeks.")), 220, 32);
            UiKit.Para(c, Tbl.Gray(Loc.T("Mehr Mitsprache senkt die Gebühr und die Chance auf eine Zusage, verbessert aber die Qualität. Vor 2016 sind Spieleverfilmungen meist schwach, ab 2019 gelingen sie öfter – gute Verfilmungen (auch fremder Firmen) verbessern den Ruf des Genres. Starke Marken bekommen auch Angebote von selbst, ab 2015 oft mehrere Gebote gleichzeitig.",
                "More say lowers the fee and the chance of a yes but improves quality. Before 2016 game adaptations are mostly weak, from 2019 they succeed more often – good adaptations (by anyone) improve the genre's reputation. Strong brands also get offers on their own, from 2015 often several bids at once.")), 12);
        }

        void Own(Transform c)
        {
            var ips = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).Concat(Film.RightsIps()).ToList();
            if (ips.Count == 0) { UiKit.Para(c, Tbl.Gray(Loc.T("Keine Marke verfügbar – eigene Spiele veröffentlichen oder Filmrechte kaufen.", "No brand available – release own games or buy film rights.")), 13); return; }
            if (!ips.Any(x => x.myID == _ip)) _ip = ips[0].myID;
            var ip = G.Game(_ip);
            DropRow(c, Loc.T("Marke", "Brand"), ips.Select(x => $"{x.GetIpName()} ({Adaptations.IpScore(x):0})" + (x.ownerID != G.PlayerId ? Loc.T(" · Filmrechte", " · film rights") : "")).ToList(), ips.FindIndex(x => x.myID == _ip), v => { _ip = ips[v].myID; _uni = -1; _ip2 = -1; Rebuild(); }, 220, 420);
            var formats = Enumerable.Range(0, 4).Where(f => G.Year >= Adaptations.FormatFrom[f]).ToList();
            if (!formats.Contains(_format)) _format = formats.FirstOrDefault();
            DropRow(c, Loc.T("Format", "Format"), formats.Select(Adaptations.FormatName).ToList(), formats.IndexOf(_format), v => { _format = formats[v]; Rebuild(); }, 220, 420);
            DropRow(c, Loc.T("Budget", "Budget"), Enumerable.Range(0, 4).Select(l => Adaptations.LevelName(l) + Tbl.Gray("  " + G.MoneyShort(Adaptations.OwnBudget(_format, Adaptations.IpScore(ip), l)))).ToList(), _level, v => { _level = v; Rebuild(); }, 220, 420);

            UiKit.Header(c, Loc.T("Kreativteam, Werktreue und Ton", "Creative team, faithfulness and tone"), "iconMoCap1");
            string pickOne = Loc.T("– bitte wählen –", "– please choose –");
            TalentRow(c, 0, _format >= 2, pickOne, () => _pick.Director, v => _pick.Director = v);
            TalentRow(c, 1, _format >= 2, pickOne, () => _pick.Writer, v => _pick.Writer = v);
            if (_format != 3) TalentRow(c, 2, _format >= 2, Loc.T("– keine bekannte Hauptrolle –", "– no known lead –"), () => _pick.Star, v => _pick.Star = v);
            StyleRows(c, ip);

            var unis = F.Universes.Where(u => u.Ips.Contains(_ip)).ToList();
            if (unis.Count > 0)
            {
                UiKit.Header(c, Loc.T("Filmuniversum", "Film universe"), "iconIP");
                var u = unis[0];
                DropRow(c, Loc.T("Universum", "Universe"), new List<string> { Loc.T("– eigenständig –", "– standalone –"), u.Name + Tbl.Gray(Loc.T($"  Vorfreude {u.Hype:0} · Ermüdung {u.Fatigue:0}", $"  hype {u.Hype:0} · fatigue {u.Fatigue:0}")) }, _uni == u.Id ? 1 : 0, v => { _uni = v == 1 ? u.Id : -1; _ip2 = -1; Rebuild(); }, 220, 520);
                if (_uni == u.Id)
                {
                    var partners = u.Ips.Where(i => i != _ip && Adaptations.All.Any(a => a.Status == 2 && a.UniverseId == u.Id && a.IpGameId == i)).Select(G.Game).Where(g => g).ToList();
                    if (partners.Count > 0)
                    {
                        var opts = new List<string> { Loc.T("– kein Crossover –", "– no crossover –") };
                        opts.AddRange(partners.Select(g => Loc.T("Crossover mit ", "Crossover with ") + g.GetIpName()));
                        DropRow(c, Loc.T("Crossover", "Crossover"), opts, partners.FindIndex(g => g.myID == _ip2) + 1, v => { _ip2 = v == 0 ? -1 : partners[v - 1].myID; Rebuild(); }, 220, 520);
                    }
                    else UiKit.Para(c, Tbl.Gray(Loc.T("Crossover möglich, sobald eine zweite Marke des Universums eine eigene Verfilmung hatte.", "Crossovers become possible once a second brand of the universe had its own adaptation.")), 12);
                }
            }
            else _uni = -1;

            UiKit.Header(c, Loc.T("Kalkulation", "Calculation"), "iconInfo");
            double sc = Adaptations.IpScore(ip);
            if (_ip2 >= 0) sc = Math.Min(100, Math.Max(sc, Adaptations.IpScore(G.Game(_ip2))) + 8);
            double budget = Adaptations.OwnBudget(_format, sc, _level), fees = Adaptations.TeamFees(_pick), up = fees + budget * 0.3;
            double total = budget + fees + (_format <= 1 ? budget * 0.4 : 0);
            UiKit.KV(c, Loc.T("Budget", "Budget"), G.MoneyShort(budget) + Tbl.Gray(Loc.T("  (30 % jetzt, 40 % zur Halbzeit, 30 % zum Start)", "  (30% now, 40% at midpoint, 30% at release)")), 260);
            UiKit.KV(c, Loc.T("Gagen", "Fees"), G.MoneyShort(fees) + Tbl.Gray(Loc.T("  (sofort)", "  (now)")), 260);
            if (_format <= 1) UiKit.KV(c, Loc.T("Kinowerbung", "Film marketing"), G.MoneyShort(budget * 0.4) + Tbl.Gray(Loc.T("  (zum Start)", "  (at release)")), 260);
            UiKit.KV(c, Loc.T("Gesamtkosten / jetzt fällig", "Total cost / due now"), G.MoneyShort(total) + " / <b>" + G.MoneyShort(up) + "</b>", 260);
            UiKit.KV(c, Loc.T("Einnahmen", "Income"), _format <= 1 ? Loc.T($"50 % der Kinoeinnahmen, {G.Pct(Adaptations.AncShare, 0)} aus Heimkino, TV und Streaming, Merch und Soundtrack", $"50% of box office, {G.Pct(Adaptations.AncShare, 0)} of home video, TV and streaming, merch and soundtrack")
                                                                  : Loc.T("Verkauf an einen Streamingdienst oder Sender zum Start (nach Qualität), Zweitverwertung, Merch und Soundtrack", "sale to a streamer or network at release (by quality), secondary sales, merch and soundtrack"), 260);
            if (ip && ip.ownerID != G.PlayerId) UiKit.Para(c, Tbl.Gray(Loc.T($"Fremde Marke: 3 % der Kinoeinnahmen gehen an {G.PubName(ip.ownerID)}, Merch und der Verkaufsschub gehören dem Besitzer.", $"Other company's brand: 3% of the box office goes to {G.PubName(ip.ownerID)}, merch and the sales boost belong to the owner.")), 12);
            string err = Adaptations.CheckOwn(ip, _format, _pick, _uni, _ip2) ?? (Film.Afford(up) ? null : Loc.T($"Nicht genug Geld ({G.MoneyShort(up)}).", $"Not enough money ({G.MoneyShort(up)})."));
            if (err != null) UiKit.Para(c, Tbl.Red(err), 13);
            var pick = new Adaptations.TeamPick { Director = _pick.Director, Writer = _pick.Writer, Star = _format == 3 ? -1 : _pick.Star, Fidelity = _pick.Fidelity, Tone = _pick.Tone };
            int fmt = _format, lvl = _level, uni = _uni, ip2 = _ip2;
            var b = UiKit.Button(c, Loc.T("Produktion starten", "Start production"), () =>
            {
                string e = Adaptations.StartOwn(ip, fmt, lvl, pick, uni, ip2);
                if (e == null) { Tab = 0; _pick.Director = _pick.Writer = _pick.Star = -1; }
                Result(e, Loc.T("Produktion gestartet.", "Production started."));
            }, 240, 34);
            UiKit.SetInteractable(b, err == null);
        }

        // ================================================================== Kinocharts
        void Charts(RectTransform body)
        {
            if (Cinema.On)
            {
                var bar = UiKit.HBox(body, 30, 8);
                UiKit.Dropdown(bar, new[] { Loc.T("Diese Woche & Starttermine", "This week & release dates"), Loc.T("Rekorde: alle Zeiten", "Records: all time"), Loc.T("Rekorde: inflationsbereinigt", "Records: inflation-adjusted"), Loc.T("Rekorde: dieses Jahr", "Records: this year"), Loc.T("Rekorde: nur deine Filme", "Records: your films only") }, _chart, v => { _chart = v; Rebuild(); }, 300);
                if (_chart > 0) { Records(body); return; }
            }
            UiKit.Scroll(body, out var c, 3);
            UiKit.Header(c, Loc.T($"Kinocharts – {Reports.MonthName(G.Month)} {G.Year}, Woche {G.Week}", $"Box office – {Reports.MonthName(G.Month)} {G.Year}, week {G.Week}"), "iconCharts");
            var top = Film.ThisWeek().Take(15).ToList();
            if (top.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Kinofilme – die Charts füllen sich in den nächsten Wochen.", "No films yet – the charts fill up over the next weeks."));
            else Tbl.Head(c, "#", 30, Loc.T("Titel", "Title"), 360, Loc.T("Studio", "Studio"), 200, Loc.T("Woche", "Week"), 60, Loc.T("Diese Woche", "This week"), 120, Loc.T("Gesamt", "Total"), 120, Loc.T("Kritik", "Critics"), 70);
            int i = 1;
            foreach (var f in top)
            {
                bool mine = f.AdaptId >= 0;
                var r = Tbl.Row(c, mine);
                Tbl.Cell(r, (i++).ToString(), 30);
                Tbl.Cell(r, (mine ? "<b>" + f.Title + "</b>" : f.Title) + (mine ? Tbl.Gray(f.GameAdapt ? Loc.T(" · deine Verfilmung", " · your adaptation") : Loc.T(" · dein Film", " · your film")) : f.GameAdapt ? Tbl.Gray(Loc.T(" · Spieleverfilmung", " · game adaptation")) : "") + (f.Animated ? Tbl.Gray(Loc.T(" · Animation", " · animated")) : ""), 360);
                Tbl.Cell(r, f.Studio, 200);
                Tbl.Cell(r, (f.Week + 1).ToString(), 60, true);
                Tbl.Cell(r, G.MoneyShort(f.WeekGross), 120, true);
                Tbl.Cell(r, G.MoneyShort(f.Total), 120, true);
                Tbl.Cell(r, $"{f.Quality:0} %", 70, true);
            }

            UiKit.Header(c, Loc.T("Starttermine der nächsten Monate", "Upcoming releases"), "iconAbgabetermin");
            var up = F.Upcoming.Select(x => new { x.ReleaseWeek, x.Title, x.Studio, x.Budget, x.GameAdapt, Mine = false })
                .Concat(M.Adaptations.Where(a => a.Status == 1 && a.Format <= 1).Select(a => new { a.ReleaseWeek, a.Title, Studio = a.Partner, a.Budget, GameAdapt = !a.Original, Mine = true }))
                .Where(x => x.ReleaseWeek <= G.Now + 30).OrderBy(x => x.ReleaseWeek).ToList();
            if (up.Count == 0) UiKit.NoEntry(c, Loc.T("Keine angekündigten Starts.", "No announced releases."));
            foreach (var x in up)
            {
                var r = Tbl.Row(c, x.Mine);
                Tbl.Cell(r, G.DateOf(x.ReleaseWeek), 160);
                Tbl.Cell(r, (x.Mine ? "<b>" + x.Title + "</b>" : x.Title) + (x.Mine ? Tbl.Gray(x.GameAdapt ? Loc.T(" · deine Verfilmung", " · your adaptation") : Loc.T(" · dein Film", " · your film")) : x.GameAdapt ? Tbl.Gray(Loc.T(" · Spieleverfilmung", " · game adaptation")) : ""), 400);
                Tbl.Cell(r, x.Studio, 200);
                double real = x.Budget / Math.Max(0.05, CpiIdx);
                Tbl.Cell(r, real >= 150e6 ? Tbl.Red("Blockbuster") : real >= 60e6 ? Loc.T("groß", "big") : Loc.T("mittel", "mid-size"), 120);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Sommer (Juni/Juli) und Weihnachten bringen die meisten Zuschauer, Januar, Februar und September die wenigsten. Ein Blockbuster in derselben Woche kostet Zuschauer – bei eigenen Projekten und mit Mitsprache kannst du den Starttermin beim Projekt verschieben.",
                "Summer (June/July) and the holidays bring the most viewers, January, February and September the fewest. A blockbuster in the same week costs viewers – for own projects and with a say you can move the date at the project.")), 12);
        }

        // ================================================================== Talente
        void Talents(RectTransform body)
        {
            var top = UiKit.HBox(body, 32, 8);
            UiKit.Label(top, Loc.T("Bereich", "Role"), 14, 70);
            UiKit.Dropdown(top, Enumerable.Range(0, 5).Select(x => Film.RoleName(x) + (x == 0 ? " / Showrunner" : "") + Tbl.Gray($"  ({Film.Pool(x).Count()})")).ToList(), _role, v => { _role = v; ResetPicker(); Rebuild(); }, 280);
            TalentList(body, _role, -1, false, Film.Fee, Loc.T("Gage", "Fee"), null);
            UiKit.Para(body, Tbl.Gray(Film.RealOn
                ? Loc.T("Echte Filmleute kommen ab ihrem Karrierestart dazu und bleiben; ihre Bekanntheit folgt grob der echten Laufbahn, ab 2026 altert niemand mehr. Können bringt Kritiken, Bekanntheit füllt die Kinos, Vorlagentreue des Drehbuchs macht Fans glücklich. Hits, Flops und Preise verschieben die Werte. Christopher Nolan, Peter Jackson und vierzehn Darsteller stehen vom Karrierestart an immer auf 100 und können jedes Genre, Hayden Christensen steht nie unter 90. Es sind Spielwerte, keine Urteile über die Personen.",
                        "Real film people join from the start of their career and stay; their fame roughly follows their real career and from 2026 nobody ages. Skill brings reviews, fame fills cinemas, the writer's respect for the source keeps fans happy. Hits, flops and awards shift the values. Christopher Nolan, Peter Jackson and fourteen actors are always at 100 from the start of their career and fit every genre, Hayden Christensen never drops below 90. They are game values, not judgements of the people.")
                : Loc.T("Können bringt Kritiken, Bekanntheit der Hauptrolle füllt die Kinos, Vorlagentreue des Drehbuchs macht Fans glücklich. Hits und Preise machen Leute bekannter und teurer.",
                        "Skill brings reviews, a famous lead fills cinemas, the writer's respect for the source keeps fans happy. Hits and awards make people more famous and pricier.")), 12);
        }

        // ================================================================== Filmstudio & Universen
        void Studio(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Eigenes Filmstudio", "Own film studio"), "iconMoCap1");
            if (!Film.HasStudio) FoundStudio(c);
            else
            {
                var s = F.Studio;
                UiKit.KV(c, Loc.T("Name", "Name"), "<b>" + s.Name + "</b>" + (s.BoughtFrom != "" ? Tbl.Gray(Loc.T(" (übernommen)", " (acquired)")) : ""), 260);
                UiKit.KV(c, Loc.T("Ausbaustufe", "Level"), Loc.T($"{s.Level} von {Film.MaxLevel} – {Film.OwnRunning} von {Film.Capacity} Produktionen laufen", $"{s.Level} of {Film.MaxLevel} – {Film.OwnRunning} of {Film.Capacity} productions running"), 260);
                UiKit.KV(c, Loc.T("Ruf", "Reputation"), $"{s.Reputation:0} / 100" + Tbl.Gray(Loc.T("  (Hits und Preise heben ihn, Flops senken ihn; bestimmt Qualität und Reichweite)", "  (hits and awards raise it, flops lower it; drives quality and reach)")), 260);
                UiKit.KV(c, Loc.T("Gemeinkosten", "Overhead"), G.MoneyShort(Film.Overhead()) + Loc.T(" pro Monat", " per month"), 260);
                UiKit.KV(c, Loc.T("Investiert / Kinoeinnahmen gesamt", "Invested / box office total"), G.MoneyShort(s.Invested) + " / " + G.MoneyShort(F.BoxOfficeTotal), 260);
                if (s.Level < Film.MaxLevel) UiKit.Button(c, Loc.T($"Ausbauen auf Stufe {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})", $"Expand to level {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})"), () => Result(Film.Upgrade(), Loc.T("Studio ausgebaut.", "Studio expanded.")), 340, 30,
                    Loc.T("Zwei Produktionen mehr gleichzeitig, mehr Reichweite, höhere Gemeinkosten.", "Two more productions at a time, more reach, higher overhead."));
            }

            Universes(c);
        }

        // ================================================================== Rechte & Parks
        void Rights(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 3);
            UiKit.Header(c, Loc.T("Einnahmen rund um Verfilmungen", "Income around adaptations"), "iconCharts");
            UiKit.KV(c, Loc.T("Merch", "Merchandise"), G.MoneyShort(F.MerchTotal), 300);
            UiKit.KV(c, Loc.T("Soundtracks", "Soundtracks"), G.MoneyShort(F.SoundtrackTotal), 300);
            UiKit.KV(c, Loc.T("Freizeitparks", "Theme parks"), G.MoneyShort(F.ParkTotal), 300);
            UiKit.KV(c, Loc.T("Heimkino, TV und Streaming (dein Anteil)", "Home video, TV and streaming (your share)"), G.MoneyShort(F.AncillaryTotal), 300);

            UiKit.Header(c, Loc.T("Freizeitparks", "Theme parks"), "iconFanEvent_Messe");
            var parks = F.Parks.Where(p => p.SignWeek >= 0).ToList();
            if (parks.Count == 0) UiKit.NoEntry(c, G.Year < 2010 ? Loc.T("Freizeitparks interessieren sich ab 2010 für Spielmarken.", "Theme parks get interested in game brands from 2010.") : Loc.T("Noch kein Park-Deal. Nach einem großen Hit melden sich Parkbetreiber von selbst.", "No park deal yet. After a big hit, park operators get in touch on their own."));
            foreach (var p in parks)
            {
                var r = Tbl.Row(c, G.Now >= p.OpenWeek && G.Now <= p.EndWeek);
                Tbl.Cell(r, "<b>" + p.IpName + "</b>", 260);
                Tbl.Cell(r, p.Park, 240);
                Tbl.Cell(r, G.Now < p.OpenWeek ? Loc.T($"Eröffnung {G.MonthYear(p.OpenWeek)}", $"opens {G.MonthYear(p.OpenWeek)}") : G.Now <= p.EndWeek ? Loc.T($"geöffnet bis {G.MonthYear(p.EndWeek)}", $"open until {G.MonthYear(p.EndWeek)}") : Loc.T("Vertrag beendet", "contract ended"), 220);
                Tbl.Cell(r, Loc.T($"{G.MoneyShort(p.Yearly)} pro Jahr", $"{G.MoneyShort(p.Yearly)} a year"), 150);
                Tbl.Cell(r, Loc.T("bisher ", "so far ") + G.MoneyShort(p.Paid), 150, true);
            }

            if (!Cinema.Ext) GameRights(c);
        }

        // ================================================================== Filmpreise
        void Awards(RectTransform body)
        {
            var mine = Film.MyAwards().ToList();
            var top = UiKit.HBox(body, 28, 16);
            UiKit.Label(top, Loc.T($"Deine Preise: <b>{mine.Count(x => x.Won && x.Show != "Goldene Himbeere")}</b> · Nominierungen: {mine.Count(x => x.Show != "Goldene Himbeere")} · Goldene Himbeeren: {mine.Count(x => x.Won && x.Show == "Goldene Himbeere")}",
                                   $"Your awards: <b>{mine.Count(x => x.Won && x.Show != "Goldene Himbeere")}</b> · nominations: {mine.Count(x => x.Show != "Goldene Himbeere")} · Golden Raspberries: {mine.Count(x => x.Won && x.Show == "Goldene Himbeere")}"), 14, -1);
            UiKit.Label(body, Tbl.Gray(Film.NextShows()), 13);
            UiKit.Scroll(body, out var c, 2);
            var list = F.Awards.Where(x => x.Won || x.Mine).AsEnumerable().Reverse().Take(200).ToList();
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Preisverleihung erlebt.", "No award ceremony yet."));
            int year = -1; string show = null;
            foreach (var x in list)
            {
                if (x.Year != year || x.Show != show)
                {
                    year = x.Year; show = x.Show;
                    UiKit.Header(c, (x.Show == "Goldene Himbeere" && !Loc.De ? "Golden Raspberry Awards" : x.Show) + " " + x.Year, x.Show == "Goldene Himbeere" ? "iconAchtung" : "iconMadGamesAwards");
                }
                var r = Tbl.Row(c, x.Mine);
                Tbl.Cell(r, x.Cat, 280);
                Tbl.Cell(r, (x.Mine ? "<b>" + x.Title + "</b>" : x.Title), 360);
                Tbl.Cell(r, x.Who, 220);
                Tbl.Cell(r, x.Won ? (x.Show == "Goldene Himbeere" ? Tbl.Red(Loc.T("„gewonnen“", "\"won\"")) : Tbl.Green(Loc.T("gewonnen", "won"))) : Tbl.Gray(Loc.T("nominiert", "nominated")), 120);
            }
            UiKit.Para(body, Tbl.Gray(Loc.T("Preise bringen IP-Punkte, Ansehen, Ruf für dein Studio und machen Talente bekannter. Die Goldene Himbeere kostet IP-Punkte.", "Awards bring IP points, reputation, studio standing and make talent more famous. The Golden Raspberry costs IP points.")), 12);
        }
    }
}
