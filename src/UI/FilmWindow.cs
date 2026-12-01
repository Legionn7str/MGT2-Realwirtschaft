using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Realwirtschaft.UI
{
    /// <summary>Film & Serien (seit 1.12): Projekte, neue Verfilmung, Kinocharts, Talente, Filmstudio & Universen, Rechte & Parks, Filmpreise.</summary>
    public class FilmWindow : ModWindow
    {
        protected override string Title => Loc.T("Film & Serien", "Film & TV");
        protected override string IconName => "iconMoCap1";
        protected override Vector2 Size => new Vector2(1320, 820);

        static MediaState M => State.S?.X?.Media;
        static FilmState F => Film.F;
        static double CpiIdx => Econ.Cpi() / Econ.Cpi(2020);

        // Formular
        int _mode, _ip = -1, _format, _partner, _control = 1, _co, _level = 1, _uni = -1, _ip2 = -1, _role;
        readonly Adaptations.TeamPick _pick = new Adaptations.TeamPick();
        string _studioName = "", _uniName = "";
        int _uniIp = -1;
        static readonly double[] CoOpts = { 0, 0.1, 0.25, 0.5 };

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Adaptations.Value) { UiKit.Label(body, Tbl.Red(Loc.T($"In diesem Spielstand ausgeschaltet (Feature „{Feat.Name("Verfilmungen")}“).", $"Switched off in this save (feature \"{Feat.Name("Verfilmungen")}\").")), 14); return; }
            TabBar(body, new[]
            {
                Loc.T("Projekte", "Projects"), Loc.T("Neue Verfilmung", "New adaptation"), Loc.T("Kinocharts", "Box office"), Loc.T("Talente", "Talent"),
                Loc.T("Filmstudio", "Film studio"), Loc.T("Rechte & Parks", "Rights & parks"), Loc.T("Filmpreise", "Awards"),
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
                default: Awards(body); break;
            }
        }

        static string Tip(Adaptation a) => string.Join("\n", a.Log.AsEnumerable().Reverse().Take(10));
        static string Views(double v) => G.Num(v) + Loc.T(" Std.", " h");

        // ================================================================== Projekte
        void Projects(RectTransform body)
        {
            var kpi = UiKit.HBox(body, 28, 16);
            double inc = M.AdaptIncomeYear + F.YearIncome;
            UiKit.Label(kpi, Loc.T($"Einnahmen {G.Year}: <b>{G.MoneyShort(inc)}</b>", $"Income {G.Year}: <b>{G.MoneyShort(inc)}</b>"), 14, 240);
            UiKit.Label(kpi, Loc.T($"Kosten {G.Year}: <b>{G.MoneyShort(F.YearCost)}</b>", $"Costs {G.Year}: <b>{G.MoneyShort(F.YearCost)}</b>"), 14, 210);
            string clim = F.Climate >= 5 ? Tbl.Green(Loc.T("gut", "good")) : F.Climate <= -5 ? Tbl.Red(Loc.T("schlecht", "poor")) : Loc.T("neutral", "neutral");
            UiKit.Label(kpi, Loc.T("Ruf der Spieleverfilmungen: ", "Reputation of game adaptations: ") + clim, 14, 330);
            UiKit.Label(kpi, Film.HasStudio ? Loc.T($"Studio: <b>{Film.StudioName}</b> ({Film.OwnRunning}/{Film.Capacity})", $"Studio: <b>{Film.StudioName}</b> ({Film.OwnRunning}/{Film.Capacity})") : Tbl.Gray(Loc.T("kein eigenes Filmstudio", "no own film studio")), 14, -1);

            UiKit.Scroll(body, out var c, 3);
            var open = M.Adaptations.Where(a => a.Status == 0).ToList();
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

            var prod = M.Adaptations.Where(a => a.Status == 1).OrderBy(a => a.ReleaseWeek).ToList();
            UiKit.Header(c, Loc.T($"In Produktion ({prod.Count})", $"In production ({prod.Count})"), "iconMoCap1");
            if (prod.Count == 0) UiKit.NoEntry(c, Loc.T("Nichts in Produktion. Neue Verfilmung im zweiten Reiter.", "Nothing in production. Start one in the second tab."));
            foreach (var a in prod) ProdRow(c, a);

            var run = M.Adaptations.Where(a => a.Status == 2 && a.InRun).ToList();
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

            var done = M.Adaptations.Where(a => a.Status == 2 && !a.InRun).OrderByDescending(a => a.ReleaseWeek).Take(30).ToList();
            UiKit.Header(c, Loc.T($"Erschienen ({M.Adaptations.Count(a => a.Status == 2 && !a.InRun)})", $"Released ({M.Adaptations.Count(a => a.Status == 2 && !a.InRun)})"), "iconMadGamesAwards");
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
            if (Adaptations.CanReschedule(a))
            {
                var opts = new List<string> { Loc.T("Starttermin ändern …", "Move release …") };
                int[] modes = { 1, 2, 3 };
                foreach (int m in modes)
                {
                    int w = Adaptations.ShiftTarget(a, m);
                    double cost = Adaptations.ShiftCost(a, w);
                    string n = m == 1 ? Loc.T("Sommer", "Summer") : m == 2 ? Loc.T("Weihnachten", "Holidays") : Loc.T("+3 Monate", "+3 months");
                    double comp = Adaptations.IsFilm(a) ? Film.CompetitionAt(w, a.Id) : 0;
                    opts.Add($"{n}: {G.MonthYear(w)}" + (cost > 0 ? $" ({G.MoneyShort(cost)})" : "") + (comp > 0 ? Loc.T($" · Konkurrenz {G.MoneyShort(comp)}", $" · competition {G.MoneyShort(comp)}") : ""));
                }
                var aa = a;
                UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Adaptations.Reschedule(aa, modes[v - 1]), Loc.T("Starttermin verschoben.", "Release moved.")); }, 360);
            }
            if (!a.Campaign)
            {
                var aa = a;
                UiKit.Button(act, Loc.T($"Begleitkampagne ({G.MoneyShort(Adaptations.CampaignCost(a))})", $"Tie-in campaign ({G.MoneyShort(Adaptations.CampaignCost(a))})"), () => Result(Adaptations.StartCampaign(aa), Loc.T("Kampagne gebucht.", "Campaign booked.")), 260, 30,
                    Loc.T("Aktionen mit deinen Spielen, Trailer im Spiel, Handel: mehr Zuschauer und ein stärkerer Schub für alle Spiele der Marke.", "Promotions with your games, in-game trailers, retail: more viewers and a stronger boost for all games of the brand."));
            }
            else UiKit.Label(act, Tbl.Green(Loc.T("Kampagne gebucht", "campaign booked")), 13, 150);
            if (a.TieInGameId < 0 && !a.Foreign)
            {
                var games = Adaptations.TieInCandidates().ToList();
                if (games.Count > 0)
                {
                    var opts = new List<string> { Loc.T("Spiel zum Film …", "Tie-in game …") };
                    var map = new List<KeyValuePair<gameScript, bool>>();
                    foreach (var g in games)
                    {
                        opts.Add(g.GetNameSimple()); map.Add(new KeyValuePair<gameScript, bool>(g, false));
                        if (a.Star >= 0) { opts.Add(g.GetNameSimple() + Loc.T($" + Star im Spiel ({G.MoneyShort(Adaptations.StarCost(a))})", $" + star in the game ({G.MoneyShort(Adaptations.StarCost(a))})")); map.Add(new KeyValuePair<gameScript, bool>(g, true)); }
                    }
                    var aa = a;
                    UiKit.Dropdown(act, opts, 0, v => { if (v > 0) Result(Adaptations.AttachTieIn(aa, map[v - 1].Key, map[v - 1].Value), Loc.T("Spiel verknüpft.", "Game linked.")); }, 380);
                }
                else UiKit.Label(act, Tbl.Gray(Loc.T("Spiel zum Film: kein eigenes Spiel in Entwicklung", "tie-in: no own game in development")), 12, 330);
            }
            else if (a.TieInGameId >= 0)
            {
                var g = G.Game(a.TieInGameId);
                UiKit.Label(act, Tbl.Green(Loc.T("Spiel zum Film: ", "Tie-in: ") + (g ? g.GetNameSimple() : "?") + (a.TieInStar ? Loc.T(" (mit Star)", " (with star)") : "")), 13, 360);
            }
        }

        // ================================================================== Neue Verfilmung
        static string TalOpt(Talent t) => t.Name + Tbl.Gray(Loc.T($"  Können {t.Skill:0} · bekannt {t.Fame:0} · Vorlagentreue {t.FanLove:0} · {G.MoneyShort(Film.Fee(t))}", $"  skill {t.Skill:0} · fame {t.Fame:0} · respect for source {t.FanLove:0} · {G.MoneyShort(Film.Fee(t))}"));

        void TalentRow(Transform c, int role, bool series, string none, Func<int> get, Action<int> set)
        {
            var list = Film.Pool(role).Where(Film.Free).ToList();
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
            UiKit.KV(c, Loc.T("Einnahmen", "Income"), _format <= 1 ? Loc.T("50 % der Kinoeinnahmen, 80 % aus Heimkino, TV und Streaming, Merch und Soundtrack", "50% of box office, 80% of home video, TV and streaming, merch and soundtrack")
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
                Tbl.Cell(r, (mine ? "<b>" + f.Title + "</b>" : f.Title) + (f.GameAdapt ? Tbl.Gray(mine ? Loc.T(" · deine Verfilmung", " · your adaptation") : Loc.T(" · Spieleverfilmung", " · game adaptation")) : "") + (f.Animated ? Tbl.Gray(Loc.T(" · Animation", " · animated")) : ""), 360);
                Tbl.Cell(r, f.Studio, 200);
                Tbl.Cell(r, (f.Week + 1).ToString(), 60, true);
                Tbl.Cell(r, G.MoneyShort(f.WeekGross), 120, true);
                Tbl.Cell(r, G.MoneyShort(f.Total), 120, true);
                Tbl.Cell(r, $"{f.Quality:0} %", 70, true);
            }

            UiKit.Header(c, Loc.T("Starttermine der nächsten Monate", "Upcoming releases"), "iconAbgabetermin");
            var up = F.Upcoming.Select(x => new { x.ReleaseWeek, x.Title, x.Studio, x.Budget, x.GameAdapt, Mine = false })
                .Concat(M.Adaptations.Where(a => a.Status == 1 && a.Format <= 1).Select(a => new { a.ReleaseWeek, a.Title, Studio = a.Partner, a.Budget, GameAdapt = true, Mine = true }))
                .Where(x => x.ReleaseWeek <= G.Now + 30).OrderBy(x => x.ReleaseWeek).ToList();
            if (up.Count == 0) UiKit.NoEntry(c, Loc.T("Keine angekündigten Starts.", "No announced releases."));
            foreach (var x in up)
            {
                var r = Tbl.Row(c, x.Mine);
                Tbl.Cell(r, G.DateOf(x.ReleaseWeek), 160);
                Tbl.Cell(r, (x.Mine ? "<b>" + x.Title + "</b>" : x.Title) + (x.GameAdapt ? Tbl.Gray(x.Mine ? Loc.T(" · deine Verfilmung", " · your adaptation") : Loc.T(" · Spieleverfilmung", " · game adaptation")) : ""), 400);
                Tbl.Cell(r, x.Studio, 200);
                double real = x.Budget / Math.Max(0.05, CpiIdx);
                Tbl.Cell(r, real >= 150e6 ? Tbl.Red("Blockbuster") : real >= 60e6 ? Loc.T("groß", "big") : Loc.T("mittel", "mid-size"), 120);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Sommer (Juni/Juli) und Weihnachten bringen die meisten Zuschauer, Januar, Februar und September die wenigsten. Ein Blockbuster in derselben Woche kostet Zuschauer – bei eigenen Projekten und mit Mitsprache kannst du den Starttermin im Reiter „Projekte“ verschieben.",
                "Summer (June/July) and the holidays bring the most viewers, January, February and September the fewest. A blockbuster in the same week costs viewers – for own projects and with a say you can move the date in the \"Projects\" tab.")), 12);
        }

        // ================================================================== Talente
        void Talents(RectTransform body)
        {
            var top = UiKit.HBox(body, 32, 8);
            UiKit.Label(top, Loc.T("Bereich", "Role"), 14, 90);
            UiKit.Dropdown(top, new[] { Film.RoleName(0) + " / Showrunner", Film.RoleName(1), Film.RoleName(2) }, _role, v => { _role = v; Rebuild(); }, 260);
            Tbl.Head(body, Loc.T("Name", "Name"), 240, Loc.T("Können", "Skill"), 70, Loc.T("Bekanntheit", "Fame"), 90, Loc.T("Vorlagentreue", "Source respect"), 110, Loc.T("Gage", "Fee"), 100, Loc.T("Status", "Status"), 200, Loc.T("Hits / Flops / Preise", "Hits / flops / awards"), 160);
            UiKit.Scroll(body, out var c, 2);
            foreach (var t in Film.Pool(_role).ToList())
            {
                var r = Tbl.Row(c, false);
                Tbl.Cell(r, t.Name, 240);
                Tbl.Cell(r, $"{t.Skill:0}", 70, true);
                Tbl.Cell(r, $"{t.Fame:0}", 90, true);
                Tbl.Cell(r, $"{t.FanLove:0}", 110, true);
                Tbl.Cell(r, G.MoneyShort(Film.Fee(t)), 100, true);
                var bound = M.Adaptations.FirstOrDefault(a => a.Status == 1 && (a.Director == t.Id || a.Writer == t.Id || a.Star == t.Id));
                Tbl.Cell(r, Film.Free(t) ? Tbl.Green(Loc.T("frei", "available")) : Tbl.Gray(Loc.T($"gebunden bis {G.MonthYear(t.BusyUntil)}", $"booked until {G.MonthYear(t.BusyUntil)}") + (bound != null ? " (" + bound.Title + ")" : "")), 200);
                Tbl.Cell(r, $"{t.Hits} / {t.Flops} / {t.Wins}", 160);
            }
            if (Film.RealOn)
                UiKit.Para(body, Tbl.Gray(Loc.T($"{Film.Pool(_role).Count()} Leute in diesem Bereich. Echte Filmleute kommen ab ihrem Karrierestart dazu und bleiben für immer; ihre Bekanntheit folgt grob der echten Laufbahn. Können bringt Kritiken, Bekanntheit der Hauptrolle füllt die Kinos, Vorlagentreue des Drehbuchs macht Fans glücklich. Hits, Flops und Preise – auch in Filmen anderer Studios – verschieben die Werte. Können und Bekanntheit sind Spielwerte, keine Urteile über die Personen.",
                    $"{Film.Pool(_role).Count()} people in this role. Real film people join from the start of their career and stay for good; their fame roughly follows their real career. Skill brings reviews, a famous lead fills cinemas, the writer's respect for the source keeps fans happy. Hits, flops and awards – also in other studios' films – shift the values. Skill and fame are game values, not judgements of the people.")), 12);
            else
                UiKit.Para(body, Tbl.Gray(Loc.T("Können bringt Kritiken, Bekanntheit der Hauptrolle füllt die Kinos, Vorlagentreue des Drehbuchs macht Fans glücklich. Hits und Preise machen Leute bekannter und teurer. Jedes Jahr hören einige auf und Neue kommen dazu.",
                    "Skill brings reviews, a famous lead fills cinemas, the writer's respect for the source keeps fans happy. Hits and awards make people more famous and pricier. Each year some retire and newcomers arrive.")), 12);
        }

        // ================================================================== Filmstudio & Universen
        void Studio(RectTransform body)
        {
            UiKit.Scroll(body, out var c, 4);
            UiKit.Header(c, Loc.T("Eigenes Filmstudio", "Own film studio"), "iconMoCap1");
            if (!Film.HasStudio)
            {
                if (G.Year < Film.StudioFrom) { UiKit.Para(c, Tbl.Gray(Loc.T($"Ein eigenes Filmstudio geht ab {Film.StudioFrom}.", $"An own film studio is possible from {Film.StudioFrom}.")), 13); }
                else
                {
                    UiKit.Para(c, Loc.T("Mit eigenem Studio produzierst du selbst: Du trägst Budget und Risiko, bekommst dafür die Kinoeinnahmen, die ganze Verwertung und kannst Filmuniversen aufbauen und fremde Marken verfilmen.", "With your own studio you produce yourself: you carry budget and risk, and in return get the box office, all later windows, and can build film universes and adapt other brands."), 13);
                    var row = UiKit.HBox(c, 32, 8);
                    UiKit.Label(row, Loc.T("Gründen", "Found"), 14, 120);
                    UiKit.Input(row, _studioName, v => _studioName = v, 300, 30, G.CompanyName + " Pictures");
                    UiKit.Button(row, Loc.T($"Gründen ({G.MoneyShort(Film.FoundCost())})", $"Found ({G.MoneyShort(Film.FoundCost())})"), () => Result(Film.Found(_studioName), Loc.T("Filmstudio gegründet.", "Film studio founded.")), 240, 30,
                        Loc.T("Startet klein (eine Produktion gleichzeitig) mit wenig Ruf.", "Starts small (one production at a time) with little reputation."));
                    var offers = Film.Offers().ToList();
                    if (offers.Count > 0)
                    {
                        UiKit.Label(c, "<b>" + Loc.T("Oder ein bestehendes Studio kaufen", "Or buy an existing studio") + "</b>", 14);
                        foreach (var o in offers)
                        {
                            var r = UiKit.Row(c, 32);
                            UiKit.Label(r, "<b>" + o.Name + "</b>", 14, 260);
                            UiKit.Label(r, Loc.T($"Stufe {o.Level} · Ruf {o.Rep:0}", $"level {o.Level} · reputation {o.Rep:0}"), 13, 220);
                            var oo = o;
                            UiKit.Button(r, Loc.T($"Kaufen ({G.MoneyShort(Film.OfferPrice(o))})", $"Buy ({G.MoneyShort(Film.OfferPrice(o))})"), () => Result(Film.Buy(oo), Loc.T("Studio übernommen.", "Studio acquired.")), 240, 28);
                        }
                    }
                }
            }
            else
            {
                var s = F.Studio;
                UiKit.KV(c, Loc.T("Name", "Name"), "<b>" + s.Name + "</b>" + (s.BoughtFrom != "" ? Tbl.Gray(Loc.T(" (übernommen)", " (acquired)")) : ""), 260);
                UiKit.KV(c, Loc.T("Ausbaustufe", "Level"), Loc.T($"{s.Level} von 3 – {Film.OwnRunning} von {Film.Capacity} Produktionen laufen", $"{s.Level} of 3 – {Film.OwnRunning} of {Film.Capacity} productions running"), 260);
                UiKit.KV(c, Loc.T("Ruf", "Reputation"), $"{s.Reputation:0} / 100" + Tbl.Gray(Loc.T("  (Hits und Preise heben ihn, Flops senken ihn; bestimmt Qualität und Reichweite)", "  (hits and awards raise it, flops lower it; drives quality and reach)")), 260);
                UiKit.KV(c, Loc.T("Gemeinkosten", "Overhead"), G.MoneyShort(Film.Overhead()) + Loc.T(" pro Monat", " per month"), 260);
                UiKit.KV(c, Loc.T("Investiert / Kinoeinnahmen gesamt", "Invested / box office total"), G.MoneyShort(s.Invested) + " / " + G.MoneyShort(F.BoxOfficeTotal), 260);
                if (s.Level < 3) UiKit.Button(c, Loc.T($"Ausbauen auf Stufe {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})", $"Expand to level {s.Level + 1} ({G.MoneyShort(Film.UpgradeCost())})"), () => Result(Film.Upgrade(), Loc.T("Studio ausgebaut.", "Studio expanded.")), 340, 30,
                    Loc.T("Eine Produktion mehr gleichzeitig, mehr Reichweite, höhere Gemeinkosten.", "One more production at a time, more reach, higher overhead."));
            }

            UiKit.Header(c, Loc.T("Filmuniversen", "Film universes"), "iconIP");
            UiKit.Para(c, Tbl.Gray(Loc.T("Ein Universum verbindet mehrere deiner Marken. Erfolge bauen Vorfreude auf (mehr Zuschauer für den nächsten Teil), zu viele Teile in kurzer Zeit führen zu Ermüdung. Hat eine zweite Marke eine eigene Verfilmung im Universum, sind Crossover möglich (+25 % Zuschauer, beide Marken profitieren).",
                "A universe links several of your brands. Successes build anticipation (more viewers for the next entry), too many entries in a short time cause fatigue. Once a second brand had its own adaptation in the universe, crossovers become possible (+25% viewers, both brands benefit).")), 12);
            if (!Film.HasStudio) { UiKit.Para(c, Tbl.Gray(Loc.T("Universen brauchen ein eigenes Filmstudio.", "Universes need your own film studio.")), 12); return; }
            var mine = Adaptations.MyIps().OrderByDescending(Adaptations.IpScore).ToList();
            var free = mine.Where(g => Film.UniverseOf(g.myID) == null).ToList();
            foreach (var u in F.Universes)
            {
                var r = UiKit.Row(c, 40);
                UiKit.Label(r, "<b>" + u.Name + "</b>\n" + Tbl.Gray(string.Join(", ", u.Ips.Select(i => { var g = G.Game(i); return g ? g.GetIpName() : "?"; }))), 13, 460);
                UiKit.Label(r, Loc.T($"Vorfreude {u.Hype:0}\nErmüdung {u.Fatigue:0}", $"Hype {u.Hype:0}\nFatigue {u.Fatigue:0}"), 13, 130);
                UiKit.Label(r, Loc.T($"{u.Entries} Teil(e)", $"{u.Entries} entr(ies)"), 13, 100);
                if (free.Count > 0)
                {
                    var uu = u;
                    var opts = new List<string> { Loc.T("Marke hinzufügen …", "Add brand …") };
                    opts.AddRange(free.Select(g => g.GetIpName()));
                    UiKit.Dropdown(r, opts, 0, v => { if (v > 0) Result(Film.AddToUniverse(uu, free[v - 1]), Loc.T("Marke hinzugefügt.", "Brand added.")); }, 300);
                }
            }
            if (free.Count > 0)
            {
                if (!free.Any(g => g.myID == _uniIp)) _uniIp = free[0].myID;
                var row = UiKit.HBox(c, 32, 8);
                UiKit.Label(row, Loc.T("Neues Universum", "New universe"), 14, 160);
                UiKit.Input(row, _uniName, v => _uniName = v, 260, 30, Loc.T("Name", "Name"));
                UiKit.Dropdown(row, free.Select(g => g.GetIpName()).ToList(), free.FindIndex(g => g.myID == _uniIp), v => _uniIp = free[v].myID, 260);
                UiKit.Button(row, Loc.T("Anlegen", "Create"), () => { var g = G.Game(_uniIp); Result(Film.CreateUniverse(_uniName, g), Loc.T("Universum angelegt.", "Universe created.")); _uniName = ""; }, 140, 30);
            }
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

            UiKit.Header(c, Loc.T("Filmrechte an fremden Marken", "Film rights to other brands"), "iconIP");
            var own = F.Rights.Where(r => r.UntilWeek >= G.Now).ToList();
            foreach (var x in own)
            {
                var r = Tbl.Row(c, true);
                Tbl.Cell(r, "<b>" + x.IpName + "</b>", 300);
                Tbl.Cell(r, G.PubName(x.OwnerId), 240);
                Tbl.Cell(r, Loc.T($"Rechte bis {G.MonthYear(x.UntilWeek)}", $"rights until {G.MonthYear(x.UntilWeek)}"), 220);
                Tbl.Cell(r, Loc.T("bezahlt ", "paid ") + G.MoneyShort(x.Paid), 160, true);
            }
            if (!Film.HasStudio) { UiKit.Para(c, Tbl.Gray(Loc.T("Fremde Marken verfilmt nur ein eigenes Filmstudio (Reiter „Filmstudio“).", "Only your own film studio can adapt other brands (tab \"Film studio\").")), 12); return; }
            var market = Film.RightsMarket().ToList();
            if (market.Count == 0) UiKit.NoEntry(c, Loc.T("Gerade sind keine interessanten Filmrechte frei.", "No interesting film rights are available right now."));
            else Tbl.Head(c, Loc.T("Marke", "Brand"), 300, Loc.T("Besitzer", "Owner"), 240, Loc.T("Stärke", "Strength"), 80, Loc.T("Preis (8 Jahre)", "Price (8 years)"), 140);
            foreach (var ip in market)
            {
                var r = Tbl.Row(c, false);
                Tbl.Cell(r, ip.GetIpName(), 300);
                Tbl.Cell(r, G.PubName(ip.ownerID), 240);
                Tbl.Cell(r, $"{Adaptations.IpScore(ip):0}", 80, true);
                Tbl.Cell(r, G.MoneyShort(Film.RightsPrice(ip)), 140, true);
                var g = ip;
                UiKit.Button(r, Loc.T("Rechte kaufen", "Buy rights"), () => Result(Film.BuyRights(g), Loc.T("Filmrechte gesichert.", "Film rights secured.")), 160, 24);
            }
            UiKit.Para(c, Tbl.Gray(Loc.T("Mit den Rechten darfst du die Marke acht Jahre lang im eigenen Studio verfilmen. 3 % der Kinoeinnahmen gehen an den Besitzer, Merch und der Verkaufsschub der Spiele gehören ihm.", "The rights let you adapt the brand in your own studio for eight years. 3% of the box office goes to the owner; merch and the game sales boost are theirs.")), 12);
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
