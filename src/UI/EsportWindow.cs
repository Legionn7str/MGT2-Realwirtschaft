using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Realwirtschaft.UI
{
    /// <summary>E-Sport (seit 1.6): Markt, Turniere, Ligen, Szene & Lizenzen, eigene Organisation.</summary>
    public class EsportWindow : ModWindow
    {
        protected override string Title => Loc.T("E-Sport", "Esports");
        protected override string IconName => "iconFanEvent_Meisterschaft";
        protected override Vector2 Size => new Vector2(1180, 790);
        static EsportState E => Esports.E;

        int _game = -1, _tier = 1, _lgGame = -1, _lgFormat = 0, _lgSlots = 10, _league = -1, _roster = -1, _sceneGame = -1;
        float _prizeV = 20, _lgPrizeV = 20, _lgFeeV = 50;
        bool _crowd;
        string _teamName = "";

        protected override void Build(RectTransform body)
        {
            if (!Esports.Enabled) { UiKit.Label(body, Tbl.Red(Loc.T("In diesem Spielstand ausgeschaltet (Feature „E-Sport“).", "Switched off in this save (feature \"Esports\").")), 14); return; }
            if (E == null) { UiKit.Label(body, Loc.T("Noch keine Daten.", "No data yet."), 14); return; }
            TabBar(body, new[] { Loc.T("Übersicht", "Overview"), Loc.T("Turniere", "Tournaments"), Loc.T("Ligen", "Leagues"), Loc.T("Szene & Lizenzen", "Scene & licences"), Loc.T("Eigenes Team", "Own team") });
            if (!Esports.On) { UiKit.Para(body, Loc.T("Die ersten Videospielturniere gibt es ab 1980. Bis dahin ist E-Sport kein Thema.", "The first video game tournaments start in 1980. Until then esports is no topic."), 14); return; }
            switch (Tab)
            {
                case 0: Overview(body); break;
                case 1: Tournaments(body); break;
                case 2: Leagues(body); break;
                case 3: Scene(body); break;
                default: Team(body); break;
            }
        }

        static double PrizeFromV(int tier, float v) => Esports.MinPrize(tier) * Math.Pow(10, v / 100.0 * 1.7);
        static double LgPrizeFromV(int f, float v) => Esports.MinSeasonPrize(f) * Math.Pow(10, v / 100.0 * 1.5);

        List<gameScript> OwnGames() => Esports.OwnEligible().ToList();

        // ================================================================== Übersicht
        void Overview(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 520, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Weltmarkt", "World market"), "iconMarketAnalyse");
            UiKit.KV(left, Loc.T("Ära", "Era"), Esports.EraName(), 250);
            UiKit.KV(left, Loc.T("Umsatz der Branche im Jahr", "Industry revenue per year"), G.MoneyShort(Esports.Market(G.YearF)), 250);
            UiKit.KV(left, Loc.T("Publikum weltweit", "Audience worldwide"), G.Num(Esports.Audience(G.YearF)), 250);
            UiKit.KV(left, Loc.T("Aktive Organisationen", "Active organisations"), EsportData.ActiveOrgs(G.Year).Count().ToString(), 250);
            UiKit.KV(left, Loc.T("Veranstalter", "Organisers"), string.Join(", ", EsportData.ActiveOrganizers(G.Year).Select(o => o.Name).DefaultIfEmpty("–")), 250);
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Dein E-Sport", "Your esports"), "iconFanEvent_Meisterschaft");
            UiKit.KV(left, Loc.T("Einnahmen dieses Jahr / Vorjahr", "Income this year / last year"), G.MoneyShort(E.IncomeYear) + " / " + G.MoneyShort(E.IncomeLastYear), 250);
            UiKit.KV(left, Loc.T("Ausgaben dieses Jahr / Vorjahr", "Spend this year / last year"), G.MoneyShort(E.CostYear) + " / " + G.MoneyShort(E.CostLastYear), 250);
            double res = E.IncomeYear - E.CostYear;
            UiKit.KV(left, Loc.T("Ergebnis dieses Jahr", "Result this year"), res >= 0 ? Tbl.Green(G.MoneyShort(res)) : Tbl.Red(G.MoneyShort(res)), 250);
            UiKit.KV(left, Loc.T("Zuschauerstunden dieses Jahr / Vorjahr", "Viewer hours this year / last year"), G.Num(E.HoursYear) + " / " + G.Num(E.HoursLastYear), 250);
            UiKit.KV(left, Loc.T("Turniere geplant · Ligen · Lizenzen", "Events planned · leagues · licences"), $"{E.Events.Count(e => e.Status == 0)} · {E.Leagues.Count(l => l.Active)} · {E.Deals.Count(d => d.Active)}", 250);
            UiKit.KV(left, Loc.T("Eigene Organisation", "Own organisation"), E.Team == null ? "–" : $"{E.Team.Name} ({E.Team.Rosters.Count} Teams, {G.Num(E.Team.Fans)} Fans)", 250);
            if (E.HoursHist.Count > 1) UiKit.LineChart(left, E.HoursHist, 480, 130, UiKit.Blue, Loc.T("Zuschauerstunden je Monat", "Viewer hours per month"));
            UiKit.Para(left, Tbl.Gray(Loc.T("Preisgelder, Produktion und Ligabetrieb stehen unter Marketing & Support, Gehälter unter Mitarbeiter, Einnahmen unter Sonstiges (E-Sport). Alles ist steuerlich wirksam.", "Prize pools, production and league operations appear under marketing & support, salaries under staff, income under miscellaneous (esports). Everything is tax-relevant.")), 11);

            UiKit.Header(right, Loc.T("Größte E-Sport-Titel", "Biggest esports titles"), "iconBestGames");
            Tbl.Head(right, "#", 30, Loc.T("Spiel", "Game"), 230, Loc.T("Genre", "Genre"), 130, Loc.T("Firma", "Company"), 150, Loc.T("Eignung", "Score"), 60);
            int i = 1;
            foreach (var kv in Esports.TopTitles(15))
            {
                var g = kv.Key;
                bool mine = g.developerID == G.PlayerId || g.publisherID == G.PlayerId;
                var r = Tbl.Row(right, mine);
                Tbl.Cell(r, (i++).ToString(), 30, true);
                Tbl.Cell(r, mine ? "<b>" + g.GetNameSimple() + "</b>" : g.GetNameSimple(), 230);
                Tbl.Cell(r, Esports.GenreName(g.maingenre), 130);
                string dev = ""; try { dev = g.GetDeveloperName(); } catch { }
                Tbl.Cell(r, dev, 150);
                Tbl.Cell(r, kv.Value.ToString("0"), 60, true);
            }
            if (i == 1) UiKit.Para(right, Tbl.Gray(Loc.T("Noch keine Spiele mit nennenswerter Turnierszene.", "No games with a notable tournament scene yet.")), 12);
            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Chronik", "Chronicle"), "iconPress");
            foreach (var s in E.Log.AsEnumerable().Reverse().Take(14)) UiKit.Para(right, s, 11);
            UiKit.Para(right, Tbl.Gray(Loc.T("E-Sport-Eignung: Genre (MOBA, Shooter, Echtzeit-Strategie, Kampf- und Sportspiele vorn), Multiplayer-Features (Online, LAN, Matchmaking, E-Sport-Modus), Wertung, Spielerzahl und Alter. Live-Service-Spiele bleiben lange relevant.", "Esports score: genre (MOBA, shooters, RTS, fighting and sports first), multiplayer features (online, LAN, matchmaking, esports mode), rating, player base and age. Live-service games stay relevant for long.")), 11);
        }

        // ================================================================== Turniere
        void Tournaments(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Turnier ausrichten", "Host a tournament"), "iconFanEvent_Meisterschaft");
            var games = OwnGames();
            if (games.Count == 0) { UiKit.Para(left, Tbl.Gray(Loc.T("Kein eigenes Spiel im Handel eignet sich für Turniere. Wettkampf-Genres mit Multiplayer (Online, LAN, Matchmaking, E-Sport-Modus) und guten Wertungen eignen sich am besten.", "None of your games on sale suits tournaments. Competitive genres with multiplayer (online, LAN, matchmaking, esports mode) and good ratings work best.")), 12); }
            else
            {
                if (!games.Any(x => x.myID == _game)) _game = games[0].myID;
                var g = G.Game(_game);
                DropRow(left, Loc.T("Spiel", "Game"), games.Select(x => $"{x.GetNameSimple()} ({Esports.Score(x):0})").ToList(), games.FindIndex(x => x.myID == _game), v => { _game = games[v].myID; Rebuild(); }, 150, 340);
                var tiers = Enumerable.Range(0, 4).Where(t => G.Year >= Esports.TierFrom[t]).ToList();
                if (!tiers.Contains(_tier)) _tier = tiers.Last();
                DropRow(left, Loc.T("Stufe", "Tier"), tiers.Select(t => Esports.TierName(t)).ToList(), tiers.IndexOf(_tier), v => { _tier = tiers[v]; Rebuild(); }, 150, 340);
                SliderRow(left, Loc.T("Preisgeld", "Prize pool"), 0, 100, _prizeV, true, v => G.MoneyShort(PrizeFromV(_tier, v)), v => _prizeV = v, 150, 250);
                if (Esports.CanCrowdfund(g, _tier))
                    UiKit.Toggle(left, Loc.T($"Turnier-Battle-Pass: Spieler stocken das Preisgeld auf (ca. +{G.MoneyShort(Esports.CrowdfundEstimate(g))}), du behältst drei Viertel der Verkäufe", $"Tournament battle pass: players boost the prize pool (about +{G.MoneyShort(Esports.CrowdfundEstimate(g))}), you keep three quarters of sales"), _crowd, on => { _crowd = on; Rebuild(); }, 520, 40);
                double prize = PrizeFromV(_tier, _prizeV);
                Esports.Forecast(g, _tier, prize, _crowd, out double peak, out double hours, out double rev, out double cost);
                UiKit.Separator(left);
                UiKit.KV(left, Loc.T("Termin", "Date"), G.DateOf(G.Now + Esports.LeadWeeks(_tier)) + Loc.T($" (Vorlauf {Esports.LeadWeeks(_tier)} Wochen)", $" ({Esports.LeadWeeks(_tier)} weeks lead time)"), 220);
                UiKit.KV(left, Loc.T("Produktion (20 % Anzahlung sofort)", "Production (20% deposit now)"), G.MoneyShort(Esports.ProductionCost(_tier)), 220);
                UiKit.KV(left, Loc.T("Prognose Zuschauer in der Spitze", "Forecast peak viewers"), G.Num(peak), 220);
                UiKit.KV(left, Loc.T("Prognose Zuschauerstunden", "Forecast viewer hours"), G.Num(hours), 220);
                UiKit.KV(left, Loc.T("Prognose Einnahmen / Kosten", "Forecast income / cost"), G.MoneyShort(rev) + " / " + G.MoneyShort(cost), 220);
                double net = rev - cost;
                UiKit.KV(left, Loc.T("Ergebnis (ohne Werbewirkung)", "Result (before marketing effect)"), net >= 0 ? Tbl.Green(G.MoneyShort(net)) : Tbl.Red(G.MoneyShort(net)), 220);
                UiKit.Button(left, Loc.T("Turnier ankündigen", "Announce tournament"), () => Result(Esports.PlanEvent(g, _tier, prize, _crowd), Loc.T("Turnier angekündigt.", "Tournament announced.")), 220, 30);
                UiKit.Para(left, Tbl.Gray(Loc.T("Turniere bringen Hype, Fans, mehr Verkäufe für einige Wochen und eine größere Szene. Viele Turniere zum selben Spiel kurz hintereinander ermüden das Publikum. Ein Turnier-Battle-Pass ist nur bei Live-Service-Spielen (MMO, F2P) ab 2013 möglich.", "Tournaments bring hype, fans, more sales for a few weeks and a larger scene. Many events of the same game in a short time tire the audience. A tournament battle pass requires a live-service game (MMO, F2P) from 2013.")), 11);
            }

            UiKit.Header(right, Loc.T("Geplant", "Planned"), "iconNewAufgaben");
            var planned = E.Events.Where(e => e.Status == 0).OrderBy(e => e.Week).ToList();
            if (planned.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Kein Turnier geplant.", "No tournament planned.")), 12);
            foreach (var ev in planned)
            {
                var ee = ev;
                var r = UiKit.HBox(right, 26, 6);
                UiKit.Label(r, $"<b>{ev.Name}</b>" + Tbl.Gray($" · {Esports.TierName(ev.Tier)} · {ev.City} · {G.DateOf(ev.Week)} · {G.MoneyShort(ev.PrizePool)}"), 12, 380);
                UiKit.Button(r, Loc.T("+25 % Preisgeld", "+25% prize"), () => Result(Esports.RaiseEventPrize(ee, 0.25)), 110, 24, Loc.T("Straffrei, wird am Turniertag fällig. Mehr Preisgeld bringt mehr Zuschauer.", "No penalty, due on the event day. More prize money brings more viewers."));
                UiKit.Button(r, Loc.T("Absagen", "Cancel"), () => Result(Esports.CancelEvent(ee)), 80, 24, Loc.T("Die Anzahlung ist verloren, der Ruf leidet.", "The deposit is lost, reputation suffers."));
            }
            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Ergebnisse", "Results"), "iconPress");
            Tbl.Head(right, Loc.T("Turnier", "Event"), 230, Loc.T("Sieger", "Winner"), 130, Loc.T("Spitze", "Peak"), 70, Loc.T("Stunden", "Hours"), 70, Loc.T("Ergebnis", "Result"), 80);
            foreach (var ev in E.Events.Where(e => e.Status != 0).OrderByDescending(e => e.Week).Take(25))
            {
                var r = Tbl.Row(right);
                Tbl.Cell(r, ev.Name + Tbl.Gray(" " + G.MonthYear(ev.Week)), 230);
                if (ev.Status == 2) { Tbl.Cell(r, Tbl.Red(Loc.T("abgesagt", "cancelled")), 130); continue; }
                Tbl.Cell(r, ev.Winner, 130);
                Tbl.Cell(r, G.Num(ev.Peak), 70, true);
                Tbl.Cell(r, G.Num(ev.Hours), 70, true);
                double p = ev.Sponsor + ev.Media + ev.Tickets + ev.Merch + ev.Compendium - ev.Cost;
                Tbl.Cell(r, p >= 0 ? Tbl.Green(G.MoneyShort(p)) : Tbl.Red(G.MoneyShort(p)), 80, true);
            }
        }

        // ================================================================== Ligen
        void Leagues(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 540, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Deine Ligen", "Your leagues"), "iconFanEvent_Meisterschaft");
            var active = E.Leagues.Where(l => l.Active).ToList();
            if (active.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Noch keine Liga.", "No league yet.")), 12);
            foreach (var lg in active)
            {
                var ll = lg;
                var r = UiKit.Row(left, 28, () => { _league = ll.Id; Rebuild(); }, lg.Id == _league);
                Tbl.Cell(r, "<b>" + lg.Name + "</b>", 230);
                Tbl.Cell(r, Esports.FormatName(lg.Format).Split(' ')[0] + Tbl.Gray(Loc.T($" · {Esports.Disc(lg).Count} Spiel(e) · {lg.Seasons} Saisons", $" · {Esports.Disc(lg).Count} game(s) · {lg.Seasons} seasons")), 210);
                Tbl.Cell(r, Loc.T("Ruf ", "Rep ") + lg.Rep.ToString("0"), 60, true);
            }
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Neue Liga gründen", "Found a new league"), "iconNewAufgaben");
            var games = OwnGames().Where(x => !Esports.InLeague(x.myID)).ToList();
            var formats = Enumerable.Range(0, 3).Where(f => G.Year >= Esports.FormatFrom[f]).ToList();
            if (formats.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Ligen gibt es ab 1997 (offener Circuit), Pro-Ligen ab 2005, Franchise-Ligen ab 2015.", "Leagues exist from 1997 (open circuit), pro leagues from 2005, franchise leagues from 2015.")), 12);
            else if (games.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Kein passendes eigenes Spiel ohne Liga.", "No suitable own game without a league.")), 12);
            else
            {
                if (!games.Any(x => x.myID == _lgGame)) _lgGame = games[0].myID;
                if (!formats.Contains(_lgFormat)) _lgFormat = formats[0];
                var g = G.Game(_lgGame);
                DropRow(left, Loc.T("Spiel", "Game"), games.Select(x => $"{x.GetNameSimple()} ({Esports.Score(x):0})").ToList(), games.FindIndex(x => x.myID == _lgGame), v => { _lgGame = games[v].myID; Rebuild(); }, 150, 340);
                DropRow(left, Loc.T("Format", "Format"), formats.Select(Esports.FormatName).ToList(), formats.IndexOf(_lgFormat), v => { _lgFormat = formats[v]; Rebuild(); }, 150, 340);
                if (_lgFormat > 0) SliderRow(left, Loc.T("Teams", "Teams"), 8, _lgFormat == 1 ? 12 : 20, Mathf.Clamp(_lgSlots, 8, _lgFormat == 1 ? 12 : 20), true, v => ((int)v).ToString(), v => _lgSlots = (int)v, 150, 250);
                SliderRow(left, Loc.T("Preisgeld je Saison", "Prize pool per season"), 0, 100, _lgPrizeV, true, v => G.MoneyShort(LgPrizeFromV(_lgFormat, v)), v => _lgPrizeV = v, 150, 250);
                double fair = Esports.FairFee(g);
                double fee = fair * (0.3 + _lgFeeV / 100.0 * 1.2);
                if (_lgFormat == 2)
                {
                    Text buyers = null;
                    SliderRow(left, Loc.T("Startplatzgebühr", "Slot fee"), 0, 100, _lgFeeV, true, v => G.MoneyShort(fair * (0.3 + v / 100.0 * 1.2)), v => { _lgFeeV = v; if (buyers) buyers.text = Loc.T("Interessierte Organisationen: ", "Interested organisations: ") + Esports.FranchiseBuyers(g, fair * (0.3 + v / 100.0 * 1.2)); }, 150, 250);
                    buyers = UiKit.Label(left, Loc.T("Interessierte Organisationen: ", "Interested organisations: ") + Esports.FranchiseBuyers(g, fee), 12, -1);
                }
                UiKit.KV(left, Loc.T("Betrieb je Woche", "Operations per week"), G.MoneyShort(Esports.LeagueWeeklyCost(_lgFormat)), 220);
                string share = _lgFormat == 0 ? Loc.T("keine – offene Anmeldung, Community-Teams", "none – open sign-up, community teams")
                             : _lgFormat == 1 ? Loc.T($"20 % der Einnahmen + {G.MoneyShort(Esports.Stipend())} Zuschuss je Team und Saison", $"20% of income + {G.MoneyShort(Esports.Stipend())} stipend per team and season")
                             : Loc.T("40 % der Einnahmen; Teams kaufen feste Startplätze", "40% of income; teams buy fixed slots");
                UiKit.KV(left, Loc.T("Anteil der Teams", "Teams' share"), share, 220);
                int slots = _lgFormat == 0 ? 16 : _lgSlots;
                UiKit.Button(left, Loc.T("Liga gründen", "Found league"), () => Result(Esports.CreateLeague(g, _lgFormat, slots, LgPrizeFromV(_lgFormat, _lgPrizeV), fee), Loc.T("Liga gegründet.", "League founded.")), 200, 30);
                UiKit.Para(left, Tbl.Gray(Loc.T("Eine Liga läuft das ganze Jahr: wöchentliche Spieltage bringen Zuschauer, Sponsoren und ab der Pro-Liga Übertragungsrechte. Saisonende ist im Januar, dann wird das Preisgeld fällig. Franchise-Ligen bringen sofort viel Geld, wer sie vor fünf Saisons einstellt, muss Gebühren zurückzahlen.", "A league runs all year: weekly match days bring viewers, sponsors and, from pro leagues, media rights. The season ends in January when the prize pool is due. Franchise leagues bring a lot of money upfront; shutting them down within five seasons means refunding fees.")), 11);
                UiKit.Para(left, Tbl.Gray(Loc.T("Eine Liga hat kein Ablaufdatum: Weitere eigene Spiele kommen als Disziplinen dazu, Nachfolger übernehmen (gleiche Marke fast ohne Verlust), Katalogspiele bleiben dabei. Gute Spiele, gutes Budget und zufriedene Teams halten sie über Jahrzehnte am Laufen – mit jeder Saison wächst die Tradition.", "A league has no end date: more own games join as disciplines, successors take over (same brand with hardly any loss), back-catalogue games stay in. Good games, a solid budget and happy teams keep it going for decades – tradition grows with every season.")), 11);
            }

            var sel = E.Leagues.FirstOrDefault(l => l.Id == _league && l.Active) ?? active.FirstOrDefault();
            if (sel == null)
            {
                UiKit.Header(right, Loc.T("Ehemalige Ligen", "Former leagues"), "iconPress");
                foreach (var l in E.Leagues.Where(x => !x.Active)) UiKit.Para(right, $"<b>{l.Name}</b> ({l.StartYear}–{G.MonthYear(l.EndWeek)}): " + string.Join(", ", l.Champions.Skip(Math.Max(0, l.Champions.Count - 3))), 11);
                return;
            }
            _league = sel.Id;
            var lgS = sel;
            UiKit.Header(right, sel.Name, "iconFanEvent_Meisterschaft");
            var rn = UiKit.HBox(right, 30, 8);
            string newName = sel.Name;
            UiKit.Input(rn, sel.Name, v => newName = v, 320, 28);
            UiKit.Button(rn, Loc.T("Umbenennen", "Rename"), () => Result(Esports.Rename(lgS, newName)), 130, 28);
            UiKit.KV(right, Loc.T("Format · seit", "Format · since"), Esports.FormatName(sel.Format) + " · " + sel.StartYear + Loc.T($" · {sel.Seasons} Saisons", $" · {sel.Seasons} seasons"), 230);
            UiKit.KV(right, Loc.T("Ruf der Liga (Ziel)", "League reputation (target)"), $"{sel.Rep:0} / 100 ({Esports.RepTarget(sel):0})", 230);
            UiKit.KV(right, Loc.T("Tradition", "Tradition"), "+" + Esports.TraditionBonus(sel).ToString("0.#") + Loc.T(" Ruf (wächst mit jeder Saison)", " reputation (grows every season)"), 230);
            if (sel.Format > 0) UiKit.KV(right, Loc.T("Zufriedenheit der Teams", "Team satisfaction"), (sel.Satisfaction < 30 ? Tbl.Red(sel.Satisfaction.ToString("0")) : sel.Satisfaction.ToString("0")) + Loc.T(" / 100 (unter 30 gehen Teams)", " / 100 (below 30 teams leave)"), 230);
            UiKit.KV(right, Loc.T("Zuschauer-Spitze · Stunden (Jahr)", "Peak viewers · hours (year)"), G.Num(sel.PeakViewers) + " · " + G.Num(sel.HoursYear), 230);
            double resY = sel.IncomeYear - sel.CostYear;
            UiKit.KV(right, Loc.T("Einnahmen / Kosten (Jahr)", "Income / cost (year)"), G.MoneyShort(sel.IncomeYear) + " / " + G.MoneyShort(sel.CostYear) + " = " + (resY >= 0 ? Tbl.Green(G.MoneyShort(resY)) : Tbl.Red(G.MoneyShort(resY))), 230);
            if (sel.Format == 2) UiKit.KV(right, Loc.T("Startplatzgebühren erhalten", "Slot fees received"), G.MoneyShort(sel.FeesCollected), 230);

            UiKit.Separator(right);
            UiKit.Label(right, "<b>" + Loc.T("Disziplinen", "Disciplines") + "</b>", 14, -1);
            var disc = Esports.LeagueGames(sel);
            foreach (var dg in disc)
            {
                var dgg = dg;
                var eg = Esports.Info(dg);
                var r = UiKit.HBox(right, 26, 6);
                bool main = dg.myID == sel.GameId;
                UiKit.Label(r, (main ? "<b>" : "") + dg.GetNameSimple() + (main ? "</b>" + Tbl.Gray(Loc.T(" (Hauptspiel)", " (main)")) : "") + Tbl.Gray($" · {Esports.StatusName(dg)} · {Loc.T("Eignung", "score")} {Esports.Score(dg):0} · {Loc.T("Szene", "scene")} {eg.Scene:0}"), 12, 400);
                bool free = Esports.RemoveIsFree(sel, dg);
                var rb = UiKit.Button(r, Loc.T("Herausnehmen", "Remove"), () => Result(Esports.RemoveDiscipline(lgS, dgg.myID)), 120, 24, free ? Loc.T("Kostenlos (Katalogspiel oder kaum noch Zuschauer).", "Free (back-catalogue game or few viewers left).") : Loc.T("Kostet 2 Punkte Ruf, weil das Spiel noch beliebt ist.", "Costs 2 reputation points because the game is still popular."));
                UiKit.SetInteractable(rb, disc.Count > 1);
            }
            var cands = Esports.DisciplineCandidates(sel).ToList();
            if (cands.Count > 0 && disc.Count < 6)
            {
                var ar = UiKit.HBox(right, 30, 6);
                int pick = 0;
                UiKit.Dropdown(ar, cands.Select(x => $"{x.GetNameSimple()} ({Esports.Score(x):0})").ToList(), 0, v => pick = v, 250, 28);
                UiKit.Button(ar, Loc.T("Hinzufügen", "Add"), () => Result(Esports.AddDiscipline(lgS, cands[pick]), Loc.T("Neue Disziplin.", "New discipline.")), 110, 28, Loc.T($"Einmalig {G.MoneyShort(Esports.AddDisciplineCost(sel))} für Produktion; jede Disziplin erhöht die Betriebskosten um 50 %.", $"One-off {G.MoneyShort(Esports.AddDisciplineCost(sel))} for production; each discipline raises operating costs by 50%."));
                UiKit.Button(ar, Loc.T("Als Hauptspiel", "As main game"), () => Result(Esports.SwitchTitle(lgS, cands[pick]), Loc.T("Titel gewechselt.", "Title switched.")), 130, 28, Loc.T("Titelwechsel: Das neue Spiel ersetzt das Hauptspiel. Gleiche Marke ohne Rufverlust, gleiches Genre −2, sonst −6 Ruf; die Community zieht großteils mit.", "Title switch: the new game replaces the main game. Same brand without reputation loss, same genre −2, otherwise −6; most of the community follows."));
            }
            else if (cands.Count == 0) UiKit.Label(right, Tbl.Gray(Loc.T("Kein weiteres eigenes Spiel passt gerade als Disziplin.", "No other own game fits as a discipline right now.")), 11, -1);

            UiKit.Separator(right);
            UiKit.Label(right, "<b>" + Loc.T("Steuerung", "Management") + "</b>" + Tbl.Gray(Loc.T(" · Erhöhen ist jederzeit straffrei", " · raising is always penalty-free")), 14, -1);
            SliderRow(right, Loc.T("Produktion & Personal", "Production & staff"), 2, 12, (float)Math.Round(sel.Budget * 4), true,
                v => $"×{v / 4f:0.00} · " + G.MoneyShort(Esports.LeagueWeeklyCost(sel.Format) * (1 + 0.5 * Math.Max(0, Esports.Disc(sel).Count - 1)) * v / 4f) + Loc.T("/Woche", "/week"),
                v => Esports.SetBudget(lgS, v / 4f), 170, 200);
            if (sel.Format > 0)
                SliderRow(right, Loc.T("Unterstützung der Teams", "Team support"), 2, 12, (float)Math.Round(sel.Support * 4), true,
                    v => $"×{v / 4f:0.00} · " + Loc.T("Anteil ", "share ") + G.Pct(Math.Min(0.85, (sel.Format == 1 ? 0.2 : 0.4) * v / 4f), 0) + (sel.Format == 1 ? " + " + G.MoneyShort(Esports.Stipend() * v / 4f) + Loc.T(" je Team", " per team") : ""),
                    v => Esports.SetSupport(lgS, v / 4f), 170, 200);
            double minP = Math.Max(1, Esports.SeasonMinPrize(sel));
            float pv = (float)G.Clamp(Math.Log10(Math.Max(1, sel.PrizePool / minP)) / 2.0 * 100, 0, 100);
            SliderRow(right, Loc.T("Preisgeld je Saison", "Prize pool per season"), 0, 100, pv, true, v => G.MoneyShort(minP * Math.Pow(10, v / 100.0 * 2)), v => Esports.SetPrize(lgS, minP * Math.Pow(10, v / 100.0 * 2)), 170, 200);
            UiKit.Toggle(right, Loc.T("Preisgeld jedes Jahr an die Inflation anpassen", "Adjust prize pool to inflation every year"), sel.IndexPrize, on => sel.IndexPrize = on, 460, 24);
            UiKit.Para(right, Tbl.Gray(Loc.T("Mehr Produktion bringt mehr Zuschauer und Ruf, mehr Unterstützung macht die Teams zufriedener (sie bleiben und neue kaufen freie Plätze), mehr Preisgeld hebt das Ansehen. Senken ist ebenfalls ohne Strafe möglich, die Wirkung lässt dann eben nach.", "More production brings more viewers and reputation, more support keeps teams happy (they stay and new ones buy open slots), more prize money raises prestige. Lowering is also penalty-free; the effect just fades.")), 11);
            double endCost = Esports.EndLeagueCost(sel);
            UiKit.Button(right, Loc.T("Liga einstellen", "Shut down league") + (endCost > 0 ? " (" + G.MoneyShort(endCost) + ")" : ""), () => Result(Esports.EndLeague(lgS)), 260, 28);
            UiKit.Separator(right);
            Tbl.Head(right, Loc.T("Team", "Team"), 230, Loc.T("Siege", "Wins"), 60, Loc.T("Niederl.", "Losses"), 60, Loc.T("Gezahlt", "Paid"), 90);
            foreach (var t in sel.Teams.OrderByDescending(x => x.W - x.L))
            {
                var r = Tbl.Row(right, t.Mine);
                Tbl.Cell(r, t.Mine ? "<b>" + t.Org + "</b>" : t.Org, 230);
                Tbl.Cell(r, t.W.ToString(), 60, true);
                Tbl.Cell(r, t.L.ToString(), 60, true);
                Tbl.Cell(r, t.Paid > 0 ? G.MoneyShort(t.Paid) : "–", 90, true);
            }
            if (sel.Champions.Count > 0) UiKit.Para(right, "<b>" + Loc.T("Meister", "Champions") + ":</b> " + string.Join(" · ", sel.Champions.Skip(Math.Max(0, sel.Champions.Count - 8))), 11);
            foreach (var c in sel.Changes.AsEnumerable().Reverse().Take(5)) UiKit.Para(right, Tbl.Gray(c), 11);
            if (sel.Hist.Count > 1) UiKit.LineChart(right, sel.Hist, 460, 110, UiKit.Blue, Loc.T("Ruf je Monat", "Reputation per month"));
        }

        // ================================================================== Szene & Lizenzen
        void Scene(RectTransform body)
        {
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 640, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, Loc.T("Szenen deiner Spiele", "Scenes of your games"), "iconPlayer");
            var games = OwnGames();
            Tbl.Head(left, Loc.T("Spiel", "Game"), 220, Loc.T("Eignung", "Score"), 60, Loc.T("Szene", "Scene"), 60, Loc.T("Integrität", "Integrity"), 70, Loc.T("Politik", "Policy"), 110, Loc.T("Stunden (Jahr)", "Hours (year)"), 90);
            if (games.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Kein eigenes Spiel mit Turnierszene.", "No own game with a tournament scene.")), 12);
            if (games.Count > 0 && !games.Any(x => x.myID == _sceneGame)) _sceneGame = games[0].myID;
            foreach (var g in games)
            {
                var gg = g;
                var eg = Esports.Info(g);
                var r = UiKit.Row(left, 26, () => { _sceneGame = gg.myID; Rebuild(); }, g.myID == _sceneGame);
                Tbl.Cell(r, g.GetNameSimple(), 220);
                Tbl.Cell(r, Esports.Score(g).ToString("0"), 60, true);
                Tbl.Cell(r, eg.Scene.ToString("0"), 60, true);
                Tbl.Cell(r, eg.Integrity.ToString("0"), 70, true);
                Tbl.Cell(r, Esports.PolicyName(eg.Policy).Split(' ')[0], 110);
                Tbl.Cell(r, G.Num(eg.HoursYear), 90, true);
            }
            var sg = G.Game(_sceneGame);
            if (sg)
            {
                var eg = Esports.Info(sg);
                UiKit.Separator(left);
                UiKit.Header(left, sg.GetNameSimple(), "iconGameplay");
                DropRow(left, Loc.T("Turnierpolitik", "Tournament policy"), new[] { 0, 1, 2 }.Select(Esports.PolicyName).ToList(), eg.Policy, v => { Esports.SetPolicy(sg, v); Rebuild(); }, 200, 300);
                UiKit.Label(left, Tbl.Gray(eg.Policy == 0 ? Loc.T("Jeder darf Turniere veranstalten: Die Szene wächst am schnellsten, Lizenzgebühren gibt es keine.", "Anyone may run tournaments: the scene grows fastest, no licence fees.")
                                         : eg.Policy == 1 ? Loc.T("Veranstalter brauchen eine Lizenz: Angebote kommen als Entscheidung, die Szene wächst normal.", "Organisers need a licence: offers arrive as decisions, the scene grows normally.")
                                         : Loc.T("Nur deine eigenen Turniere und Ligen: +20 % Zuschauer dort, aber die Szene wächst langsamer und es kommen keine Lizenzangebote.", "Only your own events and leagues: +20% viewers there, but the scene grows slower and no licence offers arrive.")), 11, -1);
                DropRow(left, Loc.T("Balancing & Anti-Cheat", "Balancing & anti-cheat"), new[] { 0, 1, 2 }.Select(b => Esports.BalanceName(b) + (b > 0 ? " (" + G.MoneyShort(Esports.BalanceMonthly(b)) + Loc.T("/Monat)", "/month)") : "")).ToList(), eg.Balance, v => { Esports.SetBalance(sg, v); Rebuild(); }, 200, 300);
                UiKit.Label(left, Tbl.Gray(Loc.T("Pflegt die Szene (+10 je Stufe als Ziel), hebt die Integrität und senkt das Risiko von Cheating- und Balance-Skandalen.", "Keeps the scene healthy (+10 target per level), raises integrity and lowers the risk of cheating and balance scandals.")), 11, -1);
                UiKit.KV(left, Loc.T("Zuschauer-Spitze bisher", "Peak viewers so far"), G.Num(eg.PeakViewers), 220);
                UiKit.KV(left, Loc.T("Zuschauerstunden gesamt", "Viewer hours total"), G.Num(eg.HoursTotal), 220);
                UiKit.KV(left, Loc.T("Potenzial großer Events", "Big event potential"), G.Num(Esports.ViewerBase(sg)) + Loc.T(" Zuschauer", " viewers"), 220);
            }

            UiKit.Header(right, Loc.T("Turnierlizenzen", "Tournament licences"), "iconLizenzBuch");
            var deals = E.Deals.Where(d => d.Active).ToList();
            if (deals.Count == 0) UiKit.Para(right, Tbl.Gray(Loc.T("Keine laufenden Lizenzen. Bei der Politik „Lizenziert“ melden sich Veranstalter mit Angeboten, sobald ein Spiel eine Eignung von 15 erreicht.", "No running licences. With the \"licensed\" policy organisers make offers once a game reaches a score of 15.")), 12);
            else
            {
                Tbl.Head(right, Loc.T("Veranstalter", "Organiser"), 170, Loc.T("Spiel", "Game"), 160, Loc.T("Je Jahr", "Per year"), 80, Loc.T("Bis", "Until"), 80);
                foreach (var d in deals)
                {
                    var r = Tbl.Row(right);
                    Tbl.Cell(r, d.Org, 170);
                    var g = G.Game(d.GameId);
                    Tbl.Cell(r, g ? g.GetNameSimple() : "–", 160);
                    Tbl.Cell(r, G.MoneyShort(d.FeeYear), 80, true);
                    Tbl.Cell(r, G.MonthYear(d.EndWeek), 80);
                }
            }
            UiKit.Separator(right);
            UiKit.Header(right, Loc.T("Veranstalter der Zeit", "Organisers of the time"), "iconPress");
            foreach (var o in EsportData.ActiveOrganizers(G.Year))
                UiKit.Label(right, $"<b>{o.Name}</b>" + Tbl.Gray($" · {Streamers.CountryName(o.Country)} · {(o.To >= 9999 ? Loc.T($"seit {o.From}", $"since {o.From}") : $"{o.From}–{o.To}")}" + (o.FightingOnly ? Loc.T(" · nur Kampfspiele", " · fighting games only") : "")), 12, -1);
        }

        // ================================================================== Eigenes Team
        void Team(RectTransform body)
        {
            var t = E.Team;
            if (t == null)
            {
                UiKit.Header(body, Loc.T("Eigene E-Sport-Organisation", "Own esports organisation"), "iconPlayer");
                if (G.Year < 1997) { UiKit.Para(body, Tbl.Gray(Loc.T("Profi-Organisationen entstehen ab 1997. Bis dahin kannst du nur Turniere ausrichten.", "Pro organisations appear from 1997. Until then you can only host tournaments.")), 13); return; }
                UiKit.Para(body, Loc.T("Gründe eine eigene Organisation und tritt mit Teams in den Turnierserien beliebiger Spiele an – auch der Spiele anderer Firmen – gegen echte Organisationen wie Fnatic, Team Liquid, G2, SK Gaming oder T1. Preisgelder, Sponsoren und Fans gegen Gehälter, Trainer und Bootcamps.",
                                       "Found your own organisation and compete with teams in the tournament circuits of any game – including other companies' games – against real organisations such as Fnatic, Team Liquid, G2, SK Gaming or T1. Prize money, sponsors and fans against salaries, coaches and bootcamps."), 13);
                var row = UiKit.HBox(body, 32, 8);
                UiKit.Label(row, Loc.T("Name", "Name"), 14, 80);
                if (string.IsNullOrEmpty(_teamName)) _teamName = G.CompanyName + " Esports";
                UiKit.Input(row, _teamName, v => _teamName = v, 300, 30);
                UiKit.Button(row, Loc.T("Gründen ", "Found ") + "(" + G.MoneyShort(Esports.FoundCost()) + ")", () => Result(Esports.FoundTeam(_teamName), Loc.T("Organisation gegründet.", "Organisation founded.")), 220, 30);
                return;
            }
            var cols = UiKit.HBox(body, -1, 16); UiKit.LE(cols, -1, -1, 1, 1);
            var left = UiKit.ScrollCol(cols, 440, 0);
            var right = UiKit.ScrollCol(cols);
            UiKit.Header(left, t.Name, "iconPlayer");
            UiKit.KV(left, Loc.T("Gegründet · Fans · Marke", "Founded · fans · brand"), $"{t.Founded} · {G.Num(t.Fans)} · {t.Brand:0}", 230);
            UiKit.KV(left, Loc.T("Sponsoren / Preisgeld (Jahr)", "Sponsors / prize money (year)"), G.MoneyShort(t.SponsorYear) + " / " + G.MoneyShort(t.PrizeYear), 230);
            UiKit.KV(left, Loc.T("Gehälter (Jahr)", "Salaries (year)"), G.MoneyShort(t.SalaryYear), 230);
            UiKit.KV(left, Loc.T("Preisgeld gesamt · Titel dieses Jahr", "Prize money total · titles this year"), G.MoneyShort(t.PrizeTotal) + " · " + t.TitlesYear, 230);
            UiKit.Separator(left);
            UiKit.Header(left, Loc.T("Teams", "Teams"), "iconFanEvent_Meisterschaft");
            if (t.Rosters.Count == 0) UiKit.Para(left, Tbl.Gray(Loc.T("Noch kein Team. Unten ein Spiel wählen.", "No team yet. Pick a game below.")), 12);
            foreach (var r in t.Rosters)
            {
                var rr = r;
                var row = UiKit.Row(left, 28, () => { _roster = rr.Id; Rebuild(); }, r.Id == _roster);
                Tbl.Cell(row, "<b>" + r.GameName + "</b>", 165);
                Tbl.Cell(row, $"{r.Players.Count}/{Esports.RosterSize(r.Genre)}", 45, true);
                Tbl.Cell(row, Loc.T("Stärke ", "Str ") + Esports.RosterStrength(r).ToString("0"), 75, true);
                Tbl.Cell(row, r.LastRank > 0 ? Loc.T("zuletzt Platz ", "last place ") + r.LastRank : "–", 110);
            }
            UiKit.Separator(left);
            var titles = Esports.TopTitles(12).Where(kv => kv.Value >= 8 && !t.Rosters.Any(r => r.GameId == kv.Key.myID)).ToList();
            if (titles.Count > 0 && t.Rosters.Count < Esports.MaxRosters)
            {
                var row = UiKit.HBox(left, 32, 8);
                int pick = 0;
                UiKit.Dropdown(row, titles.Select(kv => $"{kv.Key.GetNameSimple()} ({kv.Value:0})").ToList(), 0, v => pick = v, 260, 28);
                UiKit.Button(row, Loc.T("Team aufstellen", "Create team"), () => Result(Esports.AddRoster(titles[pick].Key)), 150, 28);
            }
            UiKit.Para(left, Tbl.Gray(Loc.T("Jedes Team spielt monatlich in der Turnierserie seines Spiels. Das Preisgeld der Serie hängt von der Größe des Spiels im E-Sport ab. Sponsoren zahlen nach Fans und Marke (die Konzern-Marketingabteilung hilft).", "Each team plays the monthly circuit of its game. The circuit's prize money depends on the game's esports size. Sponsors pay by fans and brand (the corporate marketing department helps).")), 11);
            UiKit.Button(left, Loc.T("Organisation auflösen", "Dissolve organisation"), () => Result(Esports.DissolveTeam()), 220, 26, Loc.T("Abfindung: halbes Jahresgehalt aller Spieler.", "Severance: half a year's salary of all players."));

            var sel = t.Rosters.FirstOrDefault(r => r.Id == _roster) ?? t.Rosters.FirstOrDefault();
            if (sel == null) { UiKit.Header(right, Loc.T("Titel", "Trophies"), "iconMadGamesAwards"); foreach (var s in t.Trophies.AsEnumerable().Reverse().Take(20)) UiKit.Para(right, s, 11); return; }
            _roster = sel.Id;
            UiKit.Header(right, sel.GameName + Tbl.Gray(" · " + Esports.GenreName(sel.Genre)), "iconFanEvent_Meisterschaft");
            UiKit.KV(right, Loc.T("Stärke · Synergie", "Strength · synergy"), Esports.RosterStrength(sel).ToString("0") + " · " + sel.Synergy.ToString("0"), 200);
            UiKit.KV(right, Loc.T("Turniere · Siege · Top 4", "Events · wins · top 4"), $"{sel.Events} · {sel.Wins} · {sel.Top4}", 200);
            UiKit.KV(right, Loc.T("Preisgeld bisher", "Prize money so far"), G.MoneyShort(sel.PrizeTotal), 200);
            var g = G.Game(sel.GameId);
            if (g) UiKit.KV(right, Loc.T("Preisgeld der Serie im Monat", "Circuit prize money per month"), G.MoneyShort(Esports.TitlePrizeMonth(g)), 200);
            DropRow(right, Loc.T("Training", "Training"), Enumerable.Range(0, 4).Select(l => (l == 0 ? Loc.T("nur Spieler", "players only") : l == 1 ? Loc.T("Trainer", "coach") : l == 2 ? Loc.T("Trainer + Analyst", "coach + analyst") : Loc.T("volles Bootcamp", "full bootcamp")) + (l > 0 ? " (" + G.MoneyShort(Esports.TrainingMonthly(l)) + Loc.T("/Monat)", "/month)") : "")).ToList(), sel.Training, v => { sel.Training = v; Rebuild(); }, 200, 280);
            var ss = sel;
            var tb = UiKit.HBox(right, 28, 8);
            UiKit.Button(tb, Loc.T("Alle Gehälter +10 %", "All salaries +10%"), () => Result(Esports.RaiseRoster(ss, 0.10), Loc.T("Gehälter erhöht.", "Salaries raised.")), 180, 24, Loc.T("Ohne Gebühr und ohne Strafe: bessere Stimmung, seltener Abwerbeversuche.", "No fee, no penalty: better morale, fewer poaching attempts."));
            UiKit.Button(tb, Loc.T("Team auflösen", "Disband team"), () => { _roster = -1; Result(Esports.RemoveRoster(ss)); }, 150, 24);
            UiKit.Separator(right);
            UiKit.Label(right, "<b>" + Loc.T("Kader", "Roster") + "</b>", 14, -1);
            Tbl.Head(right, Loc.T("Spieler", "Player"), 110, Loc.T("Land", "Ctry"), 35, Loc.T("Alter", "Age"), 35, Loc.T("Können", "Skill"), 45, Loc.T("Stimm.", "Mor."), 45, Loc.T("Gehalt", "Salary"), 70, Loc.T("Vertrag", "Contract"), 50, "", 210);
            foreach (var p in sel.Players.OrderByDescending(x => x.Skill))
            {
                var pp = p;
                var r = Tbl.Row(right);
                Tbl.Cell(r, p.Tag, 110);
                Tbl.Cell(r, p.Country, 35);
                Tbl.Cell(r, p.Age.ToString(), 35, true);
                Tbl.Cell(r, p.Skill.ToString("0"), 45, true);
                Tbl.Cell(r, p.Morale.ToString("0"), 45, true);
                Tbl.Cell(r, G.MoneyShort(p.Salary) + (Esports.PayRatio(p) >= 1.2 ? Tbl.Green("+") : ""), 70, true);
                Tbl.Cell(r, p.ContractEndYear <= G.Year ? Tbl.Red(p.ContractEndYear.ToString()) : p.ContractEndYear.ToString(), 50, true);
                UiKit.Button(r, Loc.T("+1 J.", "+1 yr"), () => Result(Esports.Renew(pp, 1)), 60, 22, Loc.T($"Vertrag +1 Jahr. Gehalt dann {G.MoneyShort(Esports.RenewSalary(pp))} (nie weniger als bisher), Handgeld 15 %", $"Contract +1 year. Salary then {G.MoneyShort(Esports.RenewSalary(pp))} (never less than now), 15% signing fee"));
                UiKit.Button(r, "+10 %", () => Result(Esports.RaiseSalary(pp, 0.10)), 60, 22, Loc.T("Gehalt erhöhen: ohne Gebühr und Strafe, bessere Stimmung, seltener Abwerbeversuche (ab 20 % über Marktwert).", "Raise salary: no fee or penalty, better morale, fewer poaching attempts (from 20% above market)."));
                UiKit.Button(r, Loc.T("Entl.", "Rel."), () => Result(Esports.Release(sel, pp)), 70, 22, Loc.T("Entlassen. Abfindung: 40 % des Restvertrags", "Release. Severance: 40% of the remaining contract"));
            }
            UiKit.Separator(right);
            UiKit.Label(right, "<b>" + Loc.T("Freie Spieler", "Free agents") + "</b>" + Tbl.Gray(Loc.T(" · Handgeld 25 % des Jahresgehalts, Vertrag 2 Jahre", " · signing fee 25% of yearly salary, 2-year contract")), 14, -1);
            Tbl.Head(right, Loc.T("Spieler", "Player"), 110, Loc.T("Land", "Ctry"), 35, Loc.T("Alter", "Age"), 35, Loc.T("Können", "Skill"), 45, Loc.T("Potenzial", "Potential"), 60, Loc.T("Gehalt", "Salary"), 70, "", 110);
            foreach (var p in Esports.Agents(sel.Genre).Take(12).ToList())
            {
                var pp = p;
                var r = Tbl.Row(right);
                Tbl.Cell(r, p.Tag, 110);
                Tbl.Cell(r, p.Country, 35);
                Tbl.Cell(r, p.Age.ToString(), 35, true);
                Tbl.Cell(r, p.Skill.ToString("0"), 45, true);
                Tbl.Cell(r, p.Potential.ToString("0"), 60, true);
                Tbl.Cell(r, G.MoneyShort(p.Salary), 70, true);
                UiKit.Button(r, Loc.T("Verpflichten", "Sign"), () => Result(Esports.Sign(sel, pp, 2)), 110, 22, Loc.T($"Handgeld {G.MoneyShort(Esports.SigningFee(pp))}", $"Signing fee {G.MoneyShort(Esports.SigningFee(pp))}"));
            }
            if (t.Trophies.Count > 0)
            {
                UiKit.Separator(right);
                UiKit.Header(right, Loc.T("Titel", "Trophies"), "iconMadGamesAwards");
                foreach (var s in t.Trophies.AsEnumerable().Reverse().Take(10)) UiKit.Para(right, s, 11);
            }
        }
    }
}
