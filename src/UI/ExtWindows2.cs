using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    // =========================================================================== Studios gründen
    public class StudiosWindow : ModWindow
    {
        protected override string Title => Loc.T("Studios gründen", "Found studios");
        protected override string IconName => "iconFirmaAufwerten";
        int _city = 7, _size = 1, _genre = -1; string _name = "";

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Studios.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Neues Studio", "New studio"), Loc.T("Meine Studios", "My studios") });
            if (Tab == 0) Found(body); else Mine(body);
        }

        void Found(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.VBox(cols, 6, 0, 560, 0);
            var right = UiKit.VBox(cols, 5);
            var cities = Studios.Cities;
            DropRow(left, Loc.T("Standort", "Location"), cities.Select(c => c.Name + " (" + Econ.CountryName(c.Country) + ")").ToList(), _city, v => { _city = v; Rebuild(); }, 160, 360);
            DropRow(left, Loc.T("Größe", "Size"), Enumerable.Range(0, 3).Select(Studios.SizeLabel).ToList(), _size, v => { _size = v; Rebuild(); }, 160, 360);
            var genres = Enumerable.Range(0, G.Genres.genres_UNLOCK.Length).Where(i => G.Genres.genres_UNLOCK[i]).ToList();
            if (_genre < 0 && genres.Count > 0) _genre = genres[0];
            DropRow(left, Loc.T("Schwerpunkt-Genre", "Focus genre"), genres.Select(G.GenreName).ToList(), Math.Max(0, genres.IndexOf(_genre)), v => _genre = genres[v], 160, 360);
            var nr = UiKit.HBox(left, 30, 8);
            UiKit.Label(nr, Loc.T("Name", "Name"), 14, 160);
            if (string.IsNullOrEmpty(_name)) _name = G.CompanyName + " " + cities[_city].Name;
            UiKit.Input(nr, _name, s => _name = s ?? "", 360, 30);
            UiKit.BigButton(left, Loc.T("Studio gründen", "Found studio"), "iconFirmaAufwerten", () => { string e = Studios.Found(_city, _size, _name, _genre); if (e == null) { _name = ""; Tab = 1; } Result(e, Loc.T("Studio gegründet.", "Studio founded.")); }, 300, 38);

            var c = cities[_city];
            double y = G.YearF;
            double rate = Studios.SubsidyRate(c, y, out string sname);
            UiKit.Header(right, c.Name, "iconInfo");
            UiKit.KV(right, Loc.T("Lohnniveau (USA = 100)", "Wage level (USA = 100)"), (Studios.WageRel(c, y) * 100).ToString("0"), 240);
            UiKit.KV(right, Loc.T("Durchschnittsgehalt Entwickler", "Average developer salary"), G.MoneyShort(Studios.LocalWage(c)) + Loc.T(" pro Jahr", " per year"), 240);
            double eff = G.Clamp(Math.Pow(0.75 / Math.Max(0.05, Studios.WageRel(c, y)), 0.5), 0.7, 1.6);
            UiKit.KV(right, Loc.T("Budget-Effizienz", "Budget efficiency"), G.Colored(G.Pct(eff - 1, 0, true), eff - 1), 240);
            UiKit.KV(right, Loc.T("Förderung", "Incentive"), rate > 0 ? G.Pct(rate, 1) + Loc.T(" der Ausgaben", " of spending") : Loc.T("keine", "none"), 240);
            if (rate > 0) UiKit.Label(right, Tbl.Gray(sname), 12);
            UiKit.KV(right, Loc.T("Gründungskosten", "Founding cost"), "<b>" + G.MoneyShort(Studios.FoundCost(c, _size)) + "</b>", 240);
            var site = new StudioSite { City = _city, Headcount = Studios.Sizes[_size] };
            UiKit.KV(right, Loc.T("Kosten ohne Auftrag", "Cost without an order"), G.MoneyShort(Studios.IdleCostMonthly(site)) + Loc.T(" pro Monat", " per month"), 240);
            UiKit.Para(right, Tbl.Gray(Loc.T("Das Studio wird eine Tochterfirma und arbeitet nur auf Auftrag. Aufträge zahlen die Teams; ohne Auftrag laufen etwa 70 % der Gehälter weiter. Förderungen werden im Januar auf die Ausgaben des Vorjahres ausgezahlt.",
                                                "The studio becomes a subsidiary and only works on orders. Orders pay the teams; without one about 70% of salaries keep running. Incentives are paid in January on the previous year's spending.")), 12);
        }

        void Mine(RectTransform body)
        {
            var X = State.S.X;
            Tbl.Head(body, Loc.T("Studio", "Studio"), 220, Loc.T("Standort", "Location"), 140, Loc.T("Leute", "Staff"), 60, Loc.T("Effizienz", "Efficiency"), 80, Loc.T("Förderung ges.", "Incentives"), 110, Loc.T("Leerlauf ges.", "Idle cost"), 110, Loc.T("Status", "Status"), 110, "", 120);
            UiKit.Scroll(body, out var c, 2);
            if (X.Sites.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine selbst gegründeten Studios.", "No self-founded studios yet."));
            foreach (var s in X.Sites.Values.ToList())
            {
                var p = G.Pub(s.PubId); if (!p) continue;
                var city = Studios.Cities[G.Clamp(s.City, 0, Studios.Cities.Length - 1)];
                var r = Tbl.Row(c);
                Tbl.Cell(r, p.GetName(), 220); Tbl.Cell(r, city.Name, 140); Tbl.Cell(r, s.Headcount.ToString(), 60);
                Tbl.Cell(r, G.Pct(Studios.BudgetEfficiency(s.PubId) - 1, 0, true), 80); Tbl.Cell(r, G.MoneyShort(s.SubsidyTotal), 110); Tbl.Cell(r, G.MoneyShort(s.IdleCostTotal), 110);
                var ao = Subsidiaries.ActiveOrder(s.PubId);
                Tbl.Cell(r, ao != null ? Loc.T("beschäftigt", "busy") : Tbl.Red(Loc.T("ohne Auftrag", "idle")), 110);
                int pid = s.PubId;
                UiKit.Button(r, Loc.T("Auftrag", "Order"), () => { Windows.Order.OpenFor(pid); }, 110, 24);
            }
        }
    }

    // =========================================================================== Releasekalender
    public class CalendarWindow : ModWindow
    {
        protected override string Title => Loc.T("Konzern-Releasekalender", "Group release calendar");
        protected override string IconName => "iconAbgabetermin";

        protected override void Build(RectTransform body)
        {
            UiKit.Para(body, Loc.T("Eigene und Tochter-Releases sowie große Konkurrenztitel der nächsten zwölf Monate. Erscheinen zwei eigene Spiele desselben Genres binnen drei Wochen, kannibalisieren sie sich (−8 %); ein großer Konkurrenztitel im gleichen Genre kostet etwa 6 %.",
                                   "Own and subsidiary releases plus big rival titles for the next twelve months. Two own games of the same genre within three weeks cannibalise each other (−8%); a big rival title in the same genre costs about 6%."), 12);
            Tbl.Head(body, Loc.T("Termin", "Date"), 90, Loc.T("Titel", "Title"), 250, Loc.T("Studio", "Studio"), 170, "Genre", 110, Loc.T("Größe", "Size"), 70, "Hype", 50, Loc.T("Kollision", "Clash"), 110, "", 170);
            UiKit.Scroll(body, out var c, 2);
            var list = Calendar.Upcoming(52);
            if (list.Count == 0) UiKit.NoEntry(c, Loc.T("Keine Releases geplant.", "No releases planned."));
            foreach (var e in list)
            {
                var r = Tbl.Row(c, e.Mine);
                string when = e.Week < 0 ? Loc.T($"offen ({e.Progress * 100:0} %)", $"open ({e.Progress * 100:0}%)") : Loc.T($"in {e.Week - G.Now} Wo.", $"in {e.Week - G.Now} wk");
                Tbl.Cell(r, when, 90);
                Tbl.Cell(r, (e.Mine ? "<b>" : "") + e.Name + (e.Mine ? "</b>" : ""), 250);
                Tbl.Cell(r, e.Studio, 170); Tbl.Cell(r, e.Genre >= 0 ? G.GenreName(e.Genre) : "", 110); Tbl.Cell(r, G.SizeName(e.Size), 70); Tbl.Cell(r, e.Hype.ToString("0"), 50);
                Tbl.Cell(r, e.Mine && e.Clash < 0.999 ? Tbl.Red(G.Pct(e.Clash - 1, 0, true)) : "", 110);
                if (e.Sub && e.OrderId >= 0)
                {
                    var o = State.S.Orders.FirstOrDefault(x => x.Id == e.OrderId);
                    UiKit.Button(r, "+4", () => Result(Calendar.Postpone(o, 4), Loc.T("Verschoben.", "Delayed.")), 50, 24, Loc.T("Um 4 Wochen verschieben", "Delay by 4 weeks"));
                    UiKit.Button(r, "+8", () => Result(Calendar.Postpone(o, 8), Loc.T("Verschoben.", "Delayed.")), 50, 24, Loc.T("Um 8 Wochen verschieben", "Delay by 8 weeks"));
                }
            }
        }
    }

    // =========================================================================== Plattformen & Abodienste
    public class PlatformWindow : ModWindow
    {
        protected override string Title => Loc.T("Plattform-Deals & Abodienste", "Platform deals & subscriptions");
        protected override string IconName => "iconGamePass";

        protected override void Build(RectTransform body)
        {
            if (!Cfg.PlatformDeals.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Plattform-Deals", "Platform deals"), Loc.T("Abodienste", "Subscription services") });
            if (Tab == 0) Deals(body); else Services_(body);
        }

        void Deals(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Para(body, Loc.T("Plattformhalter, Stores und Abodienste melden sich bei eigenen Spielen in Entwicklung (ab etwa 30 % Fortschritt und etwas Hype) mit Angeboten: Co-Marketing (ab 1985), Exklusivinhalte (ab 1995), PC-Store-Exklusivität (ab 2019) und Day-One im Abo (ab 2014/2017). Die Angebote erscheinen als Ereignisse.",
                                   "Platform holders, stores and subscription services approach you about own games in development (from about 30% progress with some hype): co-marketing (from 1985), exclusive content (from 1995), PC store exclusivity (from 2019) and day one in subscriptions (from 2014/2017). Offers appear as events."), 12);
            Tbl.Head(body, Loc.T("Spiel", "Game"), 220, Loc.T("Art", "Type"), 210, Loc.T("Partner", "Partner"), 170, Loc.T("Zahlung", "Payment"), 100, Loc.T("Wirkung", "Effect"), 80, Loc.T("Status", "Status"), 120);
            UiKit.Scroll(body, out var c, 2);
            if (X.PlatDeals.Count == 0) UiKit.NoEntry(c, Loc.T("Noch keine Deals.", "No deals yet."));
            foreach (var d in Enumerable.Reverse(X.PlatDeals))
            {
                var g = G.Game(d.GameId);
                var r = Tbl.Row(c, d.Status == 1);
                Tbl.Cell(r, g ? g.GetNameSimple() : "?", 220); Tbl.Cell(r, PlatformDeals.KindName(d.Kind), 210); Tbl.Cell(r, d.Partner, 170); Tbl.Cell(r, G.MoneyShort(d.Payment), 100);
                Tbl.Cell(r, G.Colored(G.Pct(d.DemandMod - 1, 0, true), d.DemandMod - 1), 80);
                string st = d.Status == 1 ? (d.StartWeek < 0 ? Loc.T("ab Release", "from release") : Loc.T($"noch {Math.Max(0, d.Weeks - (G.Now - d.StartWeek))} Wo.", $"{Math.Max(0, d.Weeks - (G.Now - d.StartWeek))} wk left")) : d.Status == 3 ? Tbl.Red(Loc.T("gebrochen", "breached")) : Loc.T("erfüllt", "fulfilled");
                Tbl.Cell(r, st, 120);
            }
        }

        void Services_(RectTransform body)
        {
            var X = State.S.X;
            Services.Ensure();
            if (PassDeals.PassActive)
            {
                var gp = G.Pass;
                UiKit.KV(body, Loc.T("Dein Pass", "Your pass"), gp.GetName() + " · " + G.Num(gp.gamePass_Abos) + Loc.T(" Abonnenten", " subscribers") + " · " + Loc.T("Attraktivität ", "appeal ") + State.S.PassInfo.Attractiveness.ToString("0"), 200);
                UiKit.KV(body, Loc.T("Abwanderung durch Konkurrenz", "Churn from competition"), G.Num(Services.CompetitionChurn(State.S.PassInfo.Attractiveness)) + Loc.T(" pro Woche", " per week"), 200);
            }
            else UiKit.Label(body, Tbl.Gray(Loc.T("Du betreibst noch keinen eigenen Abodienst.", "You don't run your own subscription service yet.")), 13);
            UiKit.Para(body, Tbl.Gray(Loc.T("Konkurrenten bieten bei Gamepass-Lizenzen mit (höhere Preise für begehrte Titel) und kaufen sich mit Day-One-Deals bei deinen Spielen ein. Verlässt ein großer Titel deinen Pass, kündigen Abonnenten.", "Rivals bid for game pass licences (higher prices for sought-after titles) and buy day-one deals for your games. When a big title leaves your pass, subscribers cancel.")), 12);
            Tbl.Head(body, Loc.T("Dienst", "Service"), 220, Loc.T("Betreiber", "Owner"), 200, Loc.T("Start", "Launch"), 70, Loc.T("Abonnenten", "Subscribers"), 120, Loc.T("Preis/Monat", "Price/month"), 100, Loc.T("Bibliothek", "Library"), 160);
            UiKit.Scroll(body, out var c, 2);
            foreach (var s in X.Services.OrderByDescending(x => x.Active).ThenBy(x => x.LaunchYear))
            {
                var r = Tbl.Row(c, s.Active);
                Tbl.Cell(r, s.Name, 220); Tbl.Cell(r, s.OwnerId >= 0 ? G.PubName(s.OwnerId) : "–", 200); Tbl.Cell(r, s.LaunchYear.ToString(), 70);
                Tbl.Cell(r, s.Active ? G.Num((long)s.Subs) : Tbl.Gray(G.Year < s.LaunchYear ? Loc.T("noch nicht", "not yet") : Loc.T("eingestellt", "closed")), 120);
                Tbl.Cell(r, "$" + (s.Price * Econ.Cpi()).ToString("0"), 100);
                UiKit.Bar(r, (float)(s.Strength / 100), UiKit.ValueColor(s.Strength / 100), s.Strength.ToString("0"), 150, 16);
            }
        }
    }

    // =========================================================================== Seasons
    public class SeasonsWindow : ModWindow
    {
        protected override string Title => Loc.T("Live-Service & Seasons", "Live service & seasons");
        protected override string IconName => "iconGameUpdate";

        protected override void Build(RectTransform body)
        {
            var X = State.S.X;
            if (!Cfg.Seasons.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            UiKit.Para(body, Loc.T($"Modell {G.Year}: {Seasons.ModelName} für etwa {G.MoneyShort(Seasons.PricePerSeason)}. Eine Season dauert {Seasons.DevWeeksDefault} Wochen Entwicklung und {Seasons.LiveWeeksDefault} Wochen Laufzeit. Einnahmen hängen an den aktiven Spielern: Online-Spiele halten Spieler lange, reine Einzelspieler-Titel lohnen sich selten. Für Spiele deiner Töchter wird ein Auftrag erteilt.",
                                   $"Model {G.Year}: {Seasons.ModelName} for about {G.MoneyShort(Seasons.PricePerSeason)}. A season takes {Seasons.DevWeeksDefault} weeks of development and runs {Seasons.LiveWeeksDefault} weeks. Revenue depends on active players: online games keep players long, pure single-player titles rarely pay off. For your subsidiaries' games an order is placed."), 12);
            Tbl.Head(body, Loc.T("Spiel", "Game"), 240, Loc.T("Alter", "Age"), 60, Loc.T("Aktive Spieler", "Active players"), 120, Loc.T("Erlös/Season", "Revenue/season"), 120, Loc.T("Kosten/Season", "Cost/season"), 120, Loc.T("Status", "Status"), 130, "", 130);
            UiKit.Scroll(body, out var c, 2);
            var games = G.AllGames.Where(g => Seasons.IsOwnGame(g) && !g.inDevelopment && (g.isOnMarket || (State.S.Catalog.TryGetValue(g.myID, out var e) && !e.Withdrawn)) && !g.typ_addon && !g.typ_addonStandalone && !g.typ_bundle && !g.typ_goty)
                .OrderByDescending(g => Seasons.ActivePlayers(g)).Take(40).ToList();
            if (games.Count == 0) UiKit.NoEntry(c, Loc.T("Keine eigenen Spiele im Handel oder Katalog.", "No own games on sale or in the catalogue."));
            foreach (var g in games)
            {
                var run = Seasons.Running(g.myID);
                var r = Tbl.Row(c, run != null);
                Tbl.Cell(r, g.GetNameSimple(), 240); Tbl.Cell(r, Seasons.AgeYears(g).ToString("0.0") + Loc.T(" J.", " y"), 60);
                Tbl.Cell(r, G.Num((long)Seasons.ActivePlayers(g)), 120);
                double q = 60; try { q = 48 + G.M.GetStudioLevel(G.M.studioPoints) * 3.5; } catch { }
                double rev = Seasons.ExpectedRevenue(g, q);
                double cost = Seasons.SeasonCost(g.gameSize);
                Tbl.Cell(r, G.Colored(G.MoneyShort(rev), rev - cost), 120); Tbl.Cell(r, G.MoneyShort(cost), 120);
                Tbl.Cell(r, run == null ? "" : run.Status == 0 ? Loc.T($"in Arbeit (S{run.Number})", $"in production (S{run.Number})") : Loc.T($"live (S{run.Number})", $"live (S{run.Number})"), 130);
                var gg = g;
                if (run == null) { var b = UiKit.Button(r, Loc.T("Season starten", "Start season"), () => Result(Seasons.StartOwn(gg), Loc.T("Season beauftragt.", "Season commissioned.")), 125, 24); if (!Seasons.CanHaveSeason(g, out _)) UiKit.SetInteractable(b, false); }
                else if (run.StudioId < 0) { var rr = run; UiKit.Button(r, Loc.T("Abbrechen", "Cancel"), () => { Seasons.Cancel(rr); Rebuild(); }, 125, 24); }
            }
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Abgeschlossene Seasons", "Completed seasons"), "iconArchiv");
            foreach (var s in Enumerable.Reverse(X.Seasons).Where(x => x.Status >= 2).Take(20))
            {
                var g = G.Game(s.GameId);
                UiKit.Label(c, $"{(g ? g.GetNameSimple() : "?")} S{s.Number}: " + Loc.T($"Einnahmen {G.MoneyShort(s.Revenue)}, Kosten {G.MoneyShort(s.Spent)}, Qualität {s.Quality:0}", $"revenue {G.MoneyShort(s.Revenue)}, cost {G.MoneyShort(s.Spent)}, quality {s.Quality:0}") + (s.Status == 3 ? Tbl.Red(Loc.T(" (abgebrochen)", " (cancelled)")) : ""), 12);
            }
        }
    }

    // =========================================================================== Belegschaft
    public class WorkforceWindow : ModWindow
    {
        protected override string Title => Loc.T("Belegschaft", "Workforce");
        protected override string IconName => "iconPersonal";
        static readonly double[] Pools = { 0.005, 0.01, 0.02, 0.03 };
        int _pool = 1;

        protected override void Build(RectTransform body)
        {
            if (!Cfg.Workforce.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            TabBar(body, new[] { Loc.T("Entlassungen", "Layoffs"), Loc.T("Remote-Arbeit", "Remote work"), Loc.T("Mitarbeiterbeteiligung", "Employee equity") });
            if (Tab == 0) Layoffs(body); else if (Tab == 1) Remote(body); else Equity(body);
        }

        void Layoffs(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 4);
            UiKit.Para(c, Loc.T("Entlassen wird wie gewohnt über das Personalmenü des Spiels. Der Mod bucht dabei die Abfindung nach dem Recht deines Firmensitzes. Massenentlassungen kosten Ansehen und Motivation; 2023/24 erlebte die Branche eine Entlassungswelle, die Empörung ist dann geringer.",
                                "Fire people as usual via the game's staff menu. The mod books severance according to the law of your headquarters. Mass layoffs cost reputation and morale; in 2023/24 the industry saw a layoff wave, so outrage is smaller then."), 13);
            UiKit.KV(c, Loc.T("Firmensitz", "Headquarters"), Econ.CountryName(G.CountryId), 260);
            DropRow(c, Loc.T("Abfindungspolitik", "Severance policy"), new List<string> { Loc.T("Gesetzliches Minimum", "Legal minimum"), Loc.T("Branchenüblich", "Industry standard"), Loc.T("Großzügig", "Generous") }, Workforce.Generosity, v => { Workforce.Generosity = v; Rebuild(); }, 260, 260);
            int n = Math.Max(1, Staff.Workers.Count());
            foreach (int k in new[] { 1, Math.Max(2, n / 10), Math.Max(3, n / 4) }.Distinct())
            {
                double total = Workforce.LayoffPreview(k, out string rule, out double per);
                UiKit.KV(c, Loc.T($"{k} Person(en) entlassen", $"Lay off {k} person(s)"), G.MoneyShort(total) + Tbl.Gray(Loc.T($"  (≈ {G.MoneyShort(per)} je Person)", $"  (≈ {G.MoneyShort(per)} each)")), 260);
                if (k == 1) UiKit.Label(c, Tbl.Gray(rule), 12);
            }
            if (Workforce.Generosity == 0 && (G.CountryId == 5 || G.CountryId == 6 || G.CountryId == 1)) UiKit.Label(c, Tbl.Red(Loc.T("Beim gesetzlichen Minimum drohen Kündigungsschutzklagen.", "At the legal minimum, unfair dismissal claims are likely.")), 12);
            UiKit.KV(c, Loc.T("Ruf als Arbeitgeber (Belastung)", "Employer stigma"), X.LayoffStigma.ToString("0") + " / 100", 260);
            UiKit.Separator(c);
            UiKit.Header(c, Loc.T("Bisherige Entlassungen", "Past layoffs"), "iconArchiv");
            if (X.Layoffs.Count == 0) UiKit.NoEntry(c, Loc.T("Keine.", "None."));
            foreach (var l in Enumerable.Reverse(X.Layoffs).Take(15))
                UiKit.Label(c, $"{l.Week / 48}: " + Loc.T($"{l.Count} Person(en), Abfindungen {G.MoneyShort(l.Severance)}", $"{l.Count} person(s), severance {G.MoneyShort(l.Severance)}"), 12);
        }

        void Remote(RectTransform body)
        {
            var X = State.S.X;
            UiKit.Scroll(body, out var c, 5);
            UiKit.Para(c, Loc.T("Mit der Pandemie wird Remote-Arbeit ab 2020 normal. Weniger Büro senkt die Betriebskosten, die Zusammenarbeit leidet etwas, die Zufriedenheit steigt. Eine Rückkehr ins Büro sorgt für Unmut.",
                                "With the pandemic, remote work becomes normal from 2020. Less office cuts operating costs, collaboration suffers a little, satisfaction rises. A return to office causes discontent."), 13);
            UiKit.KV(c, Loc.T("Aktuelles Modell", "Current model"), Workforce.RemoteName(X.Remote), 240);
            for (int m = 0; m < 3; m++)
            {
                int mm = m;
                string eff = m == 0 ? Loc.T("Betriebskosten 100 %, Tempo 100 %", "Operating costs 100%, speed 100%") : m == 1 ? Loc.T("Betriebskosten −15 %, Tempo −1 %, Motivation leicht +", "Operating costs −15%, speed −1%, morale slightly +") : Loc.T("Betriebskosten −35 %, Tempo −3 %, Motivation +, Pauschale 40 $ pro Kopf und Monat", "Operating costs −35%, speed −3%, morale +, $40 stipend per head per month");
                var row = UiKit.HBox(c, 32, 8);
                var b = UiKit.Button(row, Workforce.RemoteName(m), () => Result(Workforce.SetRemote(mm), Loc.T("Umgestellt.", "Switched.")), 240, 30);
                if (m == X.Remote || (m > 0 && !Workforce.RemoteAvailable)) UiKit.SetInteractable(b, false);
                UiKit.Label(row, eff + (m > X.Remote ? Tbl.Gray(Loc.T($"  · Ausstattung {G.MoneyShort(Workforce.SwitchCost(m))}", $"  · equipment {G.MoneyShort(Workforce.SwitchCost(m))}")) : ""), 12);
            }
            if (!Workforce.RemoteAvailable) UiKit.Label(c, Tbl.Gray(Loc.T("Verfügbar ab 2020.", "Available from 2020.")), 13);
            UiKit.KV(c, Loc.T("Faktor Betriebskosten (inkl. COO)", "Operating cost factor (incl. COO)"), G.Pct(Workforce.OfficeCostFactor(), 0), 240);
        }

        void Equity(RectTransform body)
        {
            var e = State.S.X.Equity;
            UiKit.Scroll(body, out var c, 5);
            UiKit.Para(c, Loc.T("Börsennotierte Firmen geben Aktienoptionen oder RSU aus (Verwässerung beim Vesting), private Firmen virtuelle Anteile, die beim Börsengang in Aktien umgewandelt oder bei Auflösung ausgezahlt werden. Vier Jahre Vesting mit einem Jahr Cliff. Beteiligung bindet Leute, steigert die Motivation und dämpft Gehaltsforderungen.",
                                "Listed companies grant options or RSUs (dilution on vesting), private ones virtual shares that convert at an IPO or are paid out on termination. Four-year vesting with a one-year cliff. Equity retains people, lifts morale and dampens pay demands."), 13);
            UiKit.KV(c, Loc.T("Status", "Status"), e.Active ? (e.Kind == 0 ? Loc.T("aktiv – Aktienoptionen/RSU", "active – options/RSUs") : Loc.T("aktiv – virtuelle Anteile", "active – virtual shares")) : Loc.T("kein Programm", "no programme"), 260);
            if (!e.Active)
            {
                DropRow(c, Loc.T("Jährliche Zuteilung", "Annual grant"), Pools.Select(p => G.Pct(p, 1) + Loc.T(" der Anteile", " of shares")).ToList(), _pool, v => _pool = v, 260, 220);
                UiKit.KV(c, Loc.T("Wert der Zuteilung", "Grant value"), G.MoneyShort(Workforce.CompanyValue() * Pools[_pool]) + Loc.T(" pro Jahr", " per year"), 260);
                UiKit.Button(c, Loc.T("Programm starten", "Start programme"), () => Result(Workforce.StartPlan(Pools[_pool])), 220, 32);
            }
            else
            {
                UiKit.KV(c, Loc.T("Jährliche Zuteilung", "Annual grant"), G.Pct(e.PoolPct, 1), 260);
                UiKit.KV(c, Loc.T("Zugeteilt / unverfallbar", "Granted / vested"), G.Pct(e.GrantedPct, 2) + " / " + G.Pct(e.VestedPct, 2), 260);
                UiKit.KV(c, Loc.T("Wirkung auf Gehälter", "Effect on salaries"), G.Pct(Workforce.SalaryFactor - 1, 1, true), 260);
                if (e.Kind == 1) UiKit.KV(c, Loc.T("Verpflichtung aus virtuellen Anteilen", "Virtual share liability"), G.MoneyShort(Workforce.VsopLiability()), 260);
                UiKit.Button(c, Loc.T("Programm beenden", "End programme"), () => Result(Workforce.StopPlan()), 220, 32);
            }
        }
    }

    // =========================================================================== Recht & Jugendschutz
    public class LegalWindow : ModWindow
    {
        protected override string Title => Loc.T("Recht & Jugendschutz", "Legal & age ratings");
        protected override string IconName => "iconAchtung";

        protected override void Build(RectTransform body)
        {
            TabBar(body, new[] { Loc.T("Verfahren", "Cases"), Loc.T("Jugendschutz", "Age ratings") });
            if (Tab == 0) Cases(body); else Age(body);
        }

        void Cases(RectTransform body)
        {
            var X = State.S.X;
            if (!Cfg.Legal.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            Tbl.Head(body, Loc.T("Art", "Type"), 180, Loc.T("Spiel", "Game"), 200, Loc.T("Gegenpartei", "Opponent"), 180, Loc.T("Streitwert", "Claim"), 100, Loc.T("Kosten", "Costs"), 90, Loc.T("Chance", "Chance"), 60, Loc.T("Status", "Status"), 130);
            UiKit.Scroll(body, out var c, 2);
            if (X.Cases.Count == 0) UiKit.NoEntry(c, Loc.T("Keine Rechtsstreitigkeiten.", "No legal disputes."));
            foreach (var k in Enumerable.Reverse(X.Cases).Take(40))
            {
                var g = G.Game(k.GameId);
                var r = Tbl.Row(c, k.Status == 0);
                Tbl.Cell(r, Legal.KindName(k.Kind), 180); Tbl.Cell(r, g ? g.GetNameSimple() : "–", 200); Tbl.Cell(r, k.Other, 180); Tbl.Cell(r, G.MoneyShort(k.Claim), 100); Tbl.Cell(r, G.MoneyShort(k.Costs), 90);
                Tbl.Cell(r, G.Pct(k.WinChance, 0), 60);
                string st = Legal.StatusName(k.Status) + (k.Status != 0 && Math.Abs(k.Result) > 0 ? " (" + G.Colored(G.MoneyShort(k.Result), k.Result) + ")" : "") + (k.Injunction ? Tbl.Red(Loc.T(" · Verfügung", " · injunction")) : "");
                Tbl.Cell(r, st, 130);
            }
        }

        void Age(RectTransform body)
        {
            var X = State.S.X;
            if (!Cfg.AgeRating.Value) UiKit.Label(body, Tbl.Red(Loc.T("In der Konfiguration deaktiviert.", "Disabled in config.")), 14);
            UiKit.Para(body, Loc.T($"Prüfstellen {G.Year}: USK{(G.Year >= 2003 ? " (verbindlich)" : G.Year >= 1994 ? "" : " (noch nicht)")} und {AgeRating.GermanAuthority(G.Year)} in Deutschland, {(G.Year >= 1994 ? "ESRB" : "noch kein Rating")} in den USA, {(G.Year >= 2003 ? "PEGI" : "nationale Stellen")} in Europa. Bei drastischen Spielen fragt der Mod vor dem Release nach einer entschärften Fassung.",
                                   $"Rating bodies {G.Year}: USK{(G.Year >= 2003 ? " (binding)" : G.Year >= 1994 ? "" : " (not yet)")} and {AgeRating.GermanAuthority(G.Year)} in Germany, {(G.Year >= 1994 ? "ESRB" : "no rating yet")} in the US, {(G.Year >= 2003 ? "PEGI" : "national bodies")} in Europe. For extreme games the mod asks about a toned-down version before release."), 12);
            Tbl.Head(body, Loc.T("Spiel", "Game"), 240, Loc.T("Einstufung", "Rating"), 160, Loc.T("Status", "Status"), 380, Loc.T("Nachfrage", "Demand"), 90, "", 130);
            UiKit.Scroll(body, out var c, 2);
            var games = G.AllGames.Where(g => Calendar.IsOwn(g) && g.usk >= 3 && (g.inDevelopment || g.isOnMarket)).Take(40).ToList();
            if (games.Count == 0) UiKit.NoEntry(c, Loc.T("Keine eigenen Spiele ab 16.", "No own games rated 16+."));
            foreach (var g in games)
            {
                X.Age.TryGetValue(g.myID, out var a);
                var r = Tbl.Row(c);
                Tbl.Cell(r, g.GetNameSimple(), 240); Tbl.Cell(r, AgeRating.UskName(g.usk), 160);
                var flags = new List<string>();
                if (g.inDevelopment) flags.Add(Loc.T("in Entwicklung", "in development"));
                if (a != null && a.Cut) flags.Add(Loc.T("entschärft", "toned down"));
                if (a != null && a.IndexedDE) flags.Add(Tbl.Red(Loc.T("indiziert (DE)", "indexed (DE)")));
                if (a != null && a.AdultsOnlyUS) flags.Add(Tbl.Red("AO (US)"));
                if (a != null && a.BannedAU) flags.Add(Tbl.Red(Loc.T("verboten (AU)", "banned (AU)")));
                if (a != null && a.BannedCN) flags.Add(Tbl.Red(Loc.T("nicht in China", "not in China")));
                if (a != null && a.LootboxEU) flags.Add(Tbl.Red(Loc.T("Lootbox-Verbot BE/NL", "loot box ban BE/NL")));
                if (g.inDevelopment) { var risks = AgeRating.Risks(g, a != null && a.Cut); if (risks.Count > 0) flags.Add(Tbl.Gray(Loc.T($"{risks.Count} Risiko(s)", $"{risks.Count} risk(s)"))); }
                Tbl.Cell(r, string.Join(" · ", flags), 380);
                Tbl.Cell(r, a != null && a.Checked ? G.Colored(G.Pct(a.DemandMod - 1, 0, true), a.DemandMod - 1) : "", 90);
                if (g.inDevelopment && g.developerID == G.PlayerId && (a == null || !a.Cut) && g.usk >= 4)
                {
                    var gg = g;
                    UiKit.Button(r, Loc.T($"Entschärfen ({G.MoneyShort(AgeRating.CutCost(g))})", $"Tone down ({G.MoneyShort(AgeRating.CutCost(g))})"), () => { var ai = AgeRating.Info(gg); if (!ai.Cut) { G.Pay(AgeRating.CutCost(gg), Book.MiscExpense, "age.cut"); ai.Cut = true; ai.Decided = true; } Rebuild(); }, 125, 24);
                }
            }
        }
    }
}
